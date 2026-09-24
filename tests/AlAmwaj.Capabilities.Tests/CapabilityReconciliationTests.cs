using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using AlAmwaj.Controllers;
using AlAmwaj.Core.Capabilities;
using AlAmwaj.Integration.Capabilities;
using AlAmwaj.Integration.SiteState;
using AlAmwaj.Models;
using AlAmwaj.Services.Integration;
using Xunit;

namespace AlAmwaj.Capabilities.Tests;

public sealed class CapabilityReconciliationTests
{
    private readonly CapabilityCatalog _catalog = new();
    private readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);
    private readonly TimeProvider _time = TimeProvider.System;

    [Fact]
    public async Task SnapshotClient_SendsCorrectHeadersAndUri_AndParsesResponse()
    {
        HttpRequestMessage? capturedRequest = null;
        var validSnapshot = CreateSnapshot();
        var jsonBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(validSnapshot, _json));

        var handler = new MockHttpMessageHandler(async req =>
        {
            capturedRequest = req;
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(jsonBytes)
            };
            response.Headers.CacheControl = new System.Net.Http.Headers.CacheControlHeaderValue { NoStore = true };
            response.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json") { CharSet = "utf-8" };
            return await Task.FromResult(response);
        });

        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://controlpanel.test/")
        };

        var options = Options.Create(new CapabilityReconciliationOptions
        {
            ControlPanelBaseUrl = "https://controlpanel.test/",
            SiteId = 3,
            SnapshotApiKey = "test-secret-key"
        });

        var client = new ControlPanelCapabilitySnapshotClient(
            httpClient,
            options,
            _time);

        var result = await client.GetSnapshotAsync(CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Body);
        Assert.NotNull(capturedRequest);
        Assert.Equal("https://controlpanel.test/api/v1/sites/3/capabilities", capturedRequest.RequestUri?.ToString());
        Assert.True(capturedRequest.Headers.Contains("X-AlAmwaj-Api-Key"));
        Assert.Equal("test-secret-key", capturedRequest.Headers.GetValues("X-AlAmwaj-Api-Key").First());
    }

    [Fact]
    public async Task SnapshotClient_MissingNoStore_ReturnsFailure()
    {
        var handler = new MockHttpMessageHandler(async _ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent([1, 2, 3])
            };
            response.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
            return await Task.FromResult(response);
        });

        var client = new ControlPanelCapabilitySnapshotClient(
            new HttpClient(handler) { BaseAddress = new Uri("https://controlpanel.test/") },
            Options.Create(new CapabilityReconciliationOptions { SiteId = 3 }),
            _time);

        var result = await client.GetSnapshotAsync(CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(ControlPanelSnapshotFailure.MissingNoStore, result.Failure);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, ControlPanelSnapshotFailure.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden, ControlPanelSnapshotFailure.Forbidden)]
    [InlineData(HttpStatusCode.NotFound, ControlPanelSnapshotFailure.NotFound)]
    [InlineData(HttpStatusCode.TooManyRequests, ControlPanelSnapshotFailure.Throttled)]
    [InlineData(HttpStatusCode.InternalServerError, ControlPanelSnapshotFailure.ServerError)]
    public async Task SnapshotClient_NonSuccessCodes_ClassifiedCorrectly(HttpStatusCode code, ControlPanelSnapshotFailure expected)
    {
        var handler = new MockHttpMessageHandler(async _ => await Task.FromResult(new HttpResponseMessage(code)));
        var client = new ControlPanelCapabilitySnapshotClient(
            new HttpClient(handler) { BaseAddress = new Uri("https://controlpanel.test/") },
            Options.Create(new CapabilityReconciliationOptions { SiteId = 3 }),
            _time);

        var result = await client.GetSnapshotAsync(CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(expected, result.Failure);
    }

    [Fact]
    public async Task ReconciliationService_RetriesOnTransientFailure_AndSucceeds()
    {
        var calls = 0;
        var validSnapshot = CreateSnapshot();
        var jsonBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(validSnapshot, _json));

        var mockClient = new MockSnapshotClient(() =>
        {
            calls++;
            return calls switch
            {
                1 => ControlPanelSnapshotClientResult.Failed(ControlPanelSnapshotFailure.Network),
                _ => ControlPanelSnapshotClientResult.Success(jsonBytes)
            };
        });

        var parser = new CapabilitySnapshotV1JsonParser(
            _catalog,
            Options.Create(new CapabilityIntegrationOptions { SiteId = 3 }));

        var applyService = new MockApplyService(new CapabilityApplyResult(
            CapabilityApplyOutcome.Applied,
            CapabilityHealthStatus.Healthy));

        var service = new CapabilityReconciliationService(
            mockClient,
            parser,
            applyService,
            Options.Create(new CapabilityReconciliationOptions { SiteId = 3 }),
            _time,
            NullLogger<CapabilityReconciliationService>.Instance);

        var result = await service.ReconcileAsync(CapabilityReconciliationReason.Periodic);

        Assert.True(result.Succeeded);
        Assert.Equal(2, result.Attempts);
        Assert.Equal("Applied", result.Outcome);
        Assert.Equal(1, result.Revision);
    }

    [Fact]
    public async Task ReconciliationService_ConcurrencyGate_PreventsOverlappingCycles()
    {
        var inCall = new SemaphoreSlim(0, 1);
        var proceed = new SemaphoreSlim(0, 1);

        var mockClient = new MockSnapshotClient(() =>
        {
            inCall.Release();
            proceed.Wait();
            return ControlPanelSnapshotClientResult.Failed(ControlPanelSnapshotFailure.Unauthorized);
        });

        var service = new CapabilityReconciliationService(
            mockClient,
            new CapabilitySnapshotV1JsonParser(_catalog, Options.Create(new CapabilityIntegrationOptions { SiteId = 3 })),
            new MockApplyService(new CapabilityApplyResult(CapabilityApplyOutcome.Applied, CapabilityHealthStatus.Healthy)),
            Options.Create(new CapabilityReconciliationOptions { SiteId = 3 }),
            _time,
            NullLogger<CapabilityReconciliationService>.Instance);

        var firstTask = Task.Run(() => service.ReconcileAsync(CapabilityReconciliationReason.Startup));
        await inCall.WaitAsync();

        var secondResult = await service.ReconcileAsync(CapabilityReconciliationReason.Periodic);
        Assert.True(secondResult.Succeeded);
        Assert.Equal("AlreadyRunning", secondResult.Outcome);

        proceed.Release();
        await firstTask;
    }

    [Theory]
    [InlineData(404, false)]
    [InlineData(403, true)]
    public void NotFoundPage_RendersExpectedViewAndStatusCode(int statusCode, bool expectedIsForbidden)
    {
        var controller = new HomeController(
            null!, null!, null!, null!, null!, null!)
        {
            ControllerContext = new Microsoft.AspNetCore.Mvc.ControllerContext
            {
                HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext()
            }
        };

        var result = controller.NotFoundPage(statusCode) as Microsoft.AspNetCore.Mvc.ViewResult;

        Assert.NotNull(result);
        Assert.Equal("NotFound", result.ViewName);
        Assert.Equal(statusCode, controller.Response.StatusCode);
        Assert.Equal(expectedIsForbidden, controller.ViewBag.IsFeatureForbidden);
    }

    private CapabilitySnapshotV1 CreateSnapshot()
    {
        var at = new DateTimeOffset(2026, 9, 24, 10, 0, 0, TimeSpan.Zero);
        return new(
            CapabilityContractV1.ContractVersion,
            CapabilityContractV1.CatalogVersion,
            3,
            1,
            at,
            at,
            _catalog.Modules.Select(m => new CapabilityModuleStateV1(m.Code, true)).ToArray(),
            _catalog.Features.Select(f => new CapabilityFeatureStateV1(f.Code, f.ModuleCode, true)).ToArray());
    }

    private sealed class MockHttpMessageHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> sendAsync) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            sendAsync(request);
    }

    private sealed class MockSnapshotClient(Func<ControlPanelSnapshotClientResult> getResult) : IControlPanelCapabilitySnapshotClient
    {
        public Task<ControlPanelSnapshotClientResult> GetSnapshotAsync(CancellationToken cancellationToken) =>
            Task.FromResult(getResult());
    }

    private sealed class MockApplyService(CapabilityApplyResult result) : ICapabilityApplyService
    {
        public Task<CapabilityApplyResult> ApplyAsync(CapabilitySnapshotV1 snapshot, CapabilityDeliveryContext? delivery = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(result);
    }
}

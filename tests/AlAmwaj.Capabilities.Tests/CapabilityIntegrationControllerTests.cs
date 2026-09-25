using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using AlAmwaj.Controllers.Api;
using AlAmwaj.Core.Capabilities;
using AlAmwaj.Integration.Capabilities;
using AlAmwaj.Integration.SiteState;
using AlAmwaj.Services.Integration;
using Xunit;

namespace AlAmwaj.Capabilities.Tests;

public sealed class CapabilityIntegrationControllerTests
{
    private const string WebhookKeyId = "capability-test-key";
    private const string WebhookSecret = "capability-test-secret-at-least-32-bytes";

    private readonly CapabilityCatalog _catalog = new();
    private readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);
    private readonly DateTimeOffset _now = new(2026, 9, 24, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task ValidSignedSnapshot_IsApplied()
    {
        var apply = Apply(CapabilityApplyOutcome.Applied);
        var response = await SendAsync(Serialize(Create()), apply);

        AssertResponse(response, StatusCodes.Status200OK, "applied");
        Assert.Equal(1, apply.Calls);
        Assert.Equal(3, apply.Snapshot!.SiteId);
        Assert.NotEqual(Guid.Empty, apply.Delivery!.DeliveryId);
    }

    [Fact]
    public async Task ValidSignedSnapshot_WithLegacyYagotHeaders_IsApplied()
    {
        var apply = Apply(CapabilityApplyOutcome.Applied);
        var response = await SendAsync(Serialize(Create()), apply, useLegacyHeaders: true);

        AssertResponse(response, StatusCodes.Status200OK, "applied");
        Assert.Equal(1, apply.Calls);
        Assert.Equal(3, apply.Snapshot!.SiteId);
        Assert.NotEqual(Guid.Empty, apply.Delivery!.DeliveryId);
    }

    [Fact]
    public async Task InvalidSignature_IsUnauthorizedBeforeApply()
    {
        var apply = Apply(CapabilityApplyOutcome.Applied);
        var response = await SendAsync(
            Serialize(Create()),
            apply,
            signatureOverride: $"sha256={new string('0', 64)}");

        AssertResponse(response, StatusCodes.Status401Unauthorized, "authentication_failed");
        Assert.Equal(0, apply.Calls);
    }

    [Fact]
    public async Task MissingSignatureHeaders_IsRejectedBeforeApply()
    {
        var apply = Apply(CapabilityApplyOutcome.Applied);
        var response = await SendAsync(
            Serialize(Create()),
            apply,
            includeSignatureHeaders: false);

        AssertResponse(response, StatusCodes.Status400BadRequest, "invalid_headers");
        Assert.Equal(0, apply.Calls);
    }

    [Fact]
    public async Task TimestampOutsideTolerance_IsUnauthorizedBeforeApply()
    {
        var apply = Apply(CapabilityApplyOutcome.Applied);
        var response = await SendAsync(
            Serialize(Create()),
            apply,
            timestamp: _now.AddSeconds(-301).ToUnixTimeSeconds());

        AssertResponse(response, StatusCodes.Status401Unauthorized, "timestamp_outside_tolerance");
        Assert.Equal(0, apply.Calls);
    }

    [Fact]
    public async Task MalformedJson_IsBadRequestBeforeApply()
    {
        var apply = Apply(CapabilityApplyOutcome.Applied);
        var response = await SendAsync("{malformed-json", apply);

        AssertResponse(response, StatusCodes.Status400BadRequest, "malformed_json");
        Assert.Equal(0, apply.Calls);
    }

    [Fact]
    public async Task InvalidContract_IsBadRequestBeforeApply()
    {
        var apply = Apply(CapabilityApplyOutcome.Applied);
        var response = await SendAsync(Serialize(Create() with { ContractVersion = 2 }), apply);

        AssertResponse(response, StatusCodes.Status400BadRequest, "invalid_contract");
        Assert.Equal(0, apply.Calls);
    }

    [Fact]
    public async Task EqualRevisionWithDifferentHash_IsConflict()
    {
        var response = await SendAsync(
            Serialize(Create()),
            Apply(
                CapabilityApplyOutcome.EqualConflict,
                CapabilityHealthStatus.RevisionConflict));

        AssertResponse(response, StatusCodes.Status409Conflict, "equal_conflict");
    }

    [Fact]
    public async Task DuplicateDeliveryWithSamePayload_IsIdempotentSuccess()
    {
        var response = await SendAsync(
            Serialize(Create()),
            Apply(
                CapabilityApplyOutcome.DuplicateDelivery,
                original: CapabilityReceiptDecision.Applied));

        AssertResponse(response, StatusCodes.Status200OK, "duplicate_delivery");
    }

    [Fact]
    public async Task DuplicateDeliveryWithDifferentPayload_IsConflict()
    {
        var response = await SendAsync(
            Serialize(Create()),
            Apply(
                CapabilityApplyOutcome.Conflict,
                CapabilityHealthStatus.RevisionConflict,
                CapabilityReceiptDecision.Applied));

        AssertResponse(response, StatusCodes.Status409Conflict, "delivery_id_payload_conflict");
    }

    private async Task<IActionResult> SendAsync(
        string body,
        ICapabilityApplyService applyService,
        string contentType = "application/json; charset=utf-8",
        bool includeSignatureHeaders = true,
        string? signatureOverride = null,
        long? timestamp = null,
        string? deliveryId = null,
        string? keyId = null,
        bool useLegacyHeaders = false)
    {
        var rawBody = Encoding.UTF8.GetBytes(body);
        var resolvedTimestamp = timestamp ?? _now.ToUnixTimeSeconds();
        var resolvedDeliveryId = deliveryId ?? Guid.NewGuid().ToString("D");
        var resolvedKeyId = keyId ?? WebhookKeyId;
        var signature = signatureOverride ?? Sign(resolvedTimestamp, resolvedDeliveryId, rawBody);

        var httpContext = new DefaultHttpContext();
        httpContext.Request.ContentType = contentType;
        httpContext.Request.Body = new MemoryStream(rawBody);

        if (includeSignatureHeaders)
        {
            var sigHeader = useLegacyHeaders ? SiteStateWebhookAuthenticator.LegacySignatureHeaderName : SiteStateWebhookAuthenticator.SignatureHeaderName;
            var tsHeader = useLegacyHeaders ? SiteStateWebhookAuthenticator.LegacyTimestampHeaderName : SiteStateWebhookAuthenticator.TimestampHeaderName;
            var delHeader = useLegacyHeaders ? SiteStateWebhookAuthenticator.LegacyDeliveryIdHeaderName : SiteStateWebhookAuthenticator.DeliveryIdHeaderName;
            var keyHeader = useLegacyHeaders ? SiteStateWebhookAuthenticator.LegacyKeyIdHeaderName : SiteStateWebhookAuthenticator.KeyIdHeaderName;

            httpContext.Request.Headers[sigHeader] = signature;
            httpContext.Request.Headers[tsHeader] = resolvedTimestamp.ToString();
            httpContext.Request.Headers[delHeader] = resolvedDeliveryId;
            httpContext.Request.Headers[keyHeader] = resolvedKeyId;
        }

        var authenticator = new SiteStateWebhookAuthenticator(
            Options.Create(new SiteStateWebhookOptions
            {
                SiteId = 3,
                WebhookKeyId = WebhookKeyId,
                WebhookSecret = WebhookSecret,
                TimestampToleranceSeconds = 300
            }),
            new FixedTimeProvider(_now));

        var parser = new CapabilitySnapshotV1JsonParser(
            _catalog,
            Options.Create(new CapabilityIntegrationOptions { SiteId = 3 }));

        var controller = new CapabilityIntegrationController(
            authenticator,
            parser,
            applyService,
            NullLogger<CapabilityIntegrationController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };

        return await controller.Receive(CancellationToken.None);
    }

    private static string Sign(long timestamp, string deliveryId, byte[] body)
    {
        var prefix = Encoding.UTF8.GetBytes($"{timestamp}.{deliveryId}.");
        var input = new byte[prefix.Length + body.Length];
        prefix.CopyTo(input, 0);
        body.CopyTo(input, prefix.Length);
        var digest = HMACSHA256.HashData(Encoding.UTF8.GetBytes(WebhookSecret), input);
        return $"sha256={Convert.ToHexStringLower(digest)}";
    }

    private CapabilitySnapshotV1 Create()
    {
        var at = new DateTimeOffset(2026, 9, 24, 9, 55, 0, TimeSpan.Zero);
        return new(
            CapabilityContractV1.ContractVersion,
            CapabilityContractV1.CatalogVersion,
            3,
            1,
            at,
            at,
            _catalog.Modules.Select(module => new CapabilityModuleStateV1(module.Code, true)).ToArray(),
            _catalog.Features.Select(feature => new CapabilityFeatureStateV1(feature.Code, feature.ModuleCode, true)).ToArray());
    }

    private string Serialize(CapabilitySnapshotV1 snapshot) => JsonSerializer.Serialize(snapshot, _json);

    private static RecordingApplyService Apply(
        CapabilityApplyOutcome outcome,
        CapabilityHealthStatus health = CapabilityHealthStatus.Healthy,
        CapabilityReceiptDecision? original = null) =>
        new(new CapabilityApplyResult(outcome, health, original));

    private static void AssertResponse(IActionResult result, int expectedStatus, string expectedCode)
    {
        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(expectedStatus, objectResult.StatusCode);
        var response = Assert.IsType<CapabilityWebhookResponse>(objectResult.Value);
        Assert.Equal(expectedCode, response.Code);
        Assert.Equal(expectedStatus is >= 200 and < 300, response.Success);
    }

    private sealed class RecordingApplyService(CapabilityApplyResult result) : ICapabilityApplyService
    {
        public int Calls { get; private set; }
        public CapabilitySnapshotV1? Snapshot { get; private set; }
        public CapabilityDeliveryContext? Delivery { get; private set; }

        public Task<CapabilityApplyResult> ApplyAsync(
            CapabilitySnapshotV1 snapshot,
            CapabilityDeliveryContext? delivery = null,
            CancellationToken cancellationToken = default)
        {
            Calls++;
            Snapshot = snapshot;
            Delivery = delivery;
            return Task.FromResult(result);
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}

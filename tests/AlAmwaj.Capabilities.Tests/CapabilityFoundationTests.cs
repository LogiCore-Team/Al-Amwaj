using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using AlAmwaj.Core.Capabilities;
using AlAmwaj.Integration.Capabilities;
using AlAmwaj.Services.Integration;
using Xunit;

namespace AlAmwaj.Capabilities.Tests;

public sealed class CapabilityFoundationTests
{
    private static readonly IReadOnlyDictionary<string, int> ExpectedFeatureCounts =
        new Dictionary<string, int>
        {
            [CapabilityModuleCodes.Core] = 8,
            [CapabilityModuleCodes.StoreManagement] = 4,
            [CapabilityModuleCodes.Categories] = 6,
            [CapabilityModuleCodes.ProductsInventory] = 8,
            [CapabilityModuleCodes.Offers] = 6,
            [CapabilityModuleCodes.CustomerAccounts] = 5,
            [CapabilityModuleCodes.MarketingOrders] = 6,
            [CapabilityModuleCodes.SalesPos] = 8
        };

    private readonly CapabilityCatalog _catalog = new();

    [Fact]
    public void Catalog_HasExactlyEightModulesAndFiftyOneFeatures()
    {
        Assert.Equal(8, _catalog.Modules.Count);
        Assert.Equal(51, _catalog.Features.Count);
    }

    [Fact]
    public void Catalog_HasExpectedFeatureCountsAndUniqueCodes()
    {
        Assert.Equal(_catalog.Modules.Count, _catalog.Modules.Select(module => module.Code).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(_catalog.Features.Count, _catalog.Features.Select(feature => feature.Code).Distinct(StringComparer.Ordinal).Count());
        Assert.All(_catalog.Modules, module => Assert.Equal(ExpectedFeatureCounts[module.Code], module.FeatureCodes.Count));
    }

    [Fact]
    public void Catalog_AssignsEveryFeatureToExactlyOneModule()
    {
        foreach (var feature in _catalog.Features)
        {
            Assert.Equal(1, _catalog.Modules.Count(module => module.FeatureCodes.Contains(feature.Code, StringComparer.Ordinal)));
            Assert.True(_catalog.TryGetModule(feature.ModuleCode, out var module));
            Assert.Contains(feature.Code, module.FeatureCodes);
        }
    }

    [Fact]
    public void Core_CannotBeCommerciallyDisabled()
    {
        Assert.True(_catalog.TryGetModule(CapabilityModuleCodes.Core, out var core));
        Assert.True(core.IsCore);
        var evaluator = CreateEvaluator([CapabilityModuleCodes.Core], [CapabilityFeatureCodes.CoreAuthentication]);

        Assert.Equal(CapabilityEvaluationReason.CoreRequired, evaluator.EvaluateModule(CapabilityModuleCodes.Core).Reason);
        Assert.True(evaluator.EvaluateModule(CapabilityModuleCodes.Core).IsEnabled);
        Assert.Equal(CapabilityEvaluationReason.CoreRequired, evaluator.EvaluateFeature(CapabilityFeatureCodes.CoreAuthentication).Reason);
        Assert.True(evaluator.EvaluateFeature(CapabilityFeatureCodes.CoreAuthentication).IsEnabled);
    }

    [Fact]
    public void Offers_AlwaysEvaluatesNotImplemented()
    {
        var evaluator = CreateEvaluator([], []);
        var module = evaluator.EvaluateModule(CapabilityModuleCodes.Offers);
        var feature = evaluator.EvaluateFeature(CapabilityFeatureCodes.OfferDiscountPricing);

        Assert.False(module.IsEnabled);
        Assert.Equal(CapabilityEvaluationReason.NotImplemented, module.Reason);
        Assert.False(feature.IsEnabled);
        Assert.Equal(CapabilityEvaluationReason.NotImplemented, feature.Reason);
    }

    [Fact]
    public void BusinessFeature_DisabledWhenParentModuleDisabled()
    {
        var evaluator = CreateEvaluator([CapabilityModuleCodes.Categories], []);
        var feature = evaluator.EvaluateFeature(CapabilityFeatureCodes.CategoryCreate);

        Assert.False(feature.IsEnabled);
        Assert.Equal(CapabilityEvaluationReason.ModuleDisabled, feature.Reason);
    }

    [Fact]
    public void BusinessFeature_DisabledWhenFeatureExplicitlyDisabled()
    {
        var evaluator = CreateEvaluator([], [CapabilityFeatureCodes.CategoryCreate]);
        var feature = evaluator.EvaluateFeature(CapabilityFeatureCodes.CategoryCreate);

        Assert.False(feature.IsEnabled);
        Assert.Equal(CapabilityEvaluationReason.FeatureDisabled, feature.Reason);
    }

    [Fact]
    public void BusinessFeature_EnabledWhenActive()
    {
        var evaluator = CreateEvaluator([], []);
        var feature = evaluator.EvaluateFeature(CapabilityFeatureCodes.CategoryCreate);

        Assert.True(feature.IsEnabled);
        Assert.Equal(CapabilityEvaluationReason.Enabled, feature.Reason);
    }

    [Fact]
    public void UnknownCodes_EvaluateAsUnknown()
    {
        var evaluator = CreateEvaluator([], []);
        Assert.Equal(CapabilityEvaluationReason.UnknownModule, evaluator.EvaluateModule("UNKNOWN").Reason);
        Assert.Equal(CapabilityEvaluationReason.UnknownFeature, evaluator.EvaluateFeature("UNKNOWN").Reason);
    }

    [Fact]
    public void ServiceCollectionRegistration_ResolvesSingletons()
    {
        var services = new ServiceCollection();
        services.AddCapabilityFoundation();
        using var provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetService<ICapabilityCatalog>());
        Assert.NotNull(provider.GetService<ICapabilityEvaluator>());
        Assert.NotNull(provider.GetService<ICapabilityStateProvider>());
        Assert.NotNull(provider.GetService<ILocalCapabilityRuntimeState>());
        Assert.NotNull(provider.GetService<ICapabilityRuntimePublisher>());
        Assert.Same(provider.GetRequiredService<ICapabilityStateProvider>(), provider.GetRequiredService<ILocalCapabilityRuntimeState>());
    }

    private CapabilityEvaluator CreateEvaluator(IEnumerable<string> disabledModules, IEnumerable<string> disabledFeatures) =>
        new(_catalog, new TestStateProvider(disabledModules, disabledFeatures));

    private sealed class TestStateProvider(IEnumerable<string> disabledModules, IEnumerable<string> disabledFeatures) : ICapabilityStateProvider
    {
        private readonly HashSet<string> _disabledModules = new(disabledModules, StringComparer.Ordinal);
        private readonly HashSet<string> _disabledFeatures = new(disabledFeatures, StringComparer.Ordinal);

        public bool IsModuleEnabled(string moduleCode) => !_disabledModules.Contains(moduleCode);
        public bool IsFeatureEnabled(string featureCode) => !_disabledFeatures.Contains(featureCode);
    }
}

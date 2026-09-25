namespace AlAmwaj.Core.Capabilities;

public interface ICapabilityEvaluator
{
    CapabilityEvaluationResult EvaluateModule(string moduleCode);
    CapabilityEvaluationResult EvaluateFeature(string featureCode);
    bool IsModuleEnabled(string moduleCode);
    bool IsFeatureEnabled(string featureCode);
}

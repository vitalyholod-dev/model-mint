using ModelMint.Core;

namespace ModelMint.Persistence.EfCore;

/// <summary>
/// Layer strategy that generates EF Core-specific repository implementations.
/// </summary>
public sealed class EfCoreLayerStrategy : ILayerStrategy
{
    public string LayerName => "EfCore";

    public IReadOnlyList<LayerTemplateMapping> GetTemplates(IModelDescriptor model)
        => new[]
        {
            new LayerTemplateMapping
            {
                TemplateName = "EfCore/Repository",
                OutputPath = $"Repositories/{model.Name}EfCoreRepository.cs"
            }
        };

    public IModelDescriptor Transform(IModelDescriptor model) => model;
}

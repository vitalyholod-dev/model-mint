using ModelMint.Core;

namespace ModelMint.Templates;

/// <summary>
/// Layer strategy for generating Entity (domain model) classes.
/// </summary>
public sealed class EntityLayerStrategy : ILayerStrategy
{
	public string LayerName => "Entity";

	public IReadOnlyList<LayerTemplateMapping> GetTemplates(IModelDescriptor model)
			=> new[]
			{
						new LayerTemplateMapping
						{
								TemplateName = "Entity/Entity",
								OutputPath = $"Entities/{model.Name}.cs"
						}
			};

	public IModelDescriptor Transform(IModelDescriptor model) => model;
}

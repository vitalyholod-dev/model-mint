using ModelMint.Core;

namespace ModelMint.Templates;

/// <summary>
/// Layer strategy for generating Repository classes.
/// </summary>
public sealed class RepositoryLayerStrategy : ILayerStrategy
{
	public string LayerName => "Repository";

	public IReadOnlyList<LayerTemplateMapping> GetTemplates(IModelDescriptor model)
		=> new[]
		{
			new LayerTemplateMapping
			{
				TemplateName = "Repository/IRepository",
				OutputPath = $"Repositories/I{model.Name}Repository.cs"
			},
			new LayerTemplateMapping
			{
				TemplateName = "Repository/Repository",
				OutputPath = $"Repositories/{model.Name}Repository.cs"
			}
		};

	public IModelDescriptor Transform(IModelDescriptor model) => model;
}

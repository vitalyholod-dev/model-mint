using ModelMint.Core;

namespace ModelMint.Templates;

/// <summary>
/// Layer strategy for generating Service (application service) classes.
/// </summary>
public sealed class ServiceLayerStrategy : ILayerStrategy
{
	public string LayerName => "Service";

	public IReadOnlyList<LayerTemplateMapping> GetTemplates(IModelDescriptor model)
		=> new[]
		{
			new LayerTemplateMapping
			{
				TemplateName = "Service/IService",
				OutputPath = $"Services/I{model.Name}Service.cs"
			},
			new LayerTemplateMapping
			{
				TemplateName = "Service/Service",
				OutputPath = $"Services/{model.Name}Service.cs"
			}
		};

	public IModelDescriptor Transform(IModelDescriptor model) => model;
}

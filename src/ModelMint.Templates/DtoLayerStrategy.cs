using ModelMint.Core;

namespace ModelMint.Templates;

/// <summary>
/// Layer strategy for generating DTO classes.
/// </summary>
public sealed class DtoLayerStrategy : ILayerStrategy
{
	public string LayerName => "Dto";

	public IReadOnlyList<LayerTemplateMapping> GetTemplates(IModelDescriptor model)
		=> new[]
		{
			new LayerTemplateMapping
			{
				TemplateName = "Dto/Dto",
				OutputPath = $"Dtos/{model.Name}Dto.cs"
			},
			new LayerTemplateMapping
			{
				TemplateName = "Dto/Mapping",
				OutputPath = $"Dtos/{model.Name}Mapping.cs"
			}
		};

	public IModelDescriptor Transform(IModelDescriptor model) => model;
}

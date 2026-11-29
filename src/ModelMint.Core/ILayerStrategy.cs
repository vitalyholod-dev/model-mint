namespace ModelMint.Core;

/// <summary>
/// Defines how a particular architectural layer maps a model to template names.
/// </summary>
public interface ILayerStrategy
{
	/// <summary>Layer identifier (e.g. "Entity", "Dto", "Service", "Repository").</summary>
	string LayerName { get; }

	/// <summary>
	/// Returns the list of template names to render for this layer.
	/// Each template produces one output file.
	/// </summary>
	IReadOnlyList<LayerTemplateMapping> GetTemplates(IModelDescriptor model);

	/// <summary>
	/// Transforms the model descriptor before passing to templates
	/// (e.g. renaming, filtering properties for DTOs).
	/// </summary>
	IModelDescriptor Transform(IModelDescriptor model);
}

/// <summary>
/// Maps a template to its output file path.
/// </summary>
public sealed record LayerTemplateMapping
{
	public required string TemplateName { get; init; }
	public required string OutputPath { get; init; }
}

namespace ModelMint.Core;

/// <summary>
/// Orchestrates the full code generation pipeline.
/// </summary>
public interface ICodeGenerator
{
	/// <summary>
	/// Generates all files for the given model across all registered layers.
	/// </summary>
	IReadOnlyList<GeneratedFile> Generate(IModelDescriptor model, GenerationContext context);

	/// <summary>
	/// Generates files for a specific layer only.
	/// </summary>
	IReadOnlyList<GeneratedFile> GenerateLayer(IModelDescriptor model, string layer, GenerationContext context);

	/// <summary>
	/// Writes generated files to disk under the specified output directory.
	/// </summary>
	void WriteToDisk(IReadOnlyList<GeneratedFile> files, string outputDirectory);
}

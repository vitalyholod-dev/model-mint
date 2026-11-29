using ModelMint.Core.Domains;

namespace ModelMint.Core.Generation;

/// <summary>Turns a domain into the files of one output language.</summary>
public interface ICodeGenerator
{
	/// <summary>Language key of the generated files, for example "CSharp" or "TypeScript".</summary>
	string Language { get; }

	/// <summary>Validate the domain and render every file the selected layout asks for.</summary>
	IReadOnlyList<GeneratedFile> Generate(Domain domain, GenerationContext context);
}

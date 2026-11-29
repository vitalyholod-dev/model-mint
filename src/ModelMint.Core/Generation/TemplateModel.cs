using ModelMint.Core.Domains;
using ModelMint.Core.Types;

namespace ModelMint.Core.Generation;

/// <summary>
/// What a template renders: the domain, the classes the file covers, the single class when the
/// file is about one class, the enums a file declares, and the unit fragment to include. Templates
/// read "domain", "classes", "cls", "enums" and "fragment".
/// </summary>
public sealed class TemplateModel
{
	public required Domain Domain { get; init; }

	public required GenerationContext Context { get; init; }

	/// <summary>Unit being rendered, for example "Entity" or "DtoInterface".</summary>
	public string Unit { get; init; } = string.Empty;

	/// <summary>Template the file wrapper includes for each class, for example "CSharp/Entity".</summary>
	public string Fragment { get; init; } = string.Empty;

	/// <summary>Header written at the top of the rendered file.</summary>
	public string FileHeader { get; init; } = string.Empty;

	/// <summary>Class the file is about; null for a whole-domain file.</summary>
	public ClassDescription? Class { get; init; }

	/// <summary>
	/// True when the fragment talks about the domain as a whole (a list of type aliases, for
	/// example) and must be rendered once instead of once per class.
	/// </summary>
	public bool DomainScoped { get; init; }

	/// <summary>Classes a whole-domain file renders; null means every class of the domain.</summary>
	public IReadOnlyList<ClassDescription>? Classes { get; init; }

	/// <summary>Enums a file declares; null means every enum of the domain.</summary>
	public IReadOnlyList<EnumDescription>? Enums { get; init; }

	/// <summary>
	/// True when the file is built out of enums instead of classes: the wrapper renders the fragment
	/// once per enum of <see cref="Enums"/>.
	/// </summary>
	public bool EnumScoped { get; init; }

	/// <summary>using directives the rendered file needs; empty for languages without them.</summary>
	public IReadOnlyList<string> Usings { get; init; } = [];

	/// <summary>Named types the file declares for the target language.</summary>
	public IReadOnlyList<DataType> TypeAliases { get; init; } = [];

	public bool IsWholeDomainFile => Class is null;
}

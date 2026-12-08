using ModelMint.Core.Domains;

namespace ModelMint.Templates;

/// <summary>
/// One kind of file a generator produces: which fragment renders it, and where its files land in
/// each layout. Per class "Entities/Customer.cs", per domain "Sales.Entities.cs".
/// </summary>
public sealed record GenerationUnit
{
	/// <summary>Unit name reported on generated files, for example "Entity".</summary>
	public required string Name { get; init; }

	/// <summary>Fragment template the file wrapper includes, for example "CSharp/Entity".</summary>
	public required string Fragment { get; init; }

	/// <summary>Folder for per-class files, and the middle part of a whole-domain file name.</summary>
	public required string Folder { get; init; }

	/// <summary>File extension including the dot, for example ".cs".</summary>
	public required string Extension { get; init; }

	/// <summary>Appended to the class name in per-class file names, for example "Dto".</summary>
	public string Suffix { get; init; } = string.Empty;

	/// <summary>Abstract classes are inherited from, they are not stored or transferred.</summary>
	public bool SkipAbstractClasses { get; init; }

	/// <summary>Owned types are held by their owner, so this unit renders the classes with their own identity.</summary>
	public bool SkipOwnedClasses { get; init; }

	/// <summary>This unit exists for owned types only, one file per owned type.</summary>
	public bool OnlyOwnedClasses { get; init; }

	/// <summary>The fragment describes the domain as a whole and is rendered once.</summary>
	public bool DomainScoped { get; init; }

	/// <summary>Lines written after the header: "using" directives in C#, imports in TypeScript.</summary>
	public IReadOnlyList<string> Usings { get; init; } = [];

	public string PathFor(ClassDescription cls) => $"{Folder}/{cls.Name}{Suffix}{Extension}";

	public string PathFor(EnumDescription enm) => $"{Folder}/{enm.Name}{Suffix}{Extension}";

	public string PathFor(Domain domain) => $"{domain.Name}.{Folder}{Extension}";
}

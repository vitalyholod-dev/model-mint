namespace ModelMint.Core.Domains;

/// <summary>
/// A property of a class, described by a semantic type name ("money", "string256") instead of
/// a CLR type. Length and numeric precision belong to the type, not to the property.
/// </summary>
public sealed class PropertyDescription
{
	public required string Name { get; init; }

	/// <summary>Semantic type name, resolved through the domain's <see cref="Types.TypeFactory"/>.</summary>
	public required string Type { get; init; }

	/// <summary>Distinguishes a single value from a collection of values.</summary>
	public bool IsCollection { get; init; }

	/// <summary>Unset renders the property as nullable in C# and optional in TypeScript.</summary>
	public bool IsRequired { get; init; }

	/// <summary>Primary key of the class.</summary>
	public bool IsKey { get; init; }

	/// <summary>Computed by the store: read-only in generated code and skipped by mapping and writes.</summary>
	public bool IsComputed { get; init; }

	/// <summary>Comment rendered as XML doc in C# and as JSDoc in TypeScript.</summary>
	public string? Description { get; init; }

	/// <summary>Literal default value written into generated code, when there is one.</summary>
	public string? DefaultValue { get; init; }

	/// <summary>Type and dimensionality as one string, used in rule messages.</summary>
	public string Signature => IsCollection ? $"{Type}[]" : Type;

	public override string ToString() => $"{Name}: {Signature}{(IsRequired ? string.Empty : "?")}";
}

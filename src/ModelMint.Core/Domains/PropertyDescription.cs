namespace ModelMint.Core.Domains;

/// <summary>
/// A property of a class, described by a semantic type name ("money", "string256") or by an enum
/// of the domain, instead of a CLR type. Length and numeric precision belong to the type, not to
/// the property.
/// </summary>
public sealed class PropertyDescription
{
	public required string Name { get; init; }

	/// <summary>Type name: an enum of the domain, or a semantic type from its <see cref="Types.TypeFactory"/>.</summary>
	public required string Type { get; init; }

	/// <summary>Distinguishes a single value from a collection of values.</summary>
	public bool IsCollection { get; init; }

	/// <summary>Unset renders the property as nullable in C# and optional in TypeScript.</summary>
	public bool IsRequired { get; init; }

	/// <summary>Primary key of the class.</summary>
	public bool IsKey { get; init; }

	/// <summary>Computed by the store: read-only in generated code and skipped by mapping and writes.</summary>
	public bool IsComputed { get; init; }

	/// <summary>
	/// Marks a property whose type is a state enum as the place the state changes: the generated
	/// rules for that state are meant for it. Marking a property whose type is not a state is a
	/// violation, and holding a state without marking it is reported as a warning.
	/// </summary>
	public bool IsState { get; init; }

	/// <summary>
	/// The value is kept in one JSON column instead of in columns of its own. Legal only on a
	/// property whose type is an owned type of the domain, and only on the owned type the owner
	/// reaches directly: an owned type nested inside another one lives in the same JSON document.
	/// </summary>
	public bool IsJson { get; init; }

	/// <summary>Comment rendered as XML doc in C# and as JSDoc in TypeScript.</summary>
	public string? Description { get; init; }

	/// <summary>Literal default value written into generated code, when there is one.</summary>
	public string? DefaultValue { get; init; }

	/// <summary>Type and dimensionality as one string, used in rule messages.</summary>
	public string Signature => IsCollection ? $"{Type}[]" : Type;

	public override string ToString() => $"{Name}: {Signature}{(IsRequired ? string.Empty : "?")}";
}

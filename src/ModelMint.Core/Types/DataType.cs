namespace ModelMint.Core.Types;

/// <summary>
/// A semantic data type: a language-neutral name ("money", "string256") resolved to the
/// names and constraints each output language needs. Generated code never works with a raw
/// CLR type name unless a semantic type resolves to it.
/// </summary>
public sealed record DataType(
		string Name,
		TypeKind Kind,
		string CSharpName,
		string TypeScriptName,
		string SqlName,
		int? MaxLength = null,
		int? Precision = null,
		int? Scale = null,
		string? Description = null)
{
	/// <summary>True for the integer, decimal and floating-point families.</summary>
	public bool IsNumeric => Kind is TypeKind.Integer or TypeKind.Decimal or TypeKind.Floating;

	/// <summary>True for a type that is a named set of members rather than a scalar value.</summary>
	public bool IsEnum => Kind == TypeKind.Enum;

	/// <summary>True for a type that is a class of the domain owned by the class that holds it.</summary>
	public bool IsOwned => Kind == TypeKind.Owned;

	/// <summary>True when the type carries a length constraint (string256, char10, binary64).</summary>
	public bool HasLengthConstraint => MaxLength is > 0;
}

/// <summary>Category of a semantic type, used by templates to pick defaults.</summary>
public enum TypeKind
{
	String,
	Text,
	Integer,
	Decimal,
	Floating,
	Boolean,
	Guid,
	DateTime,
	Binary,
	Enum,
	Owned
}

namespace ModelMint.Core.Domains;

/// <summary>How many instances of the target class a relation points to.</summary>
public enum RelationCardinality
{
	One,
	Many
}

/// <summary>Navigation from one class of a domain to another class of the same domain.</summary>
public sealed class RelationDescription
{
	public required string Name { get; init; }

	/// <summary>Target class; checked by <see cref="Rules.DomainRules.RelationTargetsExist"/>.</summary>
	public required string TargetClass { get; init; }

	public RelationCardinality Cardinality { get; init; } = RelationCardinality.One;

	/// <summary>Unset renders the navigation as nullable in C# and optional in TypeScript.</summary>
	public bool IsRequired { get; init; }

	/// <summary>Comment rendered as XML doc in C# and as JSDoc in TypeScript.</summary>
	public string? Description { get; init; }

	/// <summary>Name of the navigation going back to this class, when the domain declares one.</summary>
	public string? BackrefName { get; init; }

	public bool IsCollection => Cardinality == RelationCardinality.Many;

	public override string ToString() => $"{Name}: {(IsCollection ? TargetClass + "[]" : TargetClass)}";
}

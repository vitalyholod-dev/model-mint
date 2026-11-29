namespace ModelMint.Core.Domains;

/// <summary>
/// One class of a domain: its own comment, its properties and its relations to other classes
/// of the same domain. The namespace comes from the domain, not from the class.
/// </summary>
public sealed class ClassDescription
{
	public required string Name { get; init; }

	/// <summary>Comment rendered as XML doc in C# and as JSDoc in TypeScript.</summary>
	public string? Description { get; init; }

	public bool IsAbstract { get; init; }

	/// <summary>Name of a base class inside the same domain.</summary>
	public string? BaseClassName { get; init; }

	public IReadOnlyList<PropertyDescription> Properties { get; init; } = [];

	public IReadOnlyList<RelationDescription> Relations { get; init; } = [];

	public override string ToString() => $"{Name} ({Properties.Count} properties, {Relations.Count} relations)";
}

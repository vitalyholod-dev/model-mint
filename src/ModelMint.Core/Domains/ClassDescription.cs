using ModelMint.Core.Types;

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

	/// <summary>
	/// Owned type: a class that exists only inside the class that owns it. It declares no key of
	/// its own — its owner supplies the identity — and is held by a property of that owner whose
	/// type names it. An owner may keep the whole value in one JSON column.
	/// </summary>
	public bool IsOwned { get; init; }

	/// <summary>Name of a base class inside the same domain.</summary>
	public string? BaseClassName { get; init; }

	public IReadOnlyList<PropertyDescription> Properties { get; init; } = [];

	public IReadOnlyList<RelationDescription> Relations { get; init; } = [];

	/// <summary>
	/// The class as a semantic type, so a property of its owner can name it the way it names
	/// "money" or an enum of the domain. SQL keeps the value in one column of text.
	/// </summary>
	public DataType AsOwnedType =>
			new(Name, TypeKind.Owned, Name, Name, "nvarchar(max)", Description: Description);

	public override string ToString() => $"{Name} ({Properties.Count} properties, {Relations.Count} relations)";
}

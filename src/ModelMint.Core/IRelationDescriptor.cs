namespace ModelMint.Core;

/// <summary>
/// Describes a navigation relation between entities.
/// </summary>
public interface IRelationDescriptor
{
	/// <summary>Navigation property name.</summary>
	string Name { get; }

	/// <summary>Target entity type name.</summary>
	string TargetTypeName { get; }

	/// <summary>Whether this is a collection (one-to-many) or single reference (one-to-one).</summary>
	bool IsCollection { get; }

	/// <summary>Whether the relation is required (non-nullable).</summary>
	bool IsRequired { get; }

	/// <summary>Whether this is the inverse navigation property.</summary>
	bool IsInverse { get; }

	/// <summary>Foreign key property name, if applicable.</summary>
	string? ForeignKeyName { get; }
}

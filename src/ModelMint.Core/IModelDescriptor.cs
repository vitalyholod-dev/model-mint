namespace ModelMint.Core;

/// <summary>
/// Describes a model entity (domain object) for code generation.
/// </summary>
public interface IModelDescriptor
{
	/// <summary>Entity name in PascalCase (e.g. "Customer").</summary>
	string Name { get; }

	/// <summary>Namespace for the generated code.</summary>
	string Namespace { get; }

	/// <summary>All properties of the entity.</summary>
	IReadOnlyList<IPropertyDescriptor> Properties { get; }

	/// <summary>All navigation relations.</summary>
	IReadOnlyList<IRelationDescriptor> Relations { get; }

	/// <summary>Whether the entity is an abstract base class.</summary>
	bool IsAbstract { get; }

	/// <summary>Base type name, if the entity inherits from another entity.</summary>
	string? BaseTypeName { get; }

	/// <summary>Additional metadata (key-value pairs for custom template logic).</summary>
	IReadOnlyDictionary<string, object?> Metadata { get; }
}

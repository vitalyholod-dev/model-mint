namespace ModelMint.Core;

/// <summary>
/// Describes a single property of a model entity.
/// </summary>
public interface IPropertyDescriptor
{
	/// <summary>Property name in PascalCase.</summary>
	string Name { get; }

	/// <summary>CLR type name (e.g. "string", "int", "DateTime").</summary>
	string TypeName { get; }

	/// <summary>Whether the property is nullable.</summary>
	bool IsNullable { get; }

	/// <summary>Whether this property is the primary key.</summary>
	bool IsPrimaryKey { get; }

	/// <summary>Whether this property is a foreign key.</summary>
	bool IsForeignKey { get; }

	/// <summary>Maximum length for string properties, if applicable.</summary>
	int? MaxLength { get; }

	/// <summary>Default value expression, if any.</summary>
	string? DefaultValue { get; }

	/// <summary>Whether the property is read-only.</summary>
	bool IsReadOnly { get; }

	/// <summary>Whether the property is a computed/derived value.</summary>
	bool IsComputed { get; }
}

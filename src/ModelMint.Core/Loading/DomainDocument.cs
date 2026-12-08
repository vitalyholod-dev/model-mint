using YamlDotNet.Serialization;

namespace ModelMint.Core.Loading;

/// <summary>
/// Shape of a domain description file. These types exist only to read YAML; the model the
/// rest of the library works with is <see cref="Domains.Domain"/>.
/// </summary>
internal sealed class DomainDocument
{
	[YamlMember(Alias = "name", ApplyNamingConventions = false)]
	public string? Name { get; set; }

	[YamlMember(Alias = "namespace", ApplyNamingConventions = false)]
	public string? Namespace { get; set; }

	[YamlMember(Alias = "description", ApplyNamingConventions = false)]
	public string? Description { get; set; }

	[YamlMember(Alias = "types", ApplyNamingConventions = false)]
	public List<TypeDocument>? Types { get; set; }

	[YamlMember(Alias = "rules", ApplyNamingConventions = false)]
	public Dictionary<string, object?>? Rules { get; set; }

	[YamlMember(Alias = "classes", ApplyNamingConventions = false)]
	public List<ClassDocument>? Classes { get; set; }

	[YamlMember(Alias = "enums", ApplyNamingConventions = false)]
	public List<EnumDocument>? Enums { get; set; }
}

internal sealed class TypeDocument
{
	[YamlMember(Alias = "name", ApplyNamingConventions = false)]
	public string? Name { get; set; }

	[YamlMember(Alias = "kind", ApplyNamingConventions = false)]
	public string? Kind { get; set; }

	[YamlMember(Alias = "csharp", ApplyNamingConventions = false)]
	public string? CSharp { get; set; }

	[YamlMember(Alias = "typescript", ApplyNamingConventions = false)]
	public string? TypeScript { get; set; }

	[YamlMember(Alias = "sql", ApplyNamingConventions = false)]
	public string? Sql { get; set; }

	[YamlMember(Alias = "max_length", ApplyNamingConventions = false)]
	public int? MaxLength { get; set; }

	[YamlMember(Alias = "precision", ApplyNamingConventions = false)]
	public int? Precision { get; set; }

	[YamlMember(Alias = "scale", ApplyNamingConventions = false)]
	public int? Scale { get; set; }

	[YamlMember(Alias = "description", ApplyNamingConventions = false)]
	public string? Description { get; set; }
}

internal sealed class ClassDocument
{
	[YamlMember(Alias = "name", ApplyNamingConventions = false)]
	public string? Name { get; set; }

	[YamlMember(Alias = "description", ApplyNamingConventions = false)]
	public string? Description { get; set; }

	[YamlMember(Alias = "abstract", ApplyNamingConventions = false)]
	public bool IsAbstract { get; set; }

	[YamlMember(Alias = "owned", ApplyNamingConventions = false)]
	public bool IsOwned { get; set; }

	[YamlMember(Alias = "base", ApplyNamingConventions = false)]
	public string? BaseClassName { get; set; }

	[YamlMember(Alias = "properties", ApplyNamingConventions = false)]
	public List<PropertyDocument>? Properties { get; set; }

	[YamlMember(Alias = "relations", ApplyNamingConventions = false)]
	public List<RelationDocument>? Relations { get; set; }
}

internal sealed class PropertyDocument
{
	[YamlMember(Alias = "name", ApplyNamingConventions = false)]
	public string? Name { get; set; }

	[YamlMember(Alias = "type", ApplyNamingConventions = false)]
	public string? Type { get; set; }

	[YamlMember(Alias = "collection", ApplyNamingConventions = false)]
	public bool IsCollection { get; set; }

	[YamlMember(Alias = "required", ApplyNamingConventions = false)]
	public bool IsRequired { get; set; }

	[YamlMember(Alias = "key", ApplyNamingConventions = false)]
	public bool IsKey { get; set; }

	[YamlMember(Alias = "computed", ApplyNamingConventions = false)]
	public bool IsComputed { get; set; }

	[YamlMember(Alias = "state", ApplyNamingConventions = false)]
	public bool IsState { get; set; }

	[YamlMember(Alias = "json", ApplyNamingConventions = false)]
	public bool IsJson { get; set; }

	[YamlMember(Alias = "default", ApplyNamingConventions = false)]
	public string? DefaultValue { get; set; }

	[YamlMember(Alias = "description", ApplyNamingConventions = false)]
	public string? Description { get; set; }
}

internal sealed class RelationDocument
{
	[YamlMember(Alias = "name", ApplyNamingConventions = false)]
	public string? Name { get; set; }

	[YamlMember(Alias = "target", ApplyNamingConventions = false)]
	public string? TargetClass { get; set; }

	[YamlMember(Alias = "cardinality", ApplyNamingConventions = false)]
	public string? Cardinality { get; set; }

	[YamlMember(Alias = "required", ApplyNamingConventions = false)]
	public bool IsRequired { get; set; }

	[YamlMember(Alias = "backref", ApplyNamingConventions = false)]
	public string? BackrefName { get; set; }

	[YamlMember(Alias = "description", ApplyNamingConventions = false)]
	public string? Description { get; set; }
}

internal sealed class EnumDocument
{
	[YamlMember(Alias = "name", ApplyNamingConventions = false)]
	public string? Name { get; set; }

	[YamlMember(Alias = "kind", ApplyNamingConventions = false)]
	public string? Kind { get; set; }

	[YamlMember(Alias = "description", ApplyNamingConventions = false)]
	public string? Description { get; set; }

	[YamlMember(Alias = "initial", ApplyNamingConventions = false)]
	public string? InitialState { get; set; }

	[YamlMember(Alias = "members", ApplyNamingConventions = false)]
	public List<EnumMemberDocument>? Members { get; set; }

	[YamlMember(Alias = "transitions", ApplyNamingConventions = false)]
	public List<TransitionDocument>? Transitions { get; set; }
}

internal sealed class EnumMemberDocument
{
	[YamlMember(Alias = "name", ApplyNamingConventions = false)]
	public string? Name { get; set; }

	[YamlMember(Alias = "value", ApplyNamingConventions = false)]
	public int? Value { get; set; }

	[YamlMember(Alias = "description", ApplyNamingConventions = false)]
	public string? Description { get; set; }
}

internal sealed class TransitionDocument
{
	[YamlMember(Alias = "from", ApplyNamingConventions = false)]
	public string? From { get; set; }

	/// <summary>
	/// Either one state name or a list of them, so "to: Cancelled" and "to: [Paid, Cancelled]"
	/// both read naturally. The loader normalizes both into a list.
	/// </summary>
	[YamlMember(Alias = "to", ApplyNamingConventions = false)]
	public object? To { get; set; }

	[YamlMember(Alias = "description", ApplyNamingConventions = false)]
	public string? Description { get; set; }
}

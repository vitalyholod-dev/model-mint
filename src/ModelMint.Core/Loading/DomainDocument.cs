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

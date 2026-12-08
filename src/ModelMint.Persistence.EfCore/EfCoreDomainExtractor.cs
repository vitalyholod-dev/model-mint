using System.Collections;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using ModelMint.Core.Domains;
using ModelMint.Core.Types;

namespace ModelMint.Persistence.EfCore;

/// <summary>
/// Reads an EF Core <see cref="IModel"/> and produces a ModelMint <see cref="Domain"/>: the same
/// object a YAML file produces, so an existing DbContext can be generated from as well. CLR types
/// become semantic types through <see cref="TypeFactory.ResolveClrType"/> — a varchar(256) column
/// turns into "string256", a numeric(18,2) column into "money".
/// </summary>
public static class EfCoreDomainExtractor
{
	/// <summary>
	/// The annotation EF Core puts on the entity type that starts a JSON column. Only that outermost
	/// type carries it, so the annotation is what tells a held owned type from a JSON value.
	/// </summary>
	private const string ContainerColumnName = "Relational:ContainerColumnName";

	/// <summary>
	/// Builds a domain from a live context. The design-time model of the context is read, because
	/// the model a context runs on is read-optimized and no longer stores the facets — string
	/// length, decimal precision — that give the semantic types their names.
	/// </summary>
	public static Domain Extract(DbContext context, string name, string rootNamespace, string? description = null)
	{
		ArgumentNullException.ThrowIfNull(context);

		return Extract(context.GetService<IDesignTimeModel>().Model, name, rootNamespace, description);
	}

	/// <summary>
	/// Builds a domain out of the entity types of the model: the ones with a key of their own become
	/// classes, and the owned types they hold become owned classes — a navigation pointing at an
	/// owned type comes back as a property of the class that holds it. Pass the design-time model
	/// (<c>context.GetService&lt;IDesignTimeModel&gt;().Model</c>) when the facets of columns should
	/// reach the domain. The namespace belongs to the domain, so entity types that live in several
	/// namespaces share the one given here.
	/// </summary>
	public static Domain Extract(IModel efModel, string name, string rootNamespace, string? description = null)
	{
		ArgumentNullException.ThrowIfNull(efModel);
		ArgumentException.ThrowIfNullOrWhiteSpace(name);
		ArgumentException.ThrowIfNullOrWhiteSpace(rootNamespace);

		var modelTypes = efModel.GetEntityTypes().ToList();

		var entityTypes = modelTypes
				.Where(entityType => !entityType.IsOwned())
				.OrderBy(entityType => entityType.ShortName(), StringComparer.Ordinal)
				.ToList();

		// The model gives an owned type one entity type per place it is held — an Address held twice
		// is two entity types — while the domain wants the class once. The first entity type of each
		// CLR type describes it.
		var ownedTypes = modelTypes
				.Where(entityType => entityType.IsOwned())
				.GroupBy(entityType => entityType.ClrType)
				.Select(group => group.OrderBy(entityType => entityType.Name, StringComparer.Ordinal).First())
				.OrderBy(entityType => entityType.ShortName(), StringComparer.Ordinal)
				.ToList();

		// A property naming an owned type names the class the domain will find it under.
		var ownedClasses = ownedTypes.ToDictionary(
				entityType => entityType.ClrType,
				entityType => entityType.ShortName());

		var types = TypeFactory.CreateDefault();
		var names = entityTypes.Select(entityType => entityType.ShortName()).ToList();

		// Bases first: a class may reference its base class, and reading the domain in dependency
		// order keeps that reference meaningful for whoever consumes it. Owned types come after the
		// classes that hold them, which is the order a domain file would write them in.
		var classes = entityTypes
				.Select(entityType => ExtractClass(entityType, types, names, ownedClasses))
				.Concat(ownedTypes.Select(entityType => ExtractOwnedClass(entityType, types, ownedClasses)))
				.OrderBy(cls => cls.BaseClassName is null ? 0 : 1)
				.ThenBy(cls => cls.IsOwned ? 1 : 0)
				.ThenBy(cls => cls.Name, StringComparer.Ordinal)
				.ToList();

		return new Domain
		{
			Name = name,
			Namespace = rootNamespace,
			Description = description,
			Classes = classes,
			Types = types
		};
	}

	private static ClassDescription ExtractClass(
			IEntityType entityType,
			TypeFactory types,
			IReadOnlyList<string> knownClasses,
			IReadOnlyDictionary<Type, string> ownedClasses)
	{
		var primaryKey = entityType.FindPrimaryKey();

		return new ClassDescription
		{
			Name = entityType.ShortName(),
			Description = entityType.GetComment(),
			IsAbstract = entityType.ClrType.IsAbstract,
			BaseClassName = entityType.BaseType?.ShortName(),
			Properties = [
					.. entityType.GetDeclaredProperties()
							// A shadow property (the discriminator column of a table-per-hierarchy
							// inheritance, for one) has no member in the class, so it is not a
							// property of the generated class either.
							.Where(property => !property.IsShadowProperty())
							.Select(property => ExtractProperty(property, types, primaryKey)),
					// A navigation pointing at an owned type is not a relation between two classes:
					// the owned type has no identity of its own, so it comes back as a property.
					.. entityType.GetDeclaredNavigations()
							.Select(navigation => ExtractOwnedNavigation(navigation, ownedClasses))
							.Where(property => property is not null)
							.Select(property => property!)
			],
			Relations = entityType.GetDeclaredNavigations()
					.Select(navigation => ExtractNavigation(navigation, knownClasses))
					.Where(relation => relation is not null)
					.Select(relation => relation!)
					.ToList()
		};
	}

	/// <summary>
	/// An owned class as the domain describes it: without a key, without relations, and without a
	/// table of its own — only the class that holds it says where it is stored.
	/// </summary>
	private static ClassDescription ExtractOwnedClass(
			IEntityType entityType,
			TypeFactory types,
			IReadOnlyDictionary<Type, string> ownedClasses) =>
			new()
			{
				Name = entityType.ShortName(),
				Description = entityType.GetComment(),
				IsOwned = true,
				Properties = [
						.. entityType.GetDeclaredProperties()
								// The key of an owned type is made of the key of its owner, so it is
								// written as shadow properties on the owned type and is not a member
								// of the class.
								.Where(property => !property.IsShadowProperty())
								.Select(property => ExtractProperty(property, types, primaryKey: null)),
						.. entityType.GetDeclaredNavigations()
								.Select(navigation => ExtractOwnedNavigation(navigation, ownedClasses))
								.Where(property => property is not null)
								.Select(property => property!)
				],
				Relations = []
			};

	/// <summary>
	/// The property a navigation to an owned type becomes: the class it names, whether it holds one
	/// value or a list of them, and whether the owner keeps it as one JSON value. Only the outermost
	/// owned type carries the JSON marker, so an owned type nested inside one is not marked.
	/// </summary>
	private static PropertyDescription? ExtractOwnedNavigation(
			INavigation navigation,
			IReadOnlyDictionary<Type, string> ownedClasses)
	{
		var target = navigation.TargetEntityType;
		if (!target.IsOwned() || !ownedClasses.TryGetValue(target.ClrType, out var className))
			return null;

		return new PropertyDescription
		{
			Name = navigation.Name,
			Type = className,
			IsCollection = navigation.IsCollection,
			IsRequired = navigation.ForeignKey.IsRequired,
			IsJson = target.FindAnnotation(ContainerColumnName)?.Value is string column && column.Length > 0
		};
	}

	private static PropertyDescription ExtractProperty(IProperty property, TypeFactory types, IKey? primaryKey)
	{
		var underlying = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
		var element = ElementOf(underlying);
		var semantic = ResolveSemantic(property, element, types);

		return new PropertyDescription
		{
			Name = property.Name,
			Type = semantic.Name,
			IsCollection = element != underlying,
			IsRequired = !property.IsNullable,
			IsKey = primaryKey?.Properties.Contains(property) == true,
			IsComputed = property.ValueGenerated == ValueGenerated.OnAddOrUpdate,
			Description = property.GetComment(),
			DefaultValue = LiteralOf(property)
		};
	}

	private static RelationDescription? ExtractNavigation(INavigation navigation, IReadOnlyList<string> knownClasses)
	{
		var target = navigation.TargetEntityType.ShortName();

		// An owned type has no class of its own in the generated code, so a navigation pointing at
		// one is not a relation between two generated classes.
		if (navigation.TargetEntityType.IsOwned() || !knownClasses.Contains(target, StringComparer.Ordinal))
			return null;

		var foreignKey = navigation.ForeignKey;
		var inverse = ReferenceEquals(navigation, foreignKey.DependentToPrincipal)
				? foreignKey.PrincipalToDependent
				: foreignKey.DependentToPrincipal;

		// EF Core 8 carries no comment for a navigation, so a relation read from a model is
		// documented by the code generator instead.
		return new RelationDescription
		{
			Name = navigation.Name,
			TargetClass = target,
			Cardinality = navigation.IsCollection ? RelationCardinality.Many : RelationCardinality.One,
			IsRequired = foreignKey.IsRequired,
			BackrefName = inverse?.Name
		};
	}

	private static DataType ResolveSemantic(IProperty property, Type element, TypeFactory types)
	{
		try
		{
			return types.ResolveClrType(element, property.GetMaxLength(), property.GetPrecision(), property.GetScale());
		}
		catch (UnknownTypeException exception)
		{
			throw new InvalidOperationException(
					$"Cannot express {property.DeclaringType.ShortName()}.{property.Name} of type "
					+ $"{element.Name} as a semantic type. Register it in the domain or map it to a supported type.",
					exception);
		}
	}

	/// <summary>
	/// The type of one element: a property stored as a collection (a JSON column, most often)
	/// describes its element, everything else describes itself.
	/// </summary>
	private static Type ElementOf(Type clrType)
	{
		var type = Nullable.GetUnderlyingType(clrType) ?? clrType;
		if (type == typeof(string) || !typeof(IEnumerable).IsAssignableFrom(type))
			return type;

		foreach (var candidate in type.GetInterfaces().Append(type))
		{
			if (candidate.IsGenericType && candidate.GetGenericTypeDefinition() == typeof(IEnumerable<>))
				return candidate.GetGenericArguments()[0];
		}

		return type;
	}

	/// <summary>
	/// A store default written as a C# literal: a number, a piece of text, a flag. A default that is
	/// just the zero of its type is left out — the generated type already starts there — and a date
	/// or a guid default has no literal worth generating.
	/// </summary>
	private static string? LiteralOf(IProperty property)
	{
		var value = property.GetDefaultValue();
		if (value is null)
			return null;

		var type = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
		if (IsZeroOf(type, value))
			return null;

		switch (Type.GetTypeCode(value.GetType()))
		{
			case TypeCode.Boolean:
				return (bool)value ? "true" : "false";
			case TypeCode.String:
				return "\"" + value.ToString()?.Replace("\"", "\\\"") + "\"";
			case TypeCode.Char:
				return "'" + value + "'";
			case TypeCode.SByte:
			case TypeCode.Byte:
			case TypeCode.Int16:
			case TypeCode.UInt16:
			case TypeCode.Int32:
			case TypeCode.UInt32:
			case TypeCode.Int64:
			case TypeCode.UInt64:
			case TypeCode.Single:
			case TypeCode.Double:
			case TypeCode.Decimal:
				return ((IFormattable)value).ToString(null, CultureInfo.InvariantCulture);
			default:
				return null;
		}
	}

	/// <summary>Whether a default is the zero value its type starts at anyway.</summary>
	private static bool IsZeroOf(Type clrType, object value) =>
			clrType.IsValueType && value.GetType() == clrType && Activator.CreateInstance(clrType)?.Equals(value) == true;
}

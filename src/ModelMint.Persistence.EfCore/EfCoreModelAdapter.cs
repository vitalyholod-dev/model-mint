using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using ModelMint.Core;

namespace ModelMint.Persistence.EfCore;

/// <summary>
/// Extracts <see cref="IModelDescriptor"/> instances from an EF Core <see cref="IModel"/>.
/// </summary>
public static class EfCoreModelAdapter
{
	/// <summary>
	/// Extracts all entity descriptors from the given EF Core model.
	/// </summary>
	public static IReadOnlyList<IModelDescriptor> ExtractAll(IModel efModel, string rootNamespace)
	{
		return efModel.GetEntityTypes()
				.Where(et => !et.IsOwned())
				.Select(et => Extract(et, rootNamespace))
				.ToList();
	}

	/// <summary>
	/// Extracts a single entity descriptor by CLR type name.
	/// Accepts either the full name ("MyApp.Domain.Customer") or the short one ("Customer").
	/// </summary>
	public static IModelDescriptor? Extract(IModel efModel, string entityTypeName, string rootNamespace)
	{
		var entityType = FindEntityType(efModel, entityTypeName);
		return entityType is null ? null : Extract(entityType, rootNamespace);
	}

	private static IEntityType? FindEntityType(IModel efModel, string entityTypeName)
	{
		// FindEntityType resolves namespace-qualified names only, so a short name such as
		// "Customer" would silently return null without this fallback.
		return efModel.FindEntityType(entityTypeName)
				?? efModel.GetEntityTypes().FirstOrDefault(et =>
						string.Equals(et.ClrType.Name, entityTypeName, StringComparison.Ordinal)
						|| string.Equals(et.ShortName(), entityTypeName, StringComparison.Ordinal));
	}

	private static readonly Dictionary<Type, string> CSharpTypeNames = new()
	{
		[typeof(bool)] = "bool",
		[typeof(byte)] = "byte",
		[typeof(sbyte)] = "sbyte",
		[typeof(short)] = "short",
		[typeof(ushort)] = "ushort",
		[typeof(int)] = "int",
		[typeof(uint)] = "uint",
		[typeof(long)] = "long",
		[typeof(ulong)] = "ulong",
		[typeof(char)] = "char",
		[typeof(float)] = "float",
		[typeof(double)] = "double",
		[typeof(decimal)] = "decimal",
		[typeof(string)] = "string",
		[typeof(object)] = "object"
	};

	/// <summary>
	/// Maps a CLR type to the C# keyword generated code should use, so templates get
	/// "int" instead of "Int32". Nullable value types are unwrapped because the templates
	/// append the "?" themselves from IsNullable.
	/// </summary>
	private static string ToTypeName(Type clrType)
	{
		var type = Nullable.GetUnderlyingType(clrType) ?? clrType;
		return CSharpTypeNames.TryGetValue(type, out var keyword) ? keyword : type.Name;
	}

	private static IModelDescriptor Extract(IEntityType entityType, string rootNamespace)
	{
		var clrType = entityType.ClrType;
		var ns = clrType.Namespace ?? rootNamespace;
		var primaryKey = entityType.FindPrimaryKey();

		var properties = entityType.GetProperties()
				.Select(p => new EfCorePropertyDescriptor
				{
					Name = p.Name,
					TypeName = ToTypeName(p.ClrType),
					IsNullable = p.IsNullable,
					IsPrimaryKey = primaryKey?.Properties.Contains(p) == true,
					IsForeignKey = p.GetContainingForeignKeys().Any(),
					MaxLength = p.GetMaxLength(),
					DefaultValue = p.GetDefaultValue()?.ToString(),
					IsReadOnly = false,
					IsComputed = false
				})
				.ToList();

		var relations = entityType.GetNavigations()
				.Select(n => new EfCoreRelationDescriptor
				{
					Name = n.Name,
					TargetTypeName = n.TargetEntityType.ShortName(),
					IsCollection = n.IsCollection,
					IsRequired = n.ForeignKey.IsRequired,
					IsInverse = n.ForeignKey.DeclaringEntityType != entityType,
					ForeignKeyName = n.ForeignKey.Properties.FirstOrDefault()?.Name
				})
				.ToList();

		var metadata = new Dictionary<string, object?>
		{
			["ef_table_name"] = entityType.GetTableName(),
			["ef_schema"] = entityType.GetSchema()
		};

		return new EfCoreModelDescriptor
		{
			Name = entityType.ShortName(),
			Namespace = ns,
			Properties = properties,
			Relations = relations,
			IsAbstract = clrType.IsAbstract,
			BaseTypeName = entityType.BaseType?.ShortName(),
			Metadata = metadata
		};
	}
}

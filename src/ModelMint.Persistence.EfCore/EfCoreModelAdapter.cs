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
	/// </summary>
	public static IModelDescriptor? Extract(IModel efModel, string entityTypeName, string rootNamespace)
	{
		var entityType = efModel.FindEntityType(entityTypeName);
		return entityType is null ? null : Extract(entityType, rootNamespace);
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
					TypeName = p.ClrType.Name,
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

using ModelMint.Core.Domains;
using ModelMint.Core.Types;

namespace ModelMint.Templates.Tests;

/// <summary>
/// The Sales domain of examples/sales.domain.yaml written in code. The templates are judged on a
/// domain a reader can recognise, so the names here are the names a user would declare.
/// </summary>
internal static class SampleSales
{
	public static Domain Domain() =>
			new()
			{
				Name = "Sales",
				Namespace = "Acme.Sales",
				Description = "Customers, the orders they place and the lines those orders are made of.",
				Classes = [AuditedEntity(), Customer(), Order(), OrderLine()],
				Types = TypeFactory.CreateDefault()
			};

	private static ClassDescription AuditedEntity() =>
			new()
			{
				Name = "AuditedEntity",
				Description = "Identity and audit stamps shared by every stored class.",
				IsAbstract = true,
				Properties =
				[
					Property("Id", "guid", key: true, description: "Identifier of the stored row."),
					Property("CreatedAt", "datetime", description: "Moment the row was created."),
					Property("UpdatedAt", "datetime", required: false, description: "Moment the row last changed.")
				]
			};

	private static ClassDescription Customer() =>
			new()
			{
				Name = "Customer",
				Description = "A customer the company invoices.",
				BaseClassName = "AuditedEntity",
				Properties =
				[
					Property("Email", "string", required: false, description: "Address the confirmations go to."),
					Property("FullName", "string256", description: "Name as the customer writes it."),
					Property("IsVip", "bool", description: "Whether the customer is treated as important."),
					Property("Tags", "string", collection: true, description: "Labels the sales team puts on the customer.")
				],
				Relations = [Relation("Orders", "Order", many: true, backref: "Customer")]
			};

	private static ClassDescription Order() =>
			new()
			{
				Name = "Order",
				Description = "An order as the customer placed it.",
				BaseClassName = "AuditedEntity",
				Properties =
				[
					Property("Number", "string32", description: "Number as it is printed on the invoice."),
					Property("Total", "money", description: "Sum of the lines before any discount."),
					Property("Discount", "money", required: false, description: "Amount taken off the order."),
					Property("PlacedAt", "datetime", description: "Moment the customer submitted the order."),
					Property("Note", "string", required: false, description: "Free text the customer added."),
					Property("CustomerId", "guid", description: "Customer the order belongs to.")
				],
				Relations =
				[
					Relation("Customer", "Customer", backref: "Orders"),
					Relation("Lines", "OrderLine", many: true, backref: "Order")
				]
			};

	private static ClassDescription OrderLine() =>
			new()
			{
				Name = "OrderLine",
				Description = "One position of an order.",
				Properties =
				[
					Property("Id", "guid", key: true, description: "Identifier of the line."),
					Property("Sku", "string32", description: "Catalogue number of the product."),
					Property("Quantity", "integer", defaultValue: "1", description: "How many pieces were ordered."),
					Property("UnitPrice", "money", description: "Price of one piece at the moment of the order."),
					Property("LineTotal", "money", computed: true, description: "Quantity times the unit price, as the store works it out."),
					Property("OrderId", "guid", description: "Order the line belongs to.")
				],
				Relations = [Relation("Order", "Order", backref: "Lines")]
			};

	private static PropertyDescription Property(
			string name,
			string type,
			bool collection = false,
			bool required = true,
			bool key = false,
			bool computed = false,
			string? defaultValue = null,
			string? description = null) =>
			new()
			{
				Name = name,
				Type = type,
				IsCollection = collection,
				IsRequired = required,
				IsKey = key,
				IsComputed = computed,
				DefaultValue = defaultValue,
				Description = description
			};

	private static RelationDescription Relation(
			string name,
			string target,
			bool many = false,
			string? backref = null) =>
			new()
			{
				Name = name,
				TargetClass = target,
				Cardinality = many ? RelationCardinality.Many : RelationCardinality.One,
				IsRequired = true,
				BackrefName = backref,
				Description = $"The {name} this class is seen through."
			};
}

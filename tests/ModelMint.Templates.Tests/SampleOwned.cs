using ModelMint.Core.Domains;
using ModelMint.Core.Types;

namespace ModelMint.Templates.Tests;

/// <summary>
/// A domain that holds its value shapes as owned types, as the "owned: true" marker declares them.
/// One class owns four owned types: an address with a point inside it, a collection the owner must
/// carry and a collection it may leave empty. The templates are judged on how the owner reaches
/// them and on the files the owned types ask for.
/// </summary>
internal static class SampleOwned
{
	public static Domain Domain() =>
			new()
			{
				Name = "Sales",
				Namespace = "Acme.Sales",
				Description = "An order that keeps its address and its documents inside itself.",
				Classes = [Order(), Address(), Invoice(), Label(), GeoPoint()],
				Types = TypeFactory.CreateDefault()
			};

	private static ClassDescription Order() =>
			new()
			{
				Name = "Order",
				Description = "An order as the customer placed it.",
				Properties =
				[
					new PropertyDescription
					{
						Name = "Id",
						Type = "guid",
						IsRequired = true,
						IsKey = true,
						Description = "Identifier of the order."
					},
					new PropertyDescription
					{
						Name = "Number",
						Type = "string32",
						IsRequired = true,
						Description = "Number as it is printed on the invoice."
					},
					new PropertyDescription
					{
						Name = "ShippingAddress",
						Type = "Address",
						IsRequired = true,
						IsJson = true,
						Description = "Where the goods go."
					},
					new PropertyDescription
					{
						Name = "BillingAddress",
						Type = "Address",
						IsRequired = false,
						Description = "Where the invoice goes, when it differs from the goods."
					},
					new PropertyDescription
					{
						Name = "Invoices",
						Type = "Invoice",
						IsRequired = true,
						IsCollection = true,
						IsJson = true,
						Description = "Documents the order has already produced."
					},
					new PropertyDescription
					{
						Name = "Labels",
						Type = "Label",
						IsRequired = false,
						IsCollection = true,
						IsJson = true,
						Description = "Marks a picker reads on the parcel."
					}
				]
			};

	private static ClassDescription Address() =>
			new()
			{
				Name = "Address",
				Description = "A place goods and invoices can go to.",
				IsOwned = true,
				Properties =
				[
					new PropertyDescription
					{
						Name = "Line1",
						Type = "string256",
						IsRequired = true,
						Description = "Street and house."
					},
					new PropertyDescription
					{
						Name = "City",
						Type = "string256",
						IsRequired = true,
						Description = "Town the place belongs to."
					},
					new PropertyDescription
					{
						Name = "Geo",
						Type = "GeoPoint",
						IsRequired = false,
						Description = "Where the place sits on a map, once it is known."
					}
				]
			};

	private static ClassDescription Invoice() =>
			new()
			{
				Name = "Invoice",
				Description = "A document the order produced.",
				IsOwned = true,
				Properties =
				[
					new PropertyDescription
					{
						Name = "DocumentNumber",
						Type = "string32",
						IsRequired = true,
						Description = "Number printed on the document."
					}
				]
			};

	private static ClassDescription Label() =>
			new()
			{
				Name = "Label",
				Description = "A mark a picker reads.",
				IsOwned = true,
				Properties =
				[
					new PropertyDescription
					{
						Name = "Text",
						Type = "string256",
						IsRequired = true,
						Description = "Words printed on the label."
					}
				]
			};

	private static ClassDescription GeoPoint() =>
			new()
			{
				Name = "GeoPoint",
				Description = "A place on a map.",
				IsOwned = true,
				Properties =
				[
					new PropertyDescription
					{
						Name = "Latitude",
						Type = "number",
						IsRequired = true,
						Description = "Degrees north or south."
					},
					new PropertyDescription
					{
						Name = "Longitude",
						Type = "number",
						IsRequired = true,
						Description = "Degrees east or west."
					}
				]
			};
}

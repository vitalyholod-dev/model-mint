using ModelMint.Core.Domains;
using ModelMint.Core.Types;

namespace ModelMint.Templates.Tests;

/// <summary>
/// A domain that declares a state and a plain enum, as examples/sales.domain.yaml does. The enums
/// are the point of the fixture: the templates are judged on what they add around them.
/// </summary>
internal static class SampleWithStates
{
	public static Domain Domain() =>
			new()
			{
				Name = "Sales",
				Namespace = "Acme.Sales",
				Description = "An order that moves through a sales process.",
				Enums = [OrderStatus(), PaymentMethod()],
				Classes = [Order()],
				Types = TypeFactory.CreateDefault()
			};

	private static EnumDescription OrderStatus() =>
			new()
			{
				Name = "OrderStatus",
				Kind = EnumKind.State,
				Description = "How an order moves through the sales process.",
				InitialState = "Draft",
				Members =
				[
					new EnumMemberDescription("Draft", 0, "Order being edited; the warehouse does not see it yet."),
					new EnumMemberDescription("Placed", null, "Order accepted and waiting for payment."),
					new EnumMemberDescription("Paid", null, "Payment received."),
					new EnumMemberDescription("Shipped", null, "Goods handed to the carrier."),
					new EnumMemberDescription("Cancelled", null, "Order withdrawn before shipping.")
				],
				Transitions =
				[
					new StateTransition("Draft", ["Placed", "Cancelled"], "A draft is either accepted or withdrawn."),
					new StateTransition("Placed", ["Paid", "Cancelled"]),
					new StateTransition("Paid", ["Shipped"]),
					new StateTransition("Cancelled", [])
				]
			};

	private static EnumDescription PaymentMethod() =>
			new()
			{
				Name = "PaymentMethod",
				Kind = EnumKind.Enum,
				Description = "How the customer pays for the order.",
				Members =
				[
					new EnumMemberDescription("Card", null, "Payment by card at the moment of the order."),
					new EnumMemberDescription("Invoice", 10, "Payment by invoice after the order.")
				]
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
						Name = "Status",
						Type = "OrderStatus",
						IsRequired = true,
						IsState = true,
						Description = "Where the order stands in the sales process."
					},
					new PropertyDescription
					{
						Name = "Payment",
						Type = "PaymentMethod",
						IsRequired = false,
						Description = "How the customer pays, once the store knows."
					}
				]
			};
}

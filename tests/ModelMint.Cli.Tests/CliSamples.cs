namespace ModelMint.Cli.Tests;

/// <summary>Domain files the command line tests write to disk.</summary>
internal static class CliSamples
{
	/// <summary>A small domain that breaks no rule: two classes, one relation, one declared type.</summary>
	public const string Sales = """
		name: Sales
		namespace: Acme.Sales
		description: Orders that carry product lines.

		types:
		  - name: sku
		    kind: string
		    max_length: 32
		    description: Product stock keeping unit.

		classes:
		  - name: Order
		    description: One order placed by a customer.
		    properties:
		      - name: Id
		        type: id
		        key: true
		        required: true
		        description: Identifier of the order.

		      - name: Number
		        type: string32
		        required: true
		        description: Human readable order number.

		      - name: Total
		        type: money
		        required: true
		        description: Sum of all lines of the order.

		    relations:
		      - name: Lines
		        target: OrderLine
		        cardinality: many
		        description: Product lines the order carries.

		  - name: OrderLine
		    description: One product of an order.
		    properties:
		      - name: Id
		        type: id
		        key: true
		        required: true
		        description: Identifier of the line.

		      - name: Sku
		        type: sku
		        required: true
		        description: Product the line carries.

		      - name: LineTotal
		        type: money
		        computed: true
		        description: Quantity times the unit price; the store computes it.

		    relations:
		      - name: Order
		        target: Order
		        required: true
		        backref: Lines
		        description: Order this line belongs to.
		""";

	/// <summary>The same two classes, with a state enum and a plain enum added to the domain.</summary>
	public const string SalesWithStates = """
		name: Sales
		namespace: Acme.Sales
		description: Orders that carry product lines and move through a state.

		types:
		  - name: sku
		    kind: string
		    max_length: 32
		    description: Product stock keeping unit.

		enums:
		  - name: OrderStatus
		    kind: state
		    description: How an order moves through the sales process.
		    initial: Draft
		    members:
		      - name: Draft
		        description: Order being edited.
		      - name: Placed
		        description: Order accepted and waiting for payment.
		      - name: Paid
		        description: Payment received.
		      - name: Cancelled
		        description: Order withdrawn before it was paid.
		    transitions:
		      - from: Draft
		        to: [Placed, Cancelled]
		        description: A draft is either accepted or withdrawn.
		      - from: Placed
		        to: [Paid, Cancelled]
		        description: An accepted order is paid or withdrawn.
		      - from: Cancelled
		        description: Nothing follows a withdrawn order.

		  - name: PaymentMethod
		    description: How the customer pays.
		    members:
		      - name: Card
		        description: Payment by card.
		      - name: Invoice
		        description: Payment by invoice.

		classes:
		  - name: Order
		    description: One order placed by a customer.
		    properties:
		      - name: Id
		        type: id
		        key: true
		        required: true
		        description: Identifier of the order.

		      - name: Status
		        type: OrderStatus
		        state: true
		        required: true
		        description: Where the order stands.

		      - name: Payment
		        type: PaymentMethod
		        required: false
		        description: How the customer pays, once the store knows.

		      - name: Total
		        type: money
		        required: true
		        description: Sum of all lines of the order.

		    relations:
		      - name: Lines
		        target: OrderLine
		        cardinality: many
		        description: Product lines the order carries.

		  - name: OrderLine
		    description: One product of an order.
		    properties:
		      - name: Id
		        type: id
		        key: true
		        required: true
		        description: Identifier of the line.

		      - name: Sku
		        type: sku
		        required: true
		        description: Product the line carries.

		      - name: LineTotal
		        type: money
		        computed: true
		        description: Quantity times the unit price; the store computes it.

		    relations:
		      - name: Order
		        target: Order
		        required: true
		        backref: Lines
		        description: Order this line belongs to.
		""";

	/// <summary>Two classes that spell the same property name with two different types.</summary>
	public const string ConflictingCount = """
		name: Inventory
		namespace: Acme.Inventory
		description: Stock of a warehouse.

		classes:
		  - name: Item
		    description: A product the warehouse can hold.
		    properties:
		      - name: Id
		        type: id
		        key: true
		        required: true
		        description: Identifier of the item.

		      - name: Count
		        type: integer
		        required: true
		        description: Pieces on the shelf.

		  - name: Movement
		    description: A move of pieces in or out of the warehouse.
		    properties:
		      - name: Id
		        type: id
		        key: true
		        required: true
		        description: Identifier of the movement.

		      - name: Count
		        type: money
		        required: true
		        description: Pieces moved.
		""";
}

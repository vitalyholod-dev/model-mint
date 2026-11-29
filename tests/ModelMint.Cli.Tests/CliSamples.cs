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

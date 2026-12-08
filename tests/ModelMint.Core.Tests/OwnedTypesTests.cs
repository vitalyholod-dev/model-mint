using ModelMint.Core.Domains;
using ModelMint.Core.Loading;
using ModelMint.Core.Rules;
using ModelMint.Core.Types;
using Xunit;

namespace ModelMint.Core.Tests;

/// <summary>
/// Owned types are classes that exist only inside the class that owns them: they are held by a
/// property instead of by a relation, they have no key of their own, and their owner may keep the
/// whole value in one JSON column.
/// </summary>
public class OwnedTypesTests
{
	private const string WithOwned = """
			name: Sales
			namespace: Acme.Sales
			description: Orders and the values they hold.
			classes:
			  - name: Order
			    description: A booked order.
			    properties:
			      - { name: Id, type: guid, key: true, description: Identifier of the order. }
			      - { name: ShippingAddress, type: Address, required: true, json: true, description: Where the order ships to. }
			      - { name: Invoices, type: Invoice, collection: true, json: true, description: Invoices the order produced. }
			  - name: Address
			    owned: true
			    description: A postal address an order ships to.
			    properties:
			      - { name: Line1, type: string256, required: true, description: First line of the address. }
			      - { name: City, type: string256, required: true, description: City of the address. }
			  - name: Invoice
			    owned: true
			    description: An invoice an order produced.
			    properties:
			      - { name: Number, type: string256, required: true, description: Number of the invoice. }
			""";

	[Fact]
	public void AnOwnedClassIsAPropertyTypeItsOwnerCanName()
	{
		var domain = Load(WithOwned);

		Assert.NotNull(domain.FindOwnedClass("Address"));
		Assert.Equal("Address, Invoice", string.Join(", ", domain.OwnedClasses.Select(cls => cls.Name)));

		Assert.True(domain.TryResolveType("Address", out var type));
		Assert.Equal(TypeKind.Owned, type!.Kind);
		Assert.True(type.IsOwned);
		Assert.Equal("Address", type.CSharpName);
		Assert.Equal("Address", type.TypeScriptName);
	}

	[Fact]
	public void OwnedTypesAndJsonComeFromTheFile()
	{
		var domain = Load(WithOwned);

		Assert.True(domain.FindClass("Address")!.IsOwned);
		Assert.False(domain.FindClass("Order")!.IsOwned);

		var shipping = domain.FindClass("Order")!.Properties.Single(prop => prop.Name == "ShippingAddress");
		Assert.True(shipping.IsJson);
		Assert.False(shipping.IsCollection);

		var invoices = domain.FindClass("Order")!.Properties.Single(prop => prop.Name == "Invoices");
		Assert.True(invoices.IsJson);
		Assert.True(invoices.IsCollection);

		Assert.Empty(Validate(domain));
	}

	[Fact]
	public void AnOwnedTypeNobodyHoldsIsAnError()
	{
		var domain = ADomain(
				AClass("Order", properties: [Property("Id", "guid", key: true)]),
				AClass("Address", isOwned: true, properties: [Property("City", "string256")]));

		var violation = Assert.Single(Validate(domain), candidate => candidate.RuleName == "owned_types_have_owners");

		Assert.Equal(RuleSeverity.Error, violation.Severity);
		Assert.Equal("Sales.Address", violation.Path);
		Assert.Contains("no owner", violation.Message);
	}

	[Fact]
	public void AnOwnedTypeCannotDeclareAKey()
	{
		var domain = ADomain(
				AClass("Order", properties: [Property("Id", "guid", key: true), Property("Shipping", "Address")]),
				AClass("Address", isOwned: true, properties: [Property("Id", "guid", key: true)]));

		var violation = Assert.Single(Validate(domain), candidate => candidate.RuleName == "owned_types_have_no_key");

		Assert.Equal("Sales.Address", violation.Path);
		Assert.Contains("identified by the class that owns it", violation.Message);
	}

	[Fact]
	public void AnOwnedTypeIsNotAskedForAPrimaryKey()
	{
		var domain = ADomain(
				AClass("Order", properties: [Property("Id", "guid", key: true), Property("Shipping", "Address")]),
				AClass("Address", isOwned: true, properties: [Property("City", "string256")]));

		Assert.DoesNotContain(Validate(domain), violation => violation.RuleName == "primary_key_per_class");
	}

	[Fact]
	public void ARelationCannotPointToAnOwnedType()
	{
		var domain = ADomain(
				AClass("Order", properties: [Property("Id", "guid", key: true)], relations: [ARelation("Shipping", "Address")]),
				AClass("Address", isOwned: true, properties: [Property("City", "string256")]));

		var violations = Validate(domain).Where(violation => violation.RuleName == "owned_types_are_not_relations").ToList();

		Assert.Contains(violations, violation => violation.Path == "Sales.Order.Shipping"
				&& violation.Message.Contains("hold an owned type in a property"));
	}

	[Fact]
	public void AnOwnedTypeCannotDeclareARelation()
	{
		var domain = ADomain(
				AClass("Order", properties: [Property("Id", "guid", key: true), Property("Shipping", "Address")]),
				AClass("Address", isOwned: true, properties: [Property("City", "string256")]),
				AClass("Customer", properties: [Property("Id", "guid", key: true)]),
				AClass("Stamp", isOwned: true, relations: [ARelation("Customer", "Customer")]));

		var violation = Assert.Single(Validate(domain), candidate =>
				candidate.RuleName == "owned_types_are_not_relations" && candidate.Path == "Sales.Stamp.Customer");

		Assert.Contains("holds properties only", violation.Message);
	}

	[Fact]
	public void AClassCannotExtendAnOwnedType()
	{
		var domain = ADomain(
				AClass("Order", baseClass: "Address", properties: [Property("Id", "guid", key: true)]),
				AClass("Address", isOwned: true, isAbstract: true, properties: [Property("City", "string256")]));

		var violation = Assert.Single(Validate(domain), candidate => candidate.RuleName == "owned_types_are_not_relations");

		Assert.Equal("Sales.Order", violation.Path);
		Assert.Contains("not a base class", violation.Message);
	}

	[Fact]
	public void APropertyThatNamesANotOwnedClassSaysWhatToChange()
	{
		var domain = ADomain(
				AClass("Order", properties: [Property("Id", "guid", key: true), Property("Shipping", "Address")]),
				AClass("Address", properties: [Property("City", "string256")]));

		var violation = Assert.Single(Validate(domain), candidate => candidate.RuleName == "known_property_types");

		Assert.Equal("Sales.Order.Shipping", violation.Path);
		Assert.Contains("is not an owned type", violation.Message);
		Assert.Contains("owned: true", violation.Message);
	}

	[Fact]
	public void JsonOnAPropertyThatIsNoOwnedTypeIsAnError()
	{
		var domain = ADomain(
				AClass("Order", properties:
				[
					Property("Id", "guid", key: true),
					Property("Tags", "string256", collection: true, json: true)
				]));

		var violation = Assert.Single(Validate(domain), candidate => candidate.RuleName == "json_needs_owned_type");

		Assert.Equal(RuleSeverity.Error, violation.Severity);
		Assert.Equal("Sales.Order.Tags", violation.Path);
		Assert.Contains("only an owned type is stored as one JSON value", violation.Message);
	}

	[Fact]
	public void JsonBelongsToTheOwnedTypeTheOwnerReachesDirectly()
	{
		var domain = ADomain(
				AClass("Order", properties: [Property("Id", "guid", key: true), Property("Shipping", "Address")]),
				AClass("Address", isOwned: true, properties:
				[
					Property("City", "string256"),
					Property("Geo", "Geo", json: true)
				]),
				AClass("Geo", isOwned: true, properties: [Property("Latitude", "number"), Property("Longitude", "number")]));

		var violation = Assert.Single(Validate(domain), candidate => candidate.RuleName == "json_needs_owned_type");

		Assert.Equal("Sales.Address.Geo", violation.Path);
		Assert.Contains("already lives in the JSON of its owner", violation.Message);

		Assert.DoesNotContain(Validate(domain), candidate => candidate.RuleName == "owned_types_have_owners");
	}

	[Fact]
	public void AnOwnedTypeNestedInAnOwnedTypeIsAllowedWithoutJson()
	{
		var domain = ADomain(
				AClass("Order", properties:
				[
					Property("Id", "guid", key: true),
					Property("Shipping", "Address", json: true)
				]),
				AClass("Address", isOwned: true, properties: [Property("Geo", "Geo")]),
				AClass("Geo", isOwned: true, properties: [Property("Latitude", "number"), Property("Longitude", "number")]));

		Assert.Empty(Validate(domain));
	}

	[Fact]
	public void AnOwnedTypeCannotHoldItselfDirectlyOrThroughAnotherOwnedType()
	{
		var heldByItself = ADomain(
				AClass("Order", properties: [Property("Id", "guid", key: true), Property("Shipping", "Address")]),
				AClass("Address", isOwned: true, properties:
				[
					Property("City", "string256"),
					Property("SameAddress", "Address")
				]));

		var direct = Assert.Single(Validate(heldByItself), candidate => candidate.RuleName == "owned_types_have_no_cycle");

		Assert.Equal(RuleSeverity.Error, direct.Severity);
		Assert.Equal("Sales.Address.SameAddress", direct.Path);
		Assert.Contains("leads back to itself", direct.Message);

		var domain = ADomain(
				AClass("Order", properties: [Property("Id", "guid", key: true), Property("Shipping", "Address")]),
				AClass("Address", isOwned: true, properties: [Property("Geo", "Geo")]),
				AClass("Geo", isOwned: true, properties: [Property("Where", "Address")]));

		var violations = Validate(domain).Where(candidate => candidate.RuleName == "owned_types_have_no_cycle").ToList();

		Assert.Equal(2, violations.Count);
		Assert.Contains(violations, candidate => candidate.Path == "Sales.Geo.Where");
		Assert.Contains(violations, candidate => candidate.Path == "Sales.Address.Geo");
	}

	private static Domain Load(string yaml) => new DomainLoader().LoadFromText(yaml);

	private static IReadOnlyList<DomainViolation> Validate(Domain domain) => new DomainValidator().Validate(domain);

	private static Domain ADomain(params ClassDescription[] classes) =>
			new()
			{
				Name = "Sales",
				Namespace = "Acme.Sales",
				Description = "Everything an order needs.",
				Classes = classes,
				Types = TypeFactory.CreateDefault()
			};

	private static ClassDescription AClass(
			string name,
			bool isOwned = false,
			bool isAbstract = false,
			string? baseClass = null,
			PropertyDescription[]? properties = null,
			RelationDescription[]? relations = null) =>
			new()
			{
				Name = name,
				Description = "Documented on purpose.",
				IsAbstract = isAbstract,
				IsOwned = isOwned,
				BaseClassName = baseClass,
				Properties = properties ?? [],
				Relations = relations ?? []
			};

	private static PropertyDescription Property(
			string name,
			string type,
			bool collection = false,
			bool required = true,
			bool key = false,
			bool json = false,
			string? description = "Documented on purpose.") =>
			new()
			{
				Name = name,
				Type = type,
				IsCollection = collection,
				IsRequired = required,
				IsKey = key,
				IsJson = json,
				Description = description
			};

	private static RelationDescription ARelation(string name, string target) =>
			new()
			{
				Name = name,
				TargetClass = target,
				Cardinality = RelationCardinality.One,
				IsRequired = true,
				Description = "Documented on purpose."
			};
}

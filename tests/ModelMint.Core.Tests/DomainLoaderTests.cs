using ModelMint.Core.Domains;
using ModelMint.Core.Loading;
using ModelMint.Core.Rules;
using Xunit;

namespace ModelMint.Core.Tests;

/// <summary>
/// A domain description file is YAML: the domain owns its namespace, its own data types and the
/// severity of every rule, and the classes under it name properties by semantic type.
/// </summary>
public class DomainLoaderTests
{
	// Inside the raw string the YAML indentation is spaces, so the file reads like any other YAML.
	private const string Sales = """
			name: Sales
			namespace: Acme.Sales
			description: Everything an order needs.

			types:
			  - name: sku
			    kind: string
			    max_length: 32
			    description: Product code as written on the label.
			  - name: quantity
			    kind: integer

			rules:
			  all_members_documented: warning
			  primary_key_per_class: error
			  unique_class_names: off

			classes:
			  - name: AuditedEntity
			    abstract: true
			    description: Identifiers and audit stamps shared by every entity.
			    properties:
			      - name: Id
			        type: guid
			        key: true
			        description: Identifier of the entity.
			      - name: CreatedAt
			        type: datetime
			        required: true
			        description: Moment the row was created.

			  - name: Order
			    base: AuditedEntity
			    description: An order a customer placed.
			    properties:
			      - name: Number
			        type: sku
			        required: true
			        description: Human-readable order number.
			      - name: Total
			        type: money
			        required: true
			        description: Sum of the lines.
			      - name: Comment
			        type: string
			        required: false
			        description: Optional note.
			      - name: Lines
			        type: integer
			        collection: true
			        default: 0
			        description: Number of lines the store keeps.
			      - name: Confirmation
			        type: string
			        computed: true
			        description: Stamp the store prints when the order is confirmed.
			    relations:
			      - name: Customer
			        target: Customer
			        cardinality: one
			        required: true
			        backref: Orders
			        description: Customer the order belongs to.

			  - name: Customer
			    description: A person who places orders.
			    properties:
			      - name: Id
			        type: guid
			        key: true
			        description: Identifier of the customer.
			    relations:
			      - name: Orders
			        target: Order
			        cardinality: many
			        backref: Customer
			        description: Orders this customer placed.
			""";

	[Fact]
	public void TheFileDescribesTheDomainAndItsClasses()
	{
		var domain = new DomainLoader().LoadFromText(Sales, "sales.domain.yaml");

		Assert.Equal("Sales", domain.Name);
		Assert.Equal("Acme.Sales", domain.Namespace);
		Assert.Equal("Everything an order needs.", domain.Description);
		Assert.Equal(3, domain.Classes.Count);

		var order = domain.FindClass("Order")!;
		Assert.Equal("AuditedEntity", order.BaseClassName);
		Assert.Equal(5, order.Properties.Count);
		Assert.Single(order.Properties, property => property.IsComputed);
	}

	[Fact]
	public void ClassAndMemberFlagsComeFromTheFile()
	{
		var domain = new DomainLoader().LoadFromText(Sales);

		var audited = domain.FindClass("AuditedEntity")!;
		Assert.True(audited.IsAbstract);
		Assert.True(audited.Properties.Single(property => property.Name == "Id").IsKey);

		var order = domain.FindClass("Order")!;
		Assert.True(order.Properties.Single(property => property.Name == "Lines").IsCollection);
		Assert.Equal("0", order.Properties.Single(property => property.Name == "Lines").DefaultValue);
		Assert.True(order.Properties.Single(property => property.Name == "Confirmation").IsComputed);
		Assert.False(order.Properties.Single(property => property.Name == "Comment").IsRequired);
	}

	[Fact]
	public void ATypeDeclaredInTheFileIsRegisteredInItsDomain()
	{
		var domain = new DomainLoader().LoadFromText(Sales);

		var sku = domain.Types.Resolve("sku");

		Assert.Equal("string", sku.CSharpName);
		Assert.Equal("nvarchar(32)", sku.SqlName);
		Assert.Equal(32, sku.MaxLength);
		Assert.Equal("Product code as written on the label.", sku.Description);

		// A kind without an explicit spelling still gets one in every language.
		var quantity = domain.Types.Resolve("quantity");
		Assert.Equal("int", quantity.CSharpName);
		Assert.Equal("number", quantity.TypeScriptName);
		Assert.Equal("int", quantity.SqlName);

		Assert.Contains("sku", domain.Types.KnownTypes);
		Assert.Contains("money", domain.Types.KnownTypes);
	}

	[Fact]
	public void ARuleSeverityCanBeSetPerDomain()
	{
		var domain = new DomainLoader().LoadFromText(Sales);

		Assert.Equal(RuleSeverity.Error, RuleOf(domain, "primary_key_per_class").Severity);
		Assert.Equal(RuleSeverity.Warning, RuleOf(domain, "all_members_documented").Severity);
		Assert.Contains("unique_class_names", domain.DisabledRules);
		Assert.DoesNotContain("unique_class_names", new DomainValidator().EffectiveRules(domain).Select(rule => rule.Name));
	}

	[Fact]
	public void TheRulesAFileDeclaresAreTheRulesThatRun()
	{
		var domain = new DomainLoader().LoadFromText(Sales);

		// Order inherits its key from AuditedEntity and Customer declares one: nothing to report.
		Assert.Empty(new DomainValidator().Validate(domain));
	}

	[Fact]
	public void RelationsCarryCardinalityAndTheNameTheyAreSeenFromTheOtherSide()
	{
		var domain = new DomainLoader().LoadFromText(Sales);

		var toCustomer = domain.FindClass("Order")!.Relations.Single();
		Assert.Equal("Customer", toCustomer.Name);
		Assert.Equal(RelationCardinality.One, toCustomer.Cardinality);
		Assert.False(toCustomer.IsCollection);
		Assert.True(toCustomer.IsRequired);
		Assert.Equal("Orders", toCustomer.BackrefName);

		var toOrders = domain.FindClass("Customer")!.Relations.Single();
		Assert.Equal(RelationCardinality.Many, toOrders.Cardinality);
		Assert.True(toOrders.IsCollection);
		Assert.Equal("Customer", toOrders.BackrefName);
	}

	[Fact]
	public void AFileOnDiskLoadsLikeItsText()
	{
		var path = Path.Combine(Path.GetTempPath(), $"model-mint-{Guid.NewGuid():N}.yaml");
		File.WriteAllText(path, Sales);

		try
		{
			var fromDisk = new DomainLoader().LoadFromFile(path);
			var fromText = new DomainLoader().LoadFromText(Sales, path);

			Assert.Equal(fromText.Classes.Count, fromDisk.Classes.Count);
			Assert.Equal(fromText.Namespace, fromDisk.Namespace);
			Assert.Equal(fromText.Types.KnownTypes, fromDisk.Types.KnownTypes);
		}
		finally
		{
			File.Delete(path);
		}
	}

	[Theory]
	[InlineData("", "empty")]
	[InlineData("namespace: Acme.Sales\n", "missing name")]
	[InlineData("name: Sales\n", "missing namespace")]
	[InlineData("name: Sales\nnamespace: Acme.Sales\n", "no classes")]
	[InlineData("name: Sales\nnamespace: Acme\nclasses:\n  - description: a class without a name\n", "class name")]
	[InlineData("name: Sales\nnamespace: Acme\nclasses:\n  - name: Order\n    properties:\n      - name: Total\n", "type of property")]
	[InlineData("name: Sales\nnamespace: Acme\nclasses:\n  - name: Order\n    relations:\n      - name: Customer\n        target: Customer\n        cardinality: several\n", "cardinality")]
	[InlineData("name: Sales\nnamespace: Acme\nrules:\n  money_must_be_money: on\nclasses:\n  - name: Order\n    properties:\n      - name: Total\n        type: decimal\n", "Unknown rule")]
	[InlineData("name: Sales\nnamespace: Acme\nrules:\n  known_property_types: sometimes\nclasses:\n  - name: Order\n    properties:\n      - name: Total\n        type: decimal\n", "expects on, off")]
	[InlineData("name: Sales\nnamespace: Acme\ntypes:\n  - name: geo\n    kind: geography\nclasses:\n  - name: Order\n    properties:\n      - name: Total\n        type: decimal\n", "expected one of")]
	[InlineData("name: Sales\nnamespace: Acme\ntypes:\n  - name: sku\n    kind: string\n    max_length: 0\nclasses:\n  - name: Order\n    properties:\n      - name: Total\n        type: decimal\n", "greater than zero")]
	[InlineData("name: Sales\nnamespace: Acme\n\tclasses: []\n", "not valid")]
	public void AFileThatDoesNotDescribeADomainSaysWhatIsWrong(string yaml, string expectedInMessage)
	{
		var exception = Assert.Throws<DomainLoadException>(() => new DomainLoader().LoadFromText(yaml, "sales.domain.yaml"));

		Assert.Contains(expectedInMessage, exception.Message);
		Assert.Equal("sales.domain.yaml", exception.SourceFile);
	}

	[Fact]
	public void AMissingFileIsReportedWithItsPath()
	{
		var path = Path.Combine(Path.GetTempPath(), $"model-mint-missing-{Guid.NewGuid():N}.yaml");

		var exception = Assert.Throws<DomainLoadException>(() => new DomainLoader().LoadFromFile(path));

		Assert.Contains(path, exception.Message);
		Assert.Equal(path, exception.SourceFile);
	}

	[Fact]
	public void AnEmptyPathIsRejectedBeforeAnyFileIsTouched()
	{
		Assert.Throws<ArgumentException>(() => new DomainLoader().LoadFromFile(" "));
	}

	private static IDomainRule RuleOf(Domain domain, string name) =>
			Assert.Single(domain.Rules, rule => rule.Name == name);
}

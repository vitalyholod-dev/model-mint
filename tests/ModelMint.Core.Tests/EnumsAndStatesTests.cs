using ModelMint.Core.Domains;
using ModelMint.Core.Loading;
using ModelMint.Core.Rules;
using ModelMint.Core.Types;
using Xunit;

namespace ModelMint.Core.Tests;

/// <summary>
/// An enum belongs to the domain, not to a class, and a state is an enum that also says where it
/// starts and which moves it allows. A property names a state exactly the way it names "money".
/// </summary>
public class EnumsAndStatesTests
{
	// Inside the raw string the YAML indentation is spaces, so the file reads like any other YAML.
	private const string WithStates = """
			name: Sales
			namespace: Acme.Sales
			description: Everything an order needs.

			enums:
			  - name: OrderStatus
			    kind: state
			    description: How an order moves through the sales process.
			    initial: Draft
			    members:
			      - name: Draft
			        value: 0
			        description: Order still being edited.
			      - name: Placed
			        description: Order accepted and waiting for payment.
			      - name: Paid
			        description: Money received.
			      - name: Shipped
			        description: Goods left the warehouse.
			      - name: Cancelled
			        description: Order dropped before it was shipped.
			    transitions:
			      - from: Draft
			        to: [Placed, Cancelled]
			        description: A draft is either accepted or dropped.
			      - from: Placed
			        to: [Paid, Cancelled]
			        description: An accepted order is paid or dropped.
			      - from: Paid
			        to: Shipped
			        description: A paid order ships.
			      - from: Cancelled
			        description: Nothing follows a cancelled order.

			  - name: PaymentMethod
			    description: How the customer pays.
			    members:
			      - name: Card
			        description: Card payment.
			      - name: Invoice
			        description: Payment by invoice.

			classes:
			  - name: Order
			    description: An order a customer placed.
			    properties:
			      - name: Id
			        type: guid
			        key: true
			        description: Identifier of the order.
			      - name: Status
			        type: OrderStatus
			        state: true
			        required: true
			        description: Where the order stands.
			      - name: Payment
			        type: PaymentMethod
			        description: How the customer pays.
			""";

	[Fact]
	public void TheEnumsSectionLoadsPlainEnumsAndStates()
	{
		var domain = new DomainLoader().LoadFromText(WithStates);

		Assert.Equal(2, domain.Enums.Count);
		var status = Assert.Single(domain.States);
		var payment = domain.FindEnum("PaymentMethod");

		Assert.Equal("OrderStatus", status.Name);
		Assert.True(status.IsState);
		Assert.False(payment!.IsState);
		Assert.Equal("Draft", status.InitialState);

		// Both spellings of a move are read into the same list; a move without targets ends the state.
		Assert.Equal(4, status.Transitions.Count);
		Assert.Equal(["Placed", "Cancelled"], status.Transitions[0].To);
		Assert.Equal(["Shipped"], status.Transitions[2].To);
		Assert.Empty(status.Transitions[3].To);

		Assert.Equal(["Placed", "Cancelled"], status.AllowedFrom("Draft"));
		Assert.Empty(status.AllowedFrom("Shipped"));
	}

	[Fact]
	public void AMemberValueIsWrittenOrTakenFromItsPosition()
	{
		var status = new DomainLoader().LoadFromText(WithStates).FindEnum("OrderStatus")!;

		Assert.Equal(0, status.FindMember("Draft")!.Value);
		Assert.Null(status.FindMember("Paid")!.Value);

		// Generation writes the value of every member, explicit or positional, in both languages.
		Assert.Equal(0, status.ValueAt(0));
		Assert.Equal(2, status.ValueAt(2));
		Assert.Equal("Shipped", status.Members[3].Name);
	}

	[Fact]
	public void AStateIsAPropertyTypeLikeAnyNamedType()
	{
		var domain = new DomainLoader().LoadFromText(WithStates);

		var status = domain.ResolveType("OrderStatus");

		Assert.True(status.IsEnum);
		Assert.Equal(TypeKind.Enum, status.Kind);
		Assert.Equal("OrderStatus", status.CSharpName);
		Assert.Equal("OrderStatus", status.TypeScriptName);
		Assert.Equal("int", status.SqlName);
		Assert.True(domain.TryResolveType("PaymentMethod", out _));

		Assert.True(domain.FindClass("Order")!.Properties.Single(prop => prop.Name == "Status").IsState);
		Assert.False(domain.FindClass("Order")!.Properties.Single(prop => prop.Name == "Payment").IsState);
	}

	[Fact]
	public void AFileThatDescribesAnEnumBadlySaysWhatIsWrong()
	{
		const string classes = "classes:\n  - name: Order\n    properties:\n      - name: Id\n        type: guid\n        key: true\n";
		var cases = new (string Enums, string Expected)[]
		{
			("enums:\n  - name: Status\n    members:\n      - name: Draft\n    transitions:\n      - from: Draft\n        to: Placed\n",
					"kind: state"),
			("enums:\n  - name: Status\n    initial: Draft\n    members:\n      - name: Draft\n",
					"kind: state"),
			("enums:\n  - name: Status\n    members: []\n", "declares no members"),
			("enums:\n  - name: Status\n    kind: status\n    members:\n      - name: Draft\n", "expected 'enum' or 'state'"),
			("enums:\n  - name: Status\n    kind: state\n    members:\n      - name: Draft\n    transitions:\n      - from: Draft\n        to: [{name: Paid}]\n",
					"a mapping, which is not a state name"),
			("enums:\n  - name: Status\n    kind: state\n    members:\n      - name: Draft\n    transitions:\n      - from: Draft\n        to: [[Paid]]\n",
					"a list, which is not a state name"),
			("enums:\n  - name: Status\n    kind: state\n    members:\n      - name: Draft\n    transitions:\n      - to: Draft\n",
					"start of a transition"),
			("types:\n  - name: status\n    kind: enum\n", "declared in the 'enums' section")
		};

		foreach (var (enums, expected) in cases)
		{
			var yaml = $"name: Sales\nnamespace: Acme\n{enums}{classes}";
			var exception = Assert.Throws<DomainLoadException>(() => new DomainLoader().LoadFromText(yaml, "sales.domain.yaml"));

			Assert.Contains(expected, exception.Message);
			Assert.Equal("sales.domain.yaml", exception.SourceFile);
		}
	}

	[Fact]
	public void AMoveToAStateThatIsNotAMemberIsAnError()
	{
		var domain = ADomain([AState("OrderStatus", ["Draft", "Placed"], moves: [AMove("Draft", "Archived")])]);

		var violation = Assert.Single(Validate(domain), candidate => candidate.RuleName == "state_transitions_are_known");

		Assert.Equal(RuleSeverity.Error, violation.Severity);
		Assert.Equal("Sales.OrderStatus.Draft", violation.Path);
		Assert.Contains("'Archived'", violation.Message);
	}

	[Fact]
	public void AMoveFromAStateThatIsNotAMemberIsAnError()
	{
		var domain = ADomain([AState("OrderStatus", ["Draft"], moves: [AMove("Archived", "Draft")])]);

		var violation = Assert.Single(Validate(domain), candidate => candidate.RuleName == "state_transitions_are_known");

		Assert.Contains("from 'Archived'", violation.Message);
	}

	[Fact]
	public void AStateNeedsAnInitialMember()
	{
		var domain = ADomain([AState("OrderStatus", ["Draft", "Placed"], initial: null, moves: [AMove("Draft", "Placed")])]);

		var violation = Assert.Single(Validate(domain), candidate => candidate.RuleName == "state_initial_declared");

		Assert.Equal("Sales.OrderStatus", violation.Path);
		Assert.Contains("initial:", violation.Message);
	}

	[Fact]
	public void AStateCannotStartInAMemberItDoesNotDeclare()
	{
		var domain = ADomain([AState("OrderStatus", ["Draft", "Placed"], initial: "Archived")]);

		var violation = Assert.Single(Validate(domain), candidate => candidate.RuleName == "state_initial_declared");

		Assert.Equal("Sales.OrderStatus.Archived", violation.Path);
		Assert.Contains("starts in 'Archived'", violation.Message);
	}

	[Fact]
	public void AStateThatNoDeclaredMoveReachesIsAWarning()
	{
		var domain = ADomain([
				AState(
						"OrderStatus",
						["Draft", "Placed", "Archived"],
						moves: [AMove("Draft", "Placed")])]);

		var violation = Assert.Single(Validate(domain), candidate => candidate.RuleName == "states_are_reachable");

		Assert.Equal(RuleSeverity.Warning, violation.Severity);
		Assert.Contains("Archived", violation.Message);
		Assert.Contains("from 'Draft'", violation.Message);
	}

	[Fact]
	public void AStateThatIsReachableThroughAnotherStateIsNotReported()
	{
		var domain = ADomain([
				AState(
						"OrderStatus",
						["Draft", "Placed", "Paid"],
						moves: [AMove("Draft", "Placed"), AMove("Placed", "Paid")])]);

		Assert.DoesNotContain(Validate(domain), violation => violation.RuleName == "states_are_reachable");
	}

	[Fact]
	public void AnEnumCannotDeclareAMemberTwice()
	{
		var domain = ADomain([AState("OrderStatus", ["Draft", "draft", "Placed"])]);

		var violation = Assert.Single(Validate(domain), candidate => candidate.RuleName == "unique_enum_members");

		Assert.Contains("declares member 'Draft' 2 times", violation.Message);
	}

	[Fact]
	public void ANumberWrittenWhereAStateNameBelongsToIsCaughtByTheRules()
	{
		// The reader turns a scalar into its text, so a number reaches the domain as a name and a rule reports it.
		var yaml = "name: Sales\nnamespace: Acme\nenums:\n  - name: Status\n    kind: state\n    initial: Draft\n    members:\n      - name: Draft\n    transitions:\n      - from: Draft\n        to: [5]\nclasses:\n  - name: Order\n    properties:\n      - name: Id\n        type: guid\n        key: true\n";
		var domain = new DomainLoader().LoadFromText(yaml);

		var violation = Assert.Single(
				new DomainValidator().Validate(domain),
				candidate => candidate.RuleName == "state_transitions_are_known");

		Assert.Contains("'5'", violation.Message);
	}

	[Fact]
	public void AnEnumAndAClassCannotShareAName()
	{
		var domain = ADomain(
				[AState("Order", ["Draft", "Placed"])],
				AClass("Order", Property("Id", "guid", key: true)));

		var violation = Assert.Single(Validate(domain), candidate => candidate.RuleName == "unique_enum_names");

		Assert.Equal("Sales.Order", violation.Path);
		Assert.Contains("generated under the same name", violation.Message);
	}

	[Fact]
	public void APropertyOfAStateMustSayThatItIsOne()
	{
		var domain = ADomain(
				[AState("OrderStatus", ["Draft", "Placed"], moves: [AMove("Draft", "Placed")])],
				AClass("Order", Property("Status", "OrderStatus")));

		var violation = Assert.Single(Validate(domain), candidate => candidate.RuleName == "state_properties_marked");

		Assert.Equal(RuleSeverity.Warning, violation.Severity);
		Assert.Equal("Sales.Order.Status", violation.Path);
		Assert.Contains("state: true", violation.Message);
	}

	[Fact]
	public void OnlyAPropertyHoldingAStateMayBeMarkedAsOne()
	{
		var plain = AState("PaymentMethod", ["Card", "Invoice"], kind: EnumKind.Enum);

		var domain = ADomain(
				[plain],
				AClass("Order", Property("Payment", "PaymentMethod", state: true), Property("Comment", "string", state: true)));

		var violations = Validate(domain).Where(violation => violation.RuleName == "marked_property_is_state").ToList();

		Assert.Equal(2, violations.Count);
		Assert.All(violations, violation => Assert.Equal(RuleSeverity.Error, violation.Severity));
		Assert.Contains("is not a state enum", violations[0].Message);
	}

	[Fact]
	public void AnEnumOfTheDomainIsAKnownPropertyType()
	{
		var state = AState("OrderStatus", ["Draft", "Placed"], moves: [AMove("Draft", "Placed")]);
		var payment = AState("PaymentMethod", ["Card", "Invoice"], kind: EnumKind.Enum);

		var domain = ADomain(
				[state, payment],
				AClass("Order", Property("Status", "OrderStatus", state: true), Property("Payment", "PaymentMethod")),
				AClass("Line", Property("Status", "OrderStatus", state: true)));

		var violations = Validate(domain);

		Assert.DoesNotContain(violations, violation => violation.RuleName == "known_property_types");
		Assert.DoesNotContain(violations, violation => violation.RuleName == "consistent_property_types");
	}

	[Fact]
	public void AnUndocumentedEnumAndAnUndocumentedMemberAreReported()
	{
		var undocumented = new EnumDescription
		{
			Name = "OrderStatus",
			Kind = EnumKind.State,
			InitialState = "Draft",
			Members = [new EnumMemberDescription("Draft"), new EnumMemberDescription("Placed", 1, "Documented on purpose.")]
		};

		var violations = Validate(ADomain([undocumented]));

		Assert.Contains(violations, violation =>
				violation.RuleName == "all_members_documented" && violation.Path == "Sales.OrderStatus");
		Assert.Contains(violations, violation =>
				violation.RuleName == "all_members_documented" && violation.Path == "Sales.OrderStatus.Draft");
	}

	[Fact]
	public void AStateOfTheSampleDomainIsValid()
	{
		var domain = new DomainLoader().LoadFromText(WithStates);

		Assert.Empty(new DomainValidator().Validate(domain));
	}

	[Fact]
	public void EveryDefaultDomainCarriesTheStateRules()
	{
		var names = DomainRules.Default().Select(rule => rule.Name).OrderBy(name => name, StringComparer.Ordinal).ToList();

		Assert.Equal(19, names.Count);
		Assert.Contains("unique_enum_names", names);
		Assert.Contains("unique_enum_members", names);
		Assert.Contains("state_transitions_are_known", names);
		Assert.Contains("state_initial_declared", names);
		Assert.Contains("states_are_reachable", names);
		Assert.Contains("state_properties_marked", names);
		Assert.Contains("marked_property_is_state", names);
	}

	[Fact]
	public void AFileCanTurnAStateRuleOff()
	{
		var yaml = WithStates.Replace("classes:", "rules:\n  states_are_reachable: off\n\nclasses:");

		var domain = new DomainLoader().LoadFromText(yaml);

		Assert.Contains("states_are_reachable", domain.DisabledRules);
		Assert.DoesNotContain("states_are_reachable", new DomainValidator().EffectiveRules(domain).Select(rule => rule.Name));
	}

	private static IReadOnlyList<DomainViolation> Validate(Domain domain) => new DomainValidator().Validate(domain);

	private static Domain ADomain(EnumDescription[] enums, params ClassDescription[] classes) =>
			new()
			{
				Name = "Sales",
				Namespace = "Acme.Sales",
				Description = "Everything an order needs.",
				Classes = classes,
				Enums = enums,
				Types = TypeFactory.CreateDefault()
			};

	private static EnumDescription AState(
			string name,
			string[] members,
			string? initial = "Draft",
			StateTransition[]? moves = null,
			EnumKind kind = EnumKind.State) =>
			new()
			{
				Name = name,
				Kind = kind,
				Description = "Documented on purpose.",
				InitialState = initial,
				Members = members.Select(member => new EnumMemberDescription(member, null, "Documented on purpose.")).ToList(),
				Transitions = moves ?? []
			};

	private static StateTransition AMove(string from, params string[] to) => new(from, to, "Documented on purpose.");

	private static ClassDescription AClass(string name, params PropertyDescription[] properties) =>
			new()
			{
				Name = name,
				Description = "Documented on purpose.",
				Properties = properties,
				Relations = []
			};

	private static PropertyDescription Property(
			string name,
			string type,
			bool state = false,
			bool key = false,
			bool required = true) =>
			new()
			{
				Name = name,
				Type = type,
				IsState = state,
				IsKey = key,
				IsRequired = required,
				Description = "Documented on purpose."
			};
}

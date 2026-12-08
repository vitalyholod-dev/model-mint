using ModelMint.Core.Domains;
using ModelMint.Core.Rules;
using ModelMint.Core.Types;
using Xunit;

namespace ModelMint.Core.Tests;

/// <summary>
/// Domain rules are the checks a domain adds on top of its classes: the same property name must
/// mean the same type and the same dimensionality everywhere, names must not collide, and every
/// type a class mentions has to exist.
/// </summary>
public class DomainRulesTests
{
	[Fact]
	public void APropertyNameSpelledWithDifferentTypesIsAnError()
	{
		var domain = ADomain(
				AClass("Customer", properties: [Property("Total", "money")]),
				AClass("Order", properties: [Property("Total", "integer")]));

		var violation = Assert.Single(Validate(domain), candidate => candidate.RuleName == "consistent_property_types");

		Assert.Equal(RuleSeverity.Error, violation.Severity);
		Assert.Equal("Sales.Total", violation.Path);
		Assert.Contains("money", violation.Message);
		Assert.Contains("integer", violation.Message);
	}

	[Fact]
	public void TheSameNameAsACollectionAndAsASingleValueAreDifferentDimensions()
	{
		var domain = ADomain(
				AClass("Customer", properties: [Property("Tags", "string", collection: true)]),
				AClass("Order", properties: [Property("Tags", "string")]));

		Assert.Contains(Validate(domain), violation =>
				violation.RuleName == "consistent_property_types" && violation.Path == "Sales.Tags");
	}

	[Fact]
	public void APropertyNameUsedWithTheSameTypeIsFine()
	{
		var domain = ADomain(
				AClass("Customer", properties: [Property("Total", "money")]),
				AClass("Order", properties: [Property("Total", "money"), Property("Comment", "string", required: false)]));

		Assert.DoesNotContain(Validate(domain), violation => violation.RuleName == "consistent_property_types");
	}

	[Fact]
	public void AClassCannotBeDeclaredTwice()
	{
		var domain = ADomain(AClass("Order"), AClass("Order"));

		var violation = Assert.Single(Validate(domain), candidate => candidate.RuleName == "unique_class_names");

		Assert.Equal("Sales.Order", violation.Path);
		Assert.Contains("declared 2 times", violation.Message);
	}

	[Fact]
	public void APropertyAndARelationCannotShareAMemberName()
	{
		var domain = ADomain(AClass(
				"Customer",
				properties: [Property("Orders", "integer", key: true)],
				relations: [ARelation("Orders", "Order")]));

		var violation = Assert.Single(Validate(domain), candidate => candidate.RuleName == "unique_member_names");

		Assert.Equal("Sales.Customer.Orders", violation.Path);
	}

	[Fact]
	public void APropertyCannotMentionATypeTheDomainDoesNotKnow()
	{
		var domain = ADomain(AClass("Customer", properties: [Property("Status", "orderStatus")]));

		var violation = Assert.Single(Validate(domain), candidate => candidate.RuleName == "known_property_types");

		Assert.Equal("Sales.Customer.Status", violation.Path);
	}

	[Fact]
	public void ATypeDeclaredByTheDomainIsAccepted()
	{
		var types = TypeFactory.CreateDefault();
		types.Register(new DataType(
				"order_status",
				TypeKind.Integer,
				"int",
				"number",
				"int",
				Description: "State an order is in."));

		var domain = ADomainWithTypes([AClass("Customer", properties: [Property("Status", "order_status")])], types);

		Assert.DoesNotContain(Validate(domain), violation => violation.RuleName == "known_property_types");
	}

	[Fact]
	public void ALengthNameIsKnownWithoutBeingDeclared()
	{
		var domain = ADomain(AClass("Customer", properties: [Property("Sku", "string32")]));

		Assert.DoesNotContain(Validate(domain), violation => violation.RuleName == "known_property_types");
	}

	[Fact]
	public void ARelationMustPointToAClassOfTheDomain()
	{
		var domain = ADomain(AClass("Order", relations: [ARelation("Customer", "Customer")]));

		var violation = Assert.Single(Validate(domain), candidate => candidate.RuleName == "relation_targets_exist");

		Assert.Equal("Sales.Order.Customer", violation.Path);
		Assert.Contains("not a class of domain", violation.Message);
	}

	[Fact]
	public void AConcreteClassWithoutAKeyIsReported()
	{
		var domain = ADomain(AClass("Order", properties: [Property("Number", "string32")]));

		var violation = Assert.Single(Validate(domain), candidate => candidate.RuleName == "primary_key_per_class");

		Assert.Equal(RuleSeverity.Warning, violation.Severity);
		Assert.Equal("Sales.Order", violation.Path);
	}

	[Fact]
	public void AnAbstractClassIsAllowedToHaveNoKey()
	{
		var domain = ADomain(
				AClass("AuditedEntity", isAbstract: true, properties: [Property("CreatedAt", "datetime")]),
				AClass("Customer", baseClass: "AuditedEntity", properties: [Property("FullName", "string256")]));

		var violations = Validate(domain).Where(violation => violation.RuleName == "primary_key_per_class").ToList();

		Assert.DoesNotContain(violations, violation => violation.Path == "Sales.AuditedEntity");
		Assert.Contains(violations, violation => violation.Path == "Sales.Customer");
	}

	[Fact]
	public void AKeyDeclaredByABaseClassCountsForTheClassesThatExtendIt()
	{
		var domain = ADomain(
				AClass("AuditedEntity", isAbstract: true, properties: [Property("Id", "guid", key: true)]),
				AClass("Customer", baseClass: "AuditedEntity", properties: [Property("FullName", "string256")]));

		Assert.Empty(Validate(domain));
	}

	[Fact]
	public void ADomainCanTurnTheKeyCheckIntoAnError()
	{
		var domain = ADomain(AClass("Order", properties: [Property("Number", "string32")]))
				.WithRules(DomainRules.PrimaryKeyPerClass(RuleSeverity.Error));

		var violation = Assert.Single(Validate(domain), candidate => candidate.RuleName == "primary_key_per_class");

		Assert.Equal(RuleSeverity.Error, violation.Severity);

		var exception = Assert.Throws<DomainValidationException>(() => new DomainValidator().ValidateOrThrow(domain));
		Assert.Equal("Sales", exception.DomainName);
		Assert.Single(exception.Errors);
	}

	[Fact]
	public void AnUndocumentedMemberIsAWarning()
	{
		var domain = ADomain(AClass(
				"Customer",
				description: null,
				properties: [Property("FullName", "string256", description: null)],
				relations: [ARelation("Orders", "Order", description: null)]));

		var violations = Validate(domain).Where(violation => violation.RuleName == "all_members_documented").ToList();

		Assert.Equal(3, violations.Count);
		Assert.All(violations, violation => Assert.Equal(RuleSeverity.Warning, violation.Severity));
		Assert.Contains(violations, violation => violation.Path == "Sales.Customer.FullName");
		Assert.Contains(violations, violation => violation.Path == "Sales.Customer.Orders");
	}

	[Fact]
	public void ADocumentedDomainHasNoWarnings()
	{
		var domain = ADomain(AClass("Customer", properties: [Property("Id", "guid", key: true)]));

		Assert.Empty(Validate(domain));
	}

	[Fact]
	public void ARuleCanBeSwitchedOffForOneDomain()
	{
		var domain = ADomain(AClass("Customer", properties:
				[
					Property("Id", "guid", key: true),
					Property("FullName", "string256", description: null)
				]))
				.WithoutRule("all_members_documented");

		Assert.Empty(Validate(domain));
		Assert.DoesNotContain("all_members_documented", Names(new DomainValidator().EffectiveRules(domain)));
	}

	[Fact]
	public void ADomainRuleReplacesTheDefaultRuleOfTheSameName()
	{
		var domain = ADomain(AClass("Order", properties: [Property("Number", "string32")]))
				.WithRules(DomainRules.PrimaryKeyPerClass(RuleSeverity.Info));

		var rule = Assert.Single(new DomainValidator().EffectiveRules(domain), candidate =>
				candidate.Name == "primary_key_per_class");

		Assert.Equal(RuleSeverity.Info, rule.Severity);
	}

	[Fact]
	public void ACustomRuleTravelsWithTheDomain()
	{
		var namedRules = DomainRules.For(
				"names_have_a_value",
				RuleSeverity.Error,
				domain => domain.Classes
						.Where(cls => string.IsNullOrWhiteSpace(cls.Name))
						.Select(cls => ($"{domain.Name}", "A class must have a name.")));

		var violation = Assert.Single(
				new DomainValidator().Validate(ADomain(AClass(" ")).WithRules(namedRules)),
				candidate => candidate.RuleName == "names_have_a_value");

		Assert.Equal(RuleSeverity.Error, violation.Severity);
	}

	[Fact]
	public void ErrorsAreReportedBeforeWarnings()
	{
		var violations = Validate(ADomain(AClass("Order", properties: [Property("Status", "orderStatus")])));

		Assert.Equal(RuleSeverity.Error, violations[0].Severity);
		Assert.Equal(RuleSeverity.Warning, violations[^1].Severity);
	}

	[Fact]
	public void WarningsAloneDoNotStopGeneration()
	{
		var domain = ADomain(AClass("Order", properties: [Property("Number", "string32")]));

		Assert.NotEmpty(Validate(domain));
		new DomainValidator().ValidateOrThrow(domain);
	}

	[Fact]
	public void TheDefaultRuleSetIsWhatAValidatorStartsFrom()
	{
		var expected = new[]
		{
			"all_members_documented",
			"consistent_property_types",
			"json_needs_owned_type",
			"known_property_types",
			"marked_property_is_state",
			"owned_types_are_not_relations",
			"owned_types_have_no_cycle",
			"owned_types_have_no_key",
			"owned_types_have_owners",
			"primary_key_per_class",
			"relation_targets_exist",
			"state_initial_declared",
			"state_properties_marked",
			"state_transitions_are_known",
			"states_are_reachable",
			"unique_class_names",
			"unique_enum_members",
			"unique_enum_names",
			"unique_member_names"
		};

		Assert.Equal(expected, Names(new DomainValidator().EffectiveRules(ADomain())).OrderBy(name => name, StringComparer.Ordinal));
	}

	private static IReadOnlyList<DomainViolation> Validate(Domain domain) => new DomainValidator().Validate(domain);

	private static IEnumerable<string> Names(IReadOnlyList<IDomainRule> rules) =>
			rules.Select(rule => rule.Name);

	private static Domain ADomain(params ClassDescription[] classes) =>
			ADomainWithTypes(classes, TypeFactory.CreateDefault());

	private static Domain ADomainWithTypes(ClassDescription[] classes, TypeFactory types) =>
			new()
			{
				Name = "Sales",
				Namespace = "Acme.Sales",
				Description = "Everything an order needs.",
				Classes = classes,
				Types = types
			};

	private static ClassDescription AClass(
			string name,
			string? description = "Documented on purpose.",
			bool isAbstract = false,
			string? baseClass = null,
			PropertyDescription[]? properties = null,
			RelationDescription[]? relations = null) =>
			new()
			{
				Name = name,
				Description = description,
				IsAbstract = isAbstract,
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
			bool computed = false,
			string? description = "Documented on purpose.") =>
			new()
			{
				Name = name,
				Type = type,
				IsCollection = collection,
				IsRequired = required,
				IsKey = key,
				IsComputed = computed,
				Description = description
			};

	private static RelationDescription ARelation(
			string name,
			string target,
			bool many = false,
			bool required = true,
			string? description = "Documented on purpose.") =>
			new()
			{
				Name = name,
				TargetClass = target,
				Cardinality = many ? RelationCardinality.Many : RelationCardinality.One,
				IsRequired = required,
				Description = description
			};
}

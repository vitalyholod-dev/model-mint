using Microsoft.EntityFrameworkCore;
using ModelMint.Core.Domains;
using ModelMint.Core.Rules;
using ModelMint.Core.Types;

namespace ModelMint.Persistence.EfCore.Tests;

public class EfCoreDomainExtractorTests
{
	[Fact]
	public void TheModelBecomesADomainOfClassesAndTypes()
	{
		var domain = Extract();

		Assert.Equal("Sales", domain.Name);
		Assert.Equal("Acme.Sales", domain.Namespace);
		Assert.Equal(4, domain.Classes.Count);

		Assert.True(Assert.Single(domain.Classes, cls => cls.Name == "AuditedEntity").IsAbstract);
		Assert.Equal("AuditedEntity", Assert.Single(domain.Classes, cls => cls.Name == "Order").BaseClassName);
		Assert.Null(Assert.Single(domain.Classes, cls => cls.Name == "OrderLine").BaseClassName);
	}

	[Fact]
	public void ABaseClassComesBeforeTheClassesThatExtendIt()
	{
		var names = Extract().Classes.Select(cls => cls.Name).ToList();

		Assert.True(names.IndexOf("AuditedEntity") < names.IndexOf("Customer"));
		Assert.True(names.IndexOf("AuditedEntity") < names.IndexOf("Order"));
	}

	[Fact]
	public void ADbContextIsReadThroughItsDesignTimeModel()
	{
		using var context = new SalesContext();

		var domain = EfCoreDomainExtractor.Extract(context, "Sales", "Acme.Sales");

		Assert.Equal(4, domain.Classes.Count);
	}

	[Fact]
	public void FacetsOfAColumnBecomeSemanticTypesOfTheDomain()
	{
		var domain = Extract();

		Assert.Equal("string256", Property(domain, "Customer", "FullName").Type);
		Assert.Equal("string32", Property(domain, "Order", "Number").Type);
		Assert.Equal("money", Property(domain, "Order", "Total").Type);
		Assert.Equal("money", Property(domain, "OrderLine", "LineTotal").Type);

		Assert.Equal("nvarchar(256)", domain.Types.Resolve("string256").SqlName);
		Assert.Equal("numeric(18, 2)", domain.Types.Resolve("money").SqlName);
		Assert.Contains("money", domain.Types.KnownTypes);
		Assert.DoesNotContain("number18_2", domain.Types.KnownTypes);
	}

	[Fact]
	public void ADeclaredTypeIsReusableAsATypeOfAnotherClass()
	{
		var domain = Extract();

		Assert.Equal("string32", Property(domain, "OrderLine", "Sku").Type);
	}

	[Fact]
	public void ACollectionIsNotMistakenForAComplexTypeAndANullableIsNotACollection()
	{
		var domain = Extract();

		var tags = Property(domain, "Customer", "Tags");
		Assert.True(tags.IsCollection);
		Assert.Equal("string", tags.Type);

		var updatedAt = Property(domain, "AuditedEntity", "UpdatedAt");
		Assert.False(updatedAt.IsCollection);
		Assert.False(updatedAt.IsRequired);
		Assert.Equal("datetime", updatedAt.Type);
	}

	[Fact]
	public void OnlyTheDeclaredPropertiesOfAClassAreTakenFromIt()
	{
		var domain = Extract();

		Assert.DoesNotContain(PropertyNames(domain, "Customer"), name => name == "Id");
		Assert.Contains(PropertyNames(domain, "Order"), name => name == "CustomerId");

		var key = Assert.Single(PropertyNames(domain, "AuditedEntity"), name => name == "Id");
		Assert.True(Property(domain, "AuditedEntity", key).IsKey);

		Assert.DoesNotContain(PropertyNames(domain, "AuditedEntity"), name => name == "Discriminator");
	}

	[Fact]
	public void CommentsComputedColumnsAndMeaningfulDefaultsTravelIntoTheDomain()
	{
		var domain = Extract();

		Assert.Equal("Name as the customer writes it.", Property(domain, "Customer", "FullName").Description);
		Assert.Equal("Number as it is printed on the invoice.", Property(domain, "Order", "Number").Description);
		Assert.Equal("Moment the row was created.", Property(domain, "AuditedEntity", "CreatedAt").Description);

		Assert.True(Property(domain, "OrderLine", "LineTotal").IsComputed);
		Assert.Equal("1", Property(domain, "OrderLine", "Quantity").DefaultValue);
		Assert.Null(Property(domain, "Order", "Number").DefaultValue);
	}

	[Fact]
	public void ANavigationBecomesARelationWithTheNameItIsSeenFromTheOtherSide()
	{
		var domain = Extract();

		var orders = Assert.Single(domain.FindClass("Customer")!.Relations);
		Assert.Equal("Orders", orders.Name);
		Assert.Equal("Order", orders.TargetClass);
		Assert.Equal(RelationCardinality.Many, orders.Cardinality);
		Assert.True(orders.IsCollection);
		Assert.True(orders.IsRequired);
		Assert.Equal("Customer", orders.BackrefName);

		var relations = domain.FindClass("Order")!.Relations;
		var customer = Assert.Single(relations, relation => relation.Name == "Customer");
		Assert.Equal(RelationCardinality.One, customer.Cardinality);
		Assert.False(customer.IsCollection);
		Assert.Equal("Orders", customer.BackrefName);

		var lines = Assert.Single(relations, relation => relation.Name == "Lines");
		Assert.Equal(RelationCardinality.Many, lines.Cardinality);
		Assert.Equal("Order", lines.BackrefName);
	}

	[Fact]
	public void AColumnTheTypeFactoryCannotNameIsReportedWithThePropertyBehindIt()
	{
		using var context = new UntypedContext();

		var exception = Assert.Throws<InvalidOperationException>(
				() => EfCoreDomainExtractor.Extract(context, "Delivery", "Acme.Delivery"));

		Assert.Contains("UntypedEntity.DeliveryWindow", exception.Message);
		Assert.Contains(nameof(TimeSpan), exception.Message);
	}

	[Fact]
	public void TheExtractedDomainPassesTheRulesItIsSubjectTo()
	{
		var domain = Extract();

		var violations = new DomainValidator().Validate(domain);

		Assert.All(violations, violation => Assert.NotEqual(RuleSeverity.Error, violation.Severity));
	}

	private static Domain Extract()
	{
		using var context = new SalesContext();

		return EfCoreDomainExtractor.Extract(context, "Sales", "Acme.Sales", "Customers, orders and the lines those orders are made of.");
	}

	private static ClassDescription ClassOf(Domain domain, string name) =>
			Assert.Single(domain.Classes, cls => cls.Name == name);

	private static PropertyDescription Property(Domain domain, string className, string propertyName) =>
			Assert.Single(ClassOf(domain, className).Properties, property => property.Name == propertyName);

	private static IReadOnlyList<string> PropertyNames(Domain domain, string className) =>
			ClassOf(domain, className).Properties.Select(property => property.Name).ToList();
}

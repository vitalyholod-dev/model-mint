using ModelMint.Core.Domains;
using ModelMint.Core.Rules;

namespace ModelMint.Persistence.EfCore.Tests;

public class OwnedExtractionTests
{
	[Fact]
	public void AnOwnedTypeIsAClassOfTheDomainMarkedAsOwned()
	{
		var domain = Extract();

		Assert.Equal(["Shipment", "DeliveryAddress", "GeoPoint", "Parcel"], domain.Classes.Select(cls => cls.Name));
		Assert.True(ClassOf(domain, "Shipment").IsOwned == false);

		// The model gives the same address one entity type per place it is held; the domain names it
		// once.
		Assert.Equal(1, domain.Classes.Count(cls => cls.Name == "DeliveryAddress"));
		Assert.True(ClassOf(domain, "DeliveryAddress").IsOwned);
		Assert.True(ClassOf(domain, "GeoPoint").IsOwned);
		Assert.NotNull(domain.FindOwnedClass("Parcel"));
		Assert.Null(domain.FindOwnedClass("Shipment"));
	}

	[Fact]
	public void ANavigationToAnOwnedTypeComesBackAsAPropertyOfTheClassHoldingIt()
	{
		var domain = Extract();

		var shipping = Property(domain, "Shipment", "ShippingAddress");
		Assert.Equal("DeliveryAddress", shipping.Type);
		Assert.False(shipping.IsCollection);

		var parcels = Property(domain, "Shipment", "Parcels");
		Assert.Equal("Parcel", parcels.Type);
		Assert.True(parcels.IsCollection);

		Assert.Empty(ClassOf(domain, "Shipment").Relations);
	}

	[Fact]
	public void APropertyHeldAsOneJsonValueIsMarkedAndOneHeldInColumnsIsNot()
	{
		var domain = Extract();

		Assert.True(Property(domain, "Shipment", "ShippingAddress").IsJson);
		Assert.True(Property(domain, "Shipment", "Parcels").IsJson);
		Assert.False(Property(domain, "Shipment", "BillingAddress").IsJson);
	}

	[Fact]
	public void AnOwnedTypeNestedInAnOwnedTypeIsAPropertyWithoutAJsonMarkOfItsOwn()
	{
		var domain = Extract();

		var geo = Property(domain, "DeliveryAddress", "Geo");
		Assert.Equal("GeoPoint", geo.Type);
		Assert.False(geo.IsJson);
		Assert.False(Property(domain, "Parcel", "Geo").IsJson);
	}

	[Fact]
	public void AnOwnedClassIsReadWithoutAKeyAndWithoutRelations()
	{
		var domain = Extract();

		foreach (var owned in new[] { "DeliveryAddress", "GeoPoint", "Parcel" })
		{
			Assert.Empty(ClassOf(domain, owned).Relations);
			Assert.DoesNotContain(ClassOf(domain, owned).Properties, property => property.IsKey);
		}

		// The key of an owned type is the key of its owner, written as shadow properties: the members
		// of the class are the values it carries.
		Assert.Equal(
				["City", "Geo", "Line1"],
				PropertyNames(domain, "DeliveryAddress").OrderBy(name => name, StringComparer.Ordinal));
		Assert.Equal(
				["Geo", "Tracking"],
				PropertyNames(domain, "Parcel").OrderBy(name => name, StringComparer.Ordinal));
	}

	[Fact]
	public void TheFacetsOfAPropertyInsideAnOwnedTypeReachTheSemanticType()
	{
		var domain = Extract();

		Assert.Equal("string256", Property(domain, "DeliveryAddress", "Line1").Type);
		Assert.Equal("string32", Property(domain, "Parcel", "Tracking").Type);
		Assert.Equal("number", Property(domain, "GeoPoint", "Latitude").Type);
	}

	[Fact]
	public void ANullableNavigationToAnOwnedTypeIsNotStoredAsAnOptionalOne()
	{
		var domain = Extract();

		// EF Core gives an owned type the key of its owner, so the link is always required in the
		// model: the fact that a C# member may be null is nowhere in the model to read.
		Assert.True(Property(domain, "Shipment", "BillingAddress").IsRequired);
		Assert.True(Property(domain, "DeliveryAddress", "Geo").IsRequired);
	}

	[Fact]
	public void TheDomainOfOwnedTypesPassesTheRulesItIsSubjectTo()
	{
		var violations = new DomainValidator().Validate(Extract());

		Assert.All(violations, violation => Assert.NotEqual(RuleSeverity.Error, violation.Severity));
	}

	private static Domain Extract()
	{
		using var context = new ShippingContext();

		return EfCoreDomainExtractor.Extract(
				context,
				"Shipping",
				"Acme.Shipping",
				"Shipments, the addresses they are sent to and the parcels they are made of.");
	}

	private static ClassDescription ClassOf(Domain domain, string name) =>
			Assert.Single(domain.Classes, cls => cls.Name == name);

	private static PropertyDescription Property(Domain domain, string className, string propertyName) =>
			Assert.Single(ClassOf(domain, className).Properties, property => property.Name == propertyName);

	private static IReadOnlyList<string> PropertyNames(Domain domain, string className) =>
			ClassOf(domain, className).Properties.Select(property => property.Name).ToList();
}

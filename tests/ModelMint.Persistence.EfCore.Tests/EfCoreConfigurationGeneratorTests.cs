using ModelMint.Core.Generation;
using ModelMint.Templates;

namespace ModelMint.Persistence.EfCore.Tests;

public class EfCoreConfigurationGeneratorTests
{
	[Fact]
	public void TheProjectContributesTheConfigurationFragmentToTheSharedEngine()
	{
		Assert.Contains("EfCore/Configuration", EfCoreTemplates.Names);

		var builtIn = new ScribanTemplateEngine();
		var extended = EfCoreTemplates.ExtendEngine(builtIn);

		Assert.True(extended.HasTemplate("EfCore/Configuration"));
		Assert.False(builtIn.HasTemplate("EfCore/Configuration"));
		Assert.True(extended.HasTemplate("CSharp/File"));
	}

	[Fact]
	public void AConfigurationFileIsWrittenForEveryClassWithATableOfItsOwn()
	{
		var files = GenerateShipping(GenerationContext.Create());

		var paths = files.Select(file => file.RelativePath).ToList();
		Assert.Contains("Config/ShipmentConfiguration.cs", paths);

		// An owned type is written by the configuration of the class holding it, never by one of its
		// own, and an abstract class has no table to configure.
		Assert.DoesNotContain("Config/DeliveryAddressConfiguration.cs", paths);
		Assert.DoesNotContain("Config/GeoPointConfiguration.cs", paths);
		Assert.DoesNotContain("Config/ParcelConfiguration.cs", paths);

		var file = Assert.Single(files);
		Assert.Equal("CSharp", file.Language);
		Assert.Equal("Shipment", file.Owner);
	}

	[Fact]
	public void AnOwnedTypeTheDomainMarksAsJsonIsWrittenAsOneJsonValue()
	{
		var content = ContentOf(GenerateShipping(GenerationContext.Create()), "Config/ShipmentConfiguration.cs");

		Assert.Contains("public sealed class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>", content);
		Assert.Contains("public void Configure(EntityTypeBuilder<Shipment> builder)", content);
		Assert.Contains("using Microsoft.EntityFrameworkCore.Metadata.Builders;", content);

		Assert.Contains("var shippingAddressBuilder = builder.OwnsOne(entity => entity.ShippingAddress);", content);
		Assert.Contains("shippingAddressBuilder.ToJson();", content);

		Assert.Contains("var parcelsBuilder = builder.OwnsMany(entity => entity.Parcels);", content);
		Assert.Contains("parcelsBuilder.ToJson();", content);
	}

	[Fact]
	public void AnOwnedTypeNobodyMarksAsJsonIsWrittenAsColumnsOfTheOwner()
	{
		var content = ContentOf(GenerateShipping(GenerationContext.Create()), "Config/ShipmentConfiguration.cs");

		Assert.Contains("var billingAddressBuilder = builder.OwnsOne(entity => entity.BillingAddress);", content);
		Assert.DoesNotContain("billingAddressBuilder.ToJson();", content);
		Assert.DoesNotContain("var shippingAddressBuilder = builder.OwnsMany", content);
	}

	[Fact]
	public void AnOwnedTypeNestedInsideAnotherIsNotGivenAJsonColumnOfItsOwn()
	{
		var content = ContentOf(GenerateShipping(GenerationContext.Create()), "Config/ShipmentConfiguration.cs");

		Assert.Contains(
				"var shippingAddressGeoBuilder = shippingAddressBuilder.OwnsOne(entity => entity.Geo);",
				content);
		Assert.Contains(
				"var billingAddressGeoBuilder = billingAddressBuilder.OwnsOne(entity => entity.Geo);",
				content);
		Assert.DoesNotContain("shippingAddressGeoBuilder.ToJson();", content);
		Assert.DoesNotContain("parcelsGeoBuilder.ToJson();", content);
	}

	[Fact]
	public void TheSizesTheDomainAsksForAreWrittenOnBothSidesOfAnOwnedType()
	{
		var content = ContentOf(GenerateShipping(GenerationContext.Create()), "Config/ShipmentConfiguration.cs");

		Assert.Contains("builder.Property(entity => entity.Reference).HasMaxLength(32);", content);
		Assert.Contains("shippingAddressBuilder.Property(entity => entity.Line1).HasMaxLength(256);", content);
		Assert.Contains("shippingAddressBuilder.Property(entity => entity.City).HasMaxLength(256);", content);
		Assert.Contains("parcelsBuilder.Property(entity => entity.Tracking).HasMaxLength(32);", content);
		Assert.Contains("shippingAddressGeoBuilder.Property(entity => entity.Latitude).HasPrecision(18, 4);", content);
		Assert.Contains("parcelsGeoBuilder.Property(entity => entity.Longitude).HasPrecision(18, 4);", content);
	}

	[Fact]
	public void AWholeDomainFileConfiguresEveryClassOfTheDomain()
	{
		var files = GenerateShipping(GenerationContext.Create().WithLayout(OutputLayout.PerDomain));

		var content = ContentOf(files, "Shipping.Config.cs");

		Assert.Contains("public sealed class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>", content);
		Assert.Contains("var shippingAddressBuilder = builder.OwnsOne(entity => entity.ShippingAddress);", content);
		Assert.Single(files);
	}

	[Fact]
	public void AModelWithoutOwnedTypesIsConfiguredWithoutOwnedBlocks()
	{
		var content = ContentOf(GenerateSales(GenerationContext.Create()), "Config/OrderConfiguration.cs");

		Assert.Contains("builder.Property(entity => entity.Number).HasMaxLength(32);", content);
		Assert.Contains("builder.Property(entity => entity.Total).HasPrecision(18, 2);", content);
		Assert.DoesNotContain("OwnsOne", content);
		Assert.DoesNotContain("OwnsMany", content);
		Assert.DoesNotContain("ToJson", content);

		var paths = GenerateSales(GenerationContext.Create()).Select(file => file.RelativePath).ToList();
		Assert.Contains("Config/CustomerConfiguration.cs", paths);
		Assert.Contains("Config/OrderConfiguration.cs", paths);
		Assert.Contains("Config/OrderLineConfiguration.cs", paths);
		Assert.Equal(3, paths.Count);
	}

	private static IReadOnlyList<GeneratedFile> GenerateShipping(GenerationContext generation)
	{
		using var sample = new ShippingContext();

		return EfCoreConfigurationGenerator.Create().Generate(
				EfCoreDomainExtractor.Extract(sample, "Shipping", "Acme.Shipping"),
				generation);
	}

	private static IReadOnlyList<GeneratedFile> GenerateSales(GenerationContext generation)
	{
		using var sample = new SalesContext();

		return EfCoreConfigurationGenerator.Create().Generate(
				EfCoreDomainExtractor.Extract(sample, "Sales", "Acme.Sales"),
				generation);
	}

	private static string ContentOf(IReadOnlyList<GeneratedFile> files, string relativePath) =>
			Assert.Single(files, file => file.RelativePath == relativePath).Content;
}

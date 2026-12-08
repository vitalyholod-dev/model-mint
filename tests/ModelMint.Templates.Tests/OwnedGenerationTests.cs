using ModelMint.Core.Generation;

namespace ModelMint.Templates.Tests;

/// <summary>
/// How owned types travel through the generated code: the owner holds them, their transfer objects
/// carry them, and the mapping builds one from the other. Owned types ask for a class of their own
/// but never for a service or a repository of their own.
/// </summary>
public class OwnedGenerationTests
{
	[Fact]
	public void AnOwnedTypeIsAFileOfItsOwnUnitAndNotAnEntity()
	{
		var files = CSharp();
		var paths = files.Select(file => file.RelativePath).ToList();

		Assert.Equal(17, files.Count);

		Assert.Contains("Entities/Order.cs", paths);
		Assert.Contains("Owned/Address.cs", paths);
		Assert.Contains("Owned/GeoPoint.cs", paths);

		Assert.DoesNotContain("Entities/Address.cs", paths);
		Assert.DoesNotContain("Entities/Invoice.cs", paths);
		Assert.DoesNotContain("Services/AddressService.cs", paths);
		Assert.DoesNotContain("Repositories/InvoiceRepository.cs", paths);

		Assert.Equal("Owned", Assert.Single(files, file => file.RelativePath == "Owned/Address.cs").Unit);
		Assert.Equal("Address", Assert.Single(files, file => file.RelativePath == "Owned/Address.cs").Owner);
	}

	[Fact]
	public void TheOwnerHoldsTheOwnedClassAndCollectionsOfIt()
	{
		var content = ContentOf(CSharp(), "Entities/Order.cs");

		Assert.Contains("public required Address ShippingAddress { get; set; }", content);
		Assert.Contains("public Address? BillingAddress { get; set; }", content);
		Assert.Contains("public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();", content);
		Assert.Contains("public ICollection<Label>? Labels { get; set; } = new List<Label>();", content);
	}

	[Fact]
	public void AnOwnedClassIsWrittenWithoutAKeyOfItsOwn()
	{
		var content = ContentOf(CSharp(), "Owned/Address.cs");

		Assert.Contains("public class Address", content);
		Assert.Contains("/// A place goods and invoices can go to.", content);
		Assert.Contains("public required string Line1 { get; set; }", content);
		Assert.Contains("public GeoPoint? Geo { get; set; }", content);
		Assert.DoesNotContain("Guid Id", content);
	}

	[Fact]
	public void ATransferObjectCarriesAnOwnedTypeAsItsOwnTransferObject()
	{
		var files = CSharp();
		var order = ContentOf(files, "Dtos/OrderDto.cs");

		Assert.Contains("public required AddressDto ShippingAddress { get; init; }", order);
		Assert.Contains("public AddressDto? BillingAddress { get; init; }", order);
		Assert.Contains("public ICollection<InvoiceDto> Invoices { get; init; } = new List<InvoiceDto>();", order);
		Assert.Contains("public ICollection<LabelDto>? Labels { get; init; } = new List<LabelDto>();", order);
		Assert.DoesNotContain("ICollection<Invoice> Invoices", order);

		Assert.Contains("public sealed class AddressDto", ContentOf(files, "Dtos/AddressDto.cs"));
		Assert.Contains("public GeoPointDto? Geo { get; init; }", ContentOf(files, "Dtos/AddressDto.cs"));
	}

	[Fact]
	public void TheMappingBuildsAnOwnedTypeFromItsTransferObjectAndBack()
	{
		var mapping = ContentOf(CSharp(), "Mappings/OrderMapping.cs");

		Assert.Contains("ShippingAddress = source.ShippingAddress.ToDto(),", mapping);
		Assert.Contains("BillingAddress = source.BillingAddress?.ToDto(),", mapping);
		Assert.Contains("Invoices = source.Invoices.Select(item => item.ToDto()).ToList(),", mapping);
		Assert.Contains("Labels = source.Labels is null ? null : source.Labels.Select(item => item.ToDto()).ToList(),", mapping);

		Assert.Contains("ShippingAddress = source.ShippingAddress.FromDto(),", mapping);
		Assert.Contains("BillingAddress = source.BillingAddress?.FromDto(),", mapping);
		Assert.Contains("Invoices = source.Invoices.Select(item => item.FromDto()).ToList(),", mapping);
		Assert.Contains("Labels = source.Labels is null ? null : source.Labels.Select(item => item.FromDto()).ToList(),", mapping);
	}

	[Fact]
	public void AnOwnedTypeIsMappedTheSameWayItsOwnerIs()
	{
		var files = CSharp();

		Assert.Contains("public static AddressDto ToDto(this Address source)", ContentOf(files, "Mappings/AddressMapping.cs"));
		Assert.Contains("Geo = source.Geo?.ToDto(),", ContentOf(files, "Mappings/AddressMapping.cs"));
		Assert.Contains("Geo = source.Geo?.FromDto(),", ContentOf(files, "Mappings/AddressMapping.cs"));
	}

	[Fact]
	public void ADomainFileKeepsOwnedTypesApartFromEntities()
	{
		var files = CSharp(GenerationContext.Create().WithLayout(OutputLayout.PerDomain));
		var paths = files.Select(file => file.RelativePath).ToList();

		Assert.Contains("Sales.Entities.cs", paths);
		Assert.Contains("Sales.Owned.cs", paths);

		var entities = ContentOf(files, "Sales.Entities.cs");
		var owned = ContentOf(files, "Sales.Owned.cs");

		Assert.Contains("public class Order", entities);
		Assert.DoesNotContain("public class Address", entities);
		Assert.Contains("public class Address", owned);
		Assert.Contains("public class GeoPoint", owned);
		Assert.DoesNotContain("public class Order", owned);
	}

	[Fact]
	public void AnInterfaceOfTheOwnerImportsTheInterfaceOfTheOwnedType()
	{
		var files = TypeScript();
		var paths = files.Select(file => file.RelativePath).ToList();

		Assert.Contains("Dtos/AddressDto.ts", paths);
		Assert.Contains("Dtos/GeoPointDto.ts", paths);

		var order = ContentOf(files, "Dtos/OrderDto.ts");

		Assert.Contains("export interface OrderDto {", order);
		Assert.Contains("import { AddressDto } from \"./AddressDto\";", order);
		Assert.Contains("import { InvoiceDto } from \"./InvoiceDto\";", order);
		Assert.Contains("ShippingAddress: AddressDto;", order);
		Assert.Contains("BillingAddress?: AddressDto;", order);
		Assert.Contains("Invoices: InvoiceDto[];", order);
		Assert.Contains("Labels?: LabelDto[];", order);
		Assert.DoesNotContain("ShippingAddress: Address;", order);

		Assert.Contains("import { GeoPointDto } from \"./GeoPointDto\";", ContentOf(files, "Dtos/AddressDto.ts"));
		Assert.Contains("Geo?: GeoPointDto;", ContentOf(files, "Dtos/AddressDto.ts"));
	}

	[Fact]
	public void OneInterfaceFileOfTheWholeDomainNeedsNoImportOfItsOwnOwnedTypes()
	{
		var files = TypeScript(GenerationContext.Create().WithLayout(OutputLayout.PerDomain));
		var content = ContentOf(files, "Sales.Dtos.ts");

		Assert.Contains("export interface AddressDto {", content);
		Assert.Contains("ShippingAddress: AddressDto;", content);
		Assert.DoesNotContain("from \"./AddressDto\"", content);
	}

	private static IReadOnlyList<GeneratedFile> CSharp() => CSharp(GenerationContext.Create());

	private static IReadOnlyList<GeneratedFile> CSharp(GenerationContext context) =>
			new CSharpGenerator(new ScribanTemplateEngine()).Generate(SampleOwned.Domain(), context);

	private static IReadOnlyList<GeneratedFile> TypeScript() => TypeScript(GenerationContext.Create());

	private static IReadOnlyList<GeneratedFile> TypeScript(GenerationContext context) =>
			new TypeScriptGenerator(new ScribanTemplateEngine()).Generate(SampleOwned.Domain(), context);

	private static string ContentOf(IReadOnlyList<GeneratedFile> files, string relativePath) =>
			Assert.Single(files, file => file.RelativePath == relativePath).Content;
}

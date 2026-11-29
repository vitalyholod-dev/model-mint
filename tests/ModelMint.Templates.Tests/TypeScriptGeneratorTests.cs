using ModelMint.Core.Domains;
using ModelMint.Core.Generation;

namespace ModelMint.Templates.Tests;

public class TypeScriptGeneratorTests
{
	[Fact]
	public void OneInterfaceFilePerConcreteClassAndOneSharedTypeFile()
	{
		var files = Generate();

		var paths = files.Select(file => file.RelativePath).ToList();
		Assert.Contains("Sales.Types.ts", paths);
		Assert.Contains("Dtos/CustomerDto.ts", paths);
		Assert.Contains("Dtos/OrderDto.ts", paths);
		Assert.Contains("Dtos/OrderLineDto.ts", paths);
		Assert.DoesNotContain("Dtos/AuditedEntityDto.ts", paths);
		Assert.Equal(4, files.Count);
		Assert.All(files, file => Assert.Equal("TypeScript", file.Language));
	}

	[Fact]
	public void AConstrainedTypeBecomesANamedTypeOfTheTargetLanguage()
	{
		var content = ContentOf(Generate(), "Sales.Types.ts");

		Assert.Contains("export type Money = number;", content);
		Assert.Contains("export type String256 = string;", content);
		Assert.Contains("export type String32 = string;", content);
	}

	[Fact]
	public void AnInterfaceMemberUsesTheNamedTypeAndImportsIt()
	{
		var content = ContentOf(Generate(), "Dtos/OrderDto.ts");

		Assert.Contains("export interface OrderDto {", content);
		Assert.Contains("Number: String32;", content);
		Assert.Contains("Total: Money;", content);
		Assert.Contains("Discount?: Money;", content);
		Assert.Contains("Note?: string;", content);
		Assert.Contains("from \"../Sales.Types\"", content);
	}

	[Fact]
	public void ARelationIsImportedFromTheFileThatDeclaresIt()
	{
		var content = ContentOf(Generate(), "Dtos/OrderDto.ts");

		Assert.Contains("Customer: CustomerDto;", content);
		Assert.Contains("Lines: OrderLineDto[];", content);
		Assert.Contains("from \"./CustomerDto\"", content);
		Assert.Contains("from \"./OrderLineDto\"", content);
	}

	[Fact]
	public void AnOptionalPropertyIsAnOptionalMember()
	{
		var content = ContentOf(Generate(), "Dtos/CustomerDto.ts");

		Assert.Contains("Email?: string;", content);
		Assert.Contains("FullName: String256;", content);
		Assert.Contains("IsVip: boolean;", content);
		Assert.Contains("Tags: string[];", content);
	}

	[Fact]
	public void ACommentTravelsIntoJsDocAndCanBeSwitchedOff()
	{
		var content = ContentOf(Generate(), "Dtos/OrderDto.ts");
		Assert.Contains("/**", content);
		Assert.Contains("Number as it is printed on the invoice.", content);

		foreach (var file in Generate(GenerationContext.Create().WithComments(false)))
			Assert.DoesNotContain("/**", file.Content);
	}

	[Fact]
	public void ADomainWithoutConstrainedTypesGetsNoTypeFile()
	{
		var domain = new Domain
		{
			Name = "Inventory",
			Namespace = "Acme.Inventory",
			Description = "Items on a shelf, typed only with plain types.",
			Classes =
			[
				new ClassDescription
				{
					Name = "Item",
					Description = "One thing the warehouse keeps.",
					Properties =
					[
						new PropertyDescription
						{
							Name = "Label",
							Type = "string",
							IsRequired = true,
							Description = "How the shelf tag reads."
						},
						new PropertyDescription
						{
							Name = "Count",
							Type = "integer",
							IsRequired = true,
							Description = "How many pieces are on the shelf."
						}
					]
				}
			]
		};

		var paths = Generate(domain).Select(file => file.RelativePath).ToList();

		Assert.Contains("Dtos/ItemDto.ts", paths);
		Assert.DoesNotContain("Inventory.Types.ts", paths);
	}

	[Fact]
	public void TheWholeDomainCanBeWrittenAsOneInterfaceFile()
	{
		var files = Generate(GenerationContext.Create().WithLayout(OutputLayout.PerDomain));

		var paths = files.Select(file => file.RelativePath).ToList();
		Assert.Contains("Sales.Dtos.ts", paths);

		var content = ContentOf(files, "Sales.Dtos.ts");
		Assert.Contains("export interface CustomerDto {", content);
		Assert.Contains("export interface OrderDto {", content);
		Assert.Contains("export interface OrderLineDto {", content);
		Assert.DoesNotContain("export interface AuditedEntityDto", content);
	}

	private static IReadOnlyList<GeneratedFile> Generate() => Generate(SampleSales.Domain());

	private static IReadOnlyList<GeneratedFile> Generate(GenerationContext context) =>
			Generate(SampleSales.Domain(), context);

	private static IReadOnlyList<GeneratedFile> Generate(Domain domain) =>
			Generate(domain, GenerationContext.Create());

	private static IReadOnlyList<GeneratedFile> Generate(Domain domain, GenerationContext context) =>
			new TypeScriptGenerator(new ScribanTemplateEngine()).Generate(domain, context);

	private static string ContentOf(IReadOnlyList<GeneratedFile> files, string relativePath) =>
			Assert.Single(files, file => file.RelativePath == relativePath).Content;
}

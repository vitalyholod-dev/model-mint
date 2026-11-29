using ModelMint.Core.Domains;
using ModelMint.Core.Generation;
using ModelMint.Core.Rules;

namespace ModelMint.Templates.Tests;

public class CSharpGeneratorTests
{
	[Fact]
	public void EveryClassGetsAnEntityAndEveryConcreteClassItsOwnThreeFiles()
	{
		var files = Generate();

		Assert.Equal(16, files.Count);
		Assert.All(files, file => Assert.Equal("CSharp", file.Language));

		var paths = files.Select(file => file.RelativePath).ToList();
		Assert.Contains("Entities/AuditedEntity.cs", paths);
		Assert.Contains("Entities/OrderLine.cs", paths);
		Assert.Contains("Dtos/OrderDto.cs", paths);
		Assert.Contains("Mappings/OrderLineMapping.cs", paths);
		Assert.Contains("Services/CustomerService.cs", paths);
		Assert.Contains("Repositories/OrderRepository.cs", paths);

		Assert.DoesNotContain("Dtos/AuditedEntityDto.cs", paths);
		Assert.DoesNotContain("Mappings/AuditedEntityMapping.cs", paths);
		Assert.DoesNotContain("Services/AuditedEntityService.cs", paths);
		Assert.DoesNotContain("Repositories/AuditedEntityRepository.cs", paths);
	}

	[Fact]
	public void TheNamespaceOfTheDomainIsWrittenOncePerFile()
	{
		foreach (var file in Generate())
		{
			Assert.Contains("namespace Acme.Sales;", file.Content);
			Assert.Equal(1, Count(file.Content, "namespace "));
		}
	}

	[Fact]
	public void AnEntityCarriesCommentsDefaultsCollectionsAndRelations()
	{
		var content = ContentOf(Generate(), "Entities/Order.cs");

		Assert.Contains("public class Order : AuditedEntity", content);
		Assert.Contains("/// Number as it is printed on the invoice.", content);
		Assert.Contains("public required string Number { get; set; }", content);
		Assert.Contains("public string? Note { get; set; }", content);
		Assert.Contains("public decimal Total { get; set; }", content);
		Assert.Contains("public decimal? Discount { get; set; }", content);
		Assert.Contains("public Customer Customer { get; set; } = null!;", content);
		Assert.Contains("public ICollection<OrderLine> Lines { get; set; } = new List<OrderLine>();", content);
	}

	[Fact]
	public void ABaseClassStaysAbstractAndItsChildrenInheritIt()
	{
		var files = Generate();

		Assert.Contains("public abstract class AuditedEntity", ContentOf(files, "Entities/AuditedEntity.cs"));
		Assert.Contains("public class Customer : AuditedEntity", ContentOf(files, "Entities/Customer.cs"));
		Assert.Contains("public Guid Id { get; set; }", ContentOf(files, "Entities/AuditedEntity.cs"));
	}

	[Fact]
	public void ADefaultDeclaredInTheDomainIsWrittenIntoTheEntity()
	{
		Assert.Contains("public int Quantity { get; set; } = 1;", ContentOf(Generate(), "Entities/OrderLine.cs"));
	}

	[Fact]
	public void ATransferObjectIsImmutableAndKeepsWhatTheStoreComputes()
	{
		var files = Generate();
		var line = ContentOf(files, "Dtos/OrderLineDto.cs");

		Assert.Contains("public sealed class OrderLineDto", line);
		Assert.Contains("public decimal LineTotal { get; init; }", line);
		Assert.Contains("public required string Number { get; init; }", ContentOf(files, "Dtos/OrderDto.cs"));

		var order = ContentOf(files, "Dtos/OrderDto.cs");
		Assert.Contains("public CustomerDto? Customer { get; init; }", order);
		Assert.Contains("public ICollection<OrderLineDto>? Lines { get; init; }", order);
	}

	[Fact]
	public void MappingCarriesComputedValuesOutButNeverBackIn()
	{
		var content = ContentOf(Generate(), "Mappings/OrderLineMapping.cs");
		var fromDto = content.Split("FromDto")[1];

		Assert.Contains("public static OrderLineDto ToDto(this OrderLine source)", content);
		Assert.Contains("public static OrderLine FromDto(this OrderLineDto source)", content);
		Assert.Contains("ArgumentNullException.ThrowIfNull(source);", content);
		Assert.Contains("LineTotal = source.LineTotal", content);
		Assert.DoesNotContain("LineTotal", fromDto);
		Assert.Contains("UnitPrice = source.UnitPrice", fromDto);
	}

	[Fact]
	public void ACollectionIsCopiedWhenTheTransferObjectBecomesAnEntity()
	{
		var content = ContentOf(Generate(), "Mappings/CustomerMapping.cs");

		Assert.Contains("Tags = source.Tags.ToList()", content);
		Assert.Equal(2, Count(content, "Tags = source.Tags.ToList()"));
	}

	[Fact]
	public void AServiceDependsOnTheRepositoryInterfaceItSharesNoFileWith()
	{
		var content = ContentOf(Generate(), "Services/CustomerService.cs");

		Assert.Contains("public interface ICustomerService", content);
		Assert.Contains("public sealed class CustomerService : ICustomerService", content);
		Assert.Contains("private readonly ICustomerRepository _repository;", content);
		Assert.Contains("Task<CustomerDto> CreateAsync(CustomerDto input", content);
	}

	[Fact]
	public void ARepositoryFileHoldsItsInterfaceAndAMemoryBackedImplementation()
	{
		var content = ContentOf(Generate(), "Repositories/OrderRepository.cs");

		Assert.Contains("public interface IOrderRepository", content);
		Assert.Contains("public sealed class OrderRepository : IOrderRepository", content);
		Assert.Contains("Task<Order?> FindAsync(Guid id, CancellationToken cancellationToken = default);", content);
		Assert.Contains("Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);", content);
	}

	[Fact]
	public void TheWholeDomainCanBeWrittenAsOneFilePerUnit()
	{
		var files = Generate(GenerationContext.Create().WithLayout(OutputLayout.PerDomain));

		Assert.Equal(5, files.Count);
		var paths = files.Select(file => file.RelativePath).ToList();
		Assert.Contains("Sales.Entities.cs", paths);
		Assert.Contains("Sales.Dtos.cs", paths);
		Assert.Contains("Sales.Mappings.cs", paths);
		Assert.Contains("Sales.Services.cs", paths);
		Assert.Contains("Sales.Repositories.cs", paths);

		var entities = ContentOf(files, "Sales.Entities.cs");
		Assert.Contains("public abstract class AuditedEntity", entities);
		Assert.Contains("public class Customer : AuditedEntity", entities);
		Assert.Contains("public class Order : AuditedEntity", entities);
		Assert.Contains("public class OrderLine", entities);
	}

	[Fact]
	public void CommentsAreXmlDocsAndCanBeSwitchedOff()
	{
		Assert.Contains("/// <summary>", ContentOf(Generate(), "Entities/Order.cs"));

		foreach (var file in Generate(GenerationContext.Create().WithComments(false)))
			Assert.DoesNotContain("///", file.Content);
	}

	[Fact]
	public void NullableAnnotationsFollowTheContext()
	{
		Assert.Contains("#nullable enable", ContentOf(Generate(), "Entities/Order.cs"));

		var files = Generate(GenerationContext.Create().WithNullableAnnotations(false));
		Assert.All(files, file => Assert.DoesNotContain("#nullable", file.Content));
		Assert.Contains("public string Note { get; set; }", ContentOf(files, "Entities/Order.cs"));
	}

	[Fact]
	public void EveryFileSaysItWasGeneratedAndACustomHeaderReplacesThat()
	{
		Assert.All(Generate(), file => Assert.StartsWith("// <auto-generated />", file.Content));

		var files = Generate(new GenerationContext { FileHeader = "// (c) Acme Corp. Written by ModelMint." });
		Assert.All(files, file => Assert.StartsWith("// (c) Acme Corp. Written by ModelMint.", file.Content));
	}

	[Fact]
	public void AClassThatBreaksARuleIsNotGeneratedAtAll()
	{
		var domain = new Domain
		{
			Name = "Broken",
			Namespace = "Acme.Broken",
			Description = "A class whose property names a type the domain does not know.",
			Classes =
			[
				new ClassDescription
				{
					Name = "Ghost",
					Description = "Class that should never reach a template.",
					Properties =
					[
						new PropertyDescription
						{
							Name = "Where",
							Type = "nowhere",
							IsRequired = true,
							Description = "Typed with a name no factory knows."
						}
					]
				}
			]
		};

		var exception = Assert.Throws<DomainValidationException>(() => Generate(domain));

		Assert.Equal("Broken", exception.DomainName);
		Assert.Single(exception.Errors);
	}

	private static IReadOnlyList<GeneratedFile> Generate() => Generate(SampleSales.Domain());

	private static IReadOnlyList<GeneratedFile> Generate(GenerationContext context) =>
			Generate(SampleSales.Domain(), context);

	private static IReadOnlyList<GeneratedFile> Generate(Domain domain) =>
			Generate(domain, GenerationContext.Create());

	private static IReadOnlyList<GeneratedFile> Generate(Domain domain, GenerationContext context) =>
			new CSharpGenerator(new ScribanTemplateEngine()).Generate(domain, context);

	private static string ContentOf(IReadOnlyList<GeneratedFile> files, string relativePath) =>
			Assert.Single(files, file => file.RelativePath == relativePath).Content;

	private static int Count(string text, string value)
	{
		var count = 0;
		for (var index = text.IndexOf(value, StringComparison.Ordinal); index >= 0;
				index = text.IndexOf(value, index + value.Length, StringComparison.Ordinal))
			count++;

		return count;
	}
}

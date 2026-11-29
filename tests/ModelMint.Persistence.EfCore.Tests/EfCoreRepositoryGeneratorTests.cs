using ModelMint.Core.Domains;
using ModelMint.Core.Generation;
using ModelMint.Templates;

namespace ModelMint.Persistence.EfCore.Tests;

public class EfCoreRepositoryGeneratorTests
{
	/// <summary>The contract the plain generator declares and this one implements.</summary>
	private static readonly string[] OrderRepositoryContract =
	[
		"Task<Order?> FindAsync(Guid id, CancellationToken cancellationToken = default)",
		"Task<IReadOnlyList<Order>> ListAsync(CancellationToken cancellationToken = default)",
		"Task<Order> AddAsync(Order entity, CancellationToken cancellationToken = default)",
		"Task<Order> UpdateAsync(Order entity, CancellationToken cancellationToken = default)",
		"Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)"
	];

	[Fact]
	public void TheProjectContributesOneFragmentToTheSharedEngine()
	{
		Assert.Contains("EfCore/Repository", EfCoreTemplates.Names);

		var builtIn = new ScribanTemplateEngine();
		var extended = EfCoreTemplates.ExtendEngine(builtIn);

		Assert.True(extended.HasTemplate("EfCore/Repository"));
		Assert.False(builtIn.HasTemplate("EfCore/Repository"));
		Assert.True(extended.HasTemplate("CSharp/File"));
	}

	[Fact]
	public void TheEfRepositoriesLiveInAFolderOfTheirOwn()
	{
		var files = Generate(GenerationContext.Create());

		var paths = files.Select(file => file.RelativePath).ToList();
		Assert.Contains("EfCore/CustomerEfCoreRepository.cs", paths);
		Assert.Contains("EfCore/OrderEfCoreRepository.cs", paths);
		Assert.Contains("EfCore/OrderLineEfCoreRepository.cs", paths);
		Assert.DoesNotContain("EfCore/AuditedEntityEfCoreRepository.cs", paths);
		Assert.Equal(3, files.Count);
		Assert.All(files, file => Assert.Equal("CSharp", file.Language));
	}

	[Fact]
	public void TheEfImplementationMatchesWhatThePlainGeneratorDeclares()
	{
		var contract = ContentOf(GeneratePlain(GenerationContext.Create()), "Repositories/OrderRepository.cs");
		var implementation = ContentOf(Generate(GenerationContext.Create()), "EfCore/OrderEfCoreRepository.cs");

		Assert.Contains("public interface IOrderRepository", contract);
		Assert.Contains("public sealed class OrderEfCoreRepository : IOrderRepository", implementation);

		foreach (var signature in OrderRepositoryContract)
		{
			Assert.Contains(signature + ";", contract);
			Assert.Contains("public async " + signature, implementation);
		}
	}

	[Fact]
	public void TheImplementationWorksThroughTheContextItIsGiven()
	{
		var content = ContentOf(Generate(GenerationContext.Create()), "EfCore/OrderEfCoreRepository.cs");

		Assert.Contains("private readonly DbContext _context;", content);
		Assert.Contains("private readonly DbSet<Order> _entities;", content);
		Assert.Contains("public OrderEfCoreRepository(DbContext context)", content);
		Assert.Contains("_entities = context.Set<Order>();", content);
		Assert.Contains("_context.Entry(entity).State = EntityState.Modified;", content);
		Assert.Contains("using Microsoft.EntityFrameworkCore;", content);
	}

	[Fact]
	public void AWholeDomainFileHoldsEveryConcreteClassAndDoesNotCollideWithThePlainOne()
	{
		var perDomain = GenerationContext.Create().WithLayout(OutputLayout.PerDomain);

		var files = Generate(perDomain);
		var content = ContentOf(files, "Sales.EfCore.cs");

		Assert.Contains("public sealed class CustomerEfCoreRepository : ICustomerRepository", content);
		Assert.Contains("public sealed class OrderEfCoreRepository : IOrderRepository", content);
		Assert.Contains("public sealed class OrderLineEfCoreRepository : IOrderLineRepository", content);
		Assert.DoesNotContain("AuditedEntityEfCoreRepository", content);

		var plainPaths = GeneratePlain(perDomain).Select(file => file.RelativePath).ToList();
		Assert.Contains("Sales.Repositories.cs", plainPaths);
		Assert.DoesNotContain("Sales.EfCore.cs", plainPaths);
	}

	private static IReadOnlyList<GeneratedFile> Generate(GenerationContext context) =>
			EfCoreRepositoryGenerator.Create().Generate(ExtractDomain(), context);

	private static IReadOnlyList<GeneratedFile> GeneratePlain(GenerationContext context) =>
			new CSharpGenerator(new ScribanTemplateEngine()).Generate(ExtractDomain(), context);

	private static Domain ExtractDomain()
	{
		using var sample = new SalesContext();

		return EfCoreDomainExtractor.Extract(sample, "Sales", "Acme.Sales");
	}

	private static string ContentOf(IReadOnlyList<GeneratedFile> files, string relativePath) =>
			Assert.Single(files, file => file.RelativePath == relativePath).Content;
}

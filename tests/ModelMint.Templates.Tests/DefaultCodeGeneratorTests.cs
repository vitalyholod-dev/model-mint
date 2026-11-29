using ModelMint.Core;
using ModelMint.Templates;
using Xunit;

namespace ModelMint.Templates.Tests;

public class DefaultCodeGeneratorTests
{
	private readonly ScribanTemplateEngine _engine = new();
	private readonly DefaultCodeGenerator _generator;

	public DefaultCodeGeneratorTests()
	{
		var strategies = new ILayerStrategy[]
		{
						new EntityLayerStrategy(),
						new DtoLayerStrategy(),
						new ServiceLayerStrategy(),
						new RepositoryLayerStrategy()
		};
		_generator = new DefaultCodeGenerator(_engine, strategies);
	}

	[Fact]
	public void Generate_ShouldProduceFilesForAllLayers()
	{
		var model = TestModels.Customer;
		var ctx = GenerationContext.Create("TestApp");

		var files = _generator.Generate(model, ctx);

		Assert.NotEmpty(files);

		// Entity layer
		Assert.Contains(files, f => f.Layer == "Entity" && f.RelativePath == "Entities/Customer.cs");

		// Dto layer
		Assert.Contains(files, f => f.Layer == "Dto" && f.RelativePath == "Dtos/CustomerDto.cs");
		Assert.Contains(files, f => f.Layer == "Dto" && f.RelativePath == "Dtos/CustomerMapping.cs");

		// Service layer
		Assert.Contains(files, f => f.Layer == "Service" && f.RelativePath == "Services/ICustomerService.cs");
		Assert.Contains(files, f => f.Layer == "Service" && f.RelativePath == "Services/CustomerService.cs");

		// Repository layer
		Assert.Contains(files, f => f.Layer == "Repository" && f.RelativePath == "Repositories/ICustomerRepository.cs");
		Assert.Contains(files, f => f.Layer == "Repository" && f.RelativePath == "Repositories/CustomerRepository.cs");
	}

	[Fact]
	public void GenerateLayer_ShouldProduceOnlySpecifiedLayer()
	{
		var model = TestModels.Customer;
		var ctx = GenerationContext.Create("TestApp");

		var files = _generator.GenerateLayer(model, "Entity", ctx);

		Assert.All(files, f => Assert.Equal("Entity", f.Layer));
		Assert.Single(files);
	}

	[Fact]
	public void GenerateLayer_UnknownLayer_ShouldThrow()
	{
		var model = TestModels.Customer;
		var ctx = GenerationContext.Create("TestApp");

		Assert.Throws<KeyNotFoundException>(() =>
				_generator.GenerateLayer(model, "Unknown", ctx));
	}

	[Fact]
	public void WriteToDisk_ShouldCreateFiles()
	{
		var model = TestModels.Customer;
		var ctx = GenerationContext.Create("TestApp");
		var files = _generator.Generate(model, ctx);

		var tempDir = Path.Combine(Path.GetTempPath(), $"ModelMintTest_{Guid.NewGuid():N}");
		try
		{
			_generator.WriteToDisk(files, tempDir);

			Assert.True(File.Exists(Path.Combine(tempDir, "Entities/Customer.cs")));
			Assert.True(File.Exists(Path.Combine(tempDir, "Dtos/CustomerDto.cs")));
			Assert.True(File.Exists(Path.Combine(tempDir, "Services/ICustomerService.cs")));
		}
		finally
		{
			if (Directory.Exists(tempDir))
				Directory.Delete(tempDir, recursive: true);
		}
	}
}

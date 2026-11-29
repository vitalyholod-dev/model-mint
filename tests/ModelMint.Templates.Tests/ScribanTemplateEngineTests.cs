using ModelMint.Core;
using ModelMint.Templates;
using Xunit;

namespace ModelMint.Templates.Tests;

public class ScribanTemplateEngineTests
{
	private readonly ScribanTemplateEngine _engine = new();

	[Fact]
	public void GetTemplateNames_ShouldContainAllBuiltInTemplates()
	{
		var names = _engine.GetTemplateNames();

		Assert.Contains("Entity/Entity", names);
		Assert.Contains("Dto/Dto", names);
		Assert.Contains("Dto/Mapping", names);
		Assert.Contains("Service/IService", names);
		Assert.Contains("Service/Service", names);
		Assert.Contains("Repository/IRepository", names);
		Assert.Contains("Repository/Repository", names);
	}

	[Fact]
	public void Render_EntityTemplate_ShouldProduceValidClass()
	{
		var model = CreateTestModel();
		var ctx = GenerationContext.Create("TestApp");

		var result = _engine.Render("Entity/Entity", model, ctx);

		Assert.Contains("class Customer", result);
		Assert.Contains("namespace TestApp;", result);
		Assert.Contains("public string? Name { get; set; }", result);
		Assert.Contains("public int Age { get; set; }", result);
		Assert.Contains("public DateTime CreatedAt { get; set; }", result);
	}

	[Fact]
	public void Render_DtoTemplate_ShouldProduceRecord()
	{
		var model = CreateTestModel();
		var ctx = GenerationContext.Create("TestApp");

		var result = _engine.Render("Dto/Dto", model, ctx);

		Assert.Contains("record CustomerDto", result);
		Assert.Contains("public string? Name { get; init; }", result);
	}

	[Fact]
	public void Render_MappingTemplate_ShouldProduceMappingMethods()
	{
		var model = CreateTestModel();
		var ctx = GenerationContext.Create("TestApp");

		var result = _engine.Render("Dto/Mapping", model, ctx);

		Assert.Contains("static class CustomerMapping", result);
		Assert.Contains("ToDto", result);
		Assert.Contains("ToEntity", result);
	}

	[Fact]
	public void Render_ServiceTemplate_ShouldProduceInterface()
	{
		var model = CreateTestModel();
		var ctx = GenerationContext.Create("TestApp");

		var result = _engine.Render("Service/IService", model, ctx);

		Assert.Contains("interface ICustomerService", result);
		Assert.Contains("GetAllAsync", result);
		Assert.Contains("CreateAsync", result);
	}

	[Fact]
	public void Render_UnknownTemplate_ShouldThrow()
	{
		var model = CreateTestModel();
		var ctx = GenerationContext.Create("TestApp");

		Assert.Throws<KeyNotFoundException>(() =>
				_engine.Render("NonExistent/Template", model, ctx));
	}

	[Fact]
	public void RenderRaw_ShouldWorkWithInlineTemplate()
	{
		var model = CreateTestModel();
		var ctx = GenerationContext.Create("TestApp");

		var result = _engine.RenderRaw("Hello {{ name }}!", model, ctx);

		Assert.Equal("Hello Customer!", result);
	}

	[Fact]
	public void Render_WithXmlDocsDisabled_ShouldNotContainComments()
	{
		var model = CreateTestModel();
		var ctx = new GenerationContext
		{
			RootNamespace = "TestApp",
			GenerateXmlDocs = false
		};

		var result = _engine.Render("Entity/Entity", model, ctx);

		Assert.DoesNotContain("///", result);
	}

	[Fact]
	public void Render_NullableAnnotationsDisabled_ShouldOmitNullableSuffix()
	{
		var model = CreateTestModel();
		var ctx = new GenerationContext
		{
			RootNamespace = "TestApp",
			UseNullableReferenceTypes = false
		};

		var result = _engine.Render("Entity/Entity", model, ctx);

		Assert.Contains("public string Name { get; set; }", result);
	}

	// ─── Test helpers ──────────────────────────────────────────────────

	private static IModelDescriptor CreateTestModel() => new TestModelDescriptor
	{
		Name = "Customer",
		Namespace = "TestApp",
		Properties = new[]
			{
				new TestPropertyDescriptor { Name = "Id", TypeName = "int", IsPrimaryKey = true },
				new TestPropertyDescriptor { Name = "Name", TypeName = "string", IsNullable = true, MaxLength = 100 },
				new TestPropertyDescriptor { Name = "Age", TypeName = "int" },
				new TestPropertyDescriptor { Name = "CreatedAt", TypeName = "DateTime" }
			},
		Relations = new IRelationDescriptor[0]
	};

	// ─── Test doubles ──────────────────────────────────────────────────

	private sealed class TestModelDescriptor : IModelDescriptor
	{
		public string Name { get; init; } = "";
		public string Namespace { get; init; } = "";
		public IReadOnlyList<IPropertyDescriptor> Properties { get; init; } = Array.Empty<IPropertyDescriptor>();
		public IReadOnlyList<IRelationDescriptor> Relations { get; init; } = Array.Empty<IRelationDescriptor>();
		public bool IsAbstract { get; init; }
		public string? BaseTypeName { get; init; }
		public IReadOnlyDictionary<string, object?> Metadata { get; init; } = new Dictionary<string, object?>();
	}

	private sealed class TestPropertyDescriptor : IPropertyDescriptor
	{
		public string Name { get; init; } = "";
		public string TypeName { get; init; } = "";
		public bool IsNullable { get; init; }
		public bool IsPrimaryKey { get; init; }
		public bool IsForeignKey { get; init; }
		public int? MaxLength { get; init; }
		public string? DefaultValue { get; init; }
		public bool IsReadOnly { get; init; }
		public bool IsComputed { get; init; }
	}
}

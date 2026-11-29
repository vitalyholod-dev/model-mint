using ModelMint.Core.Generation;

namespace ModelMint.Templates.Tests;

public class ScribanTemplateEngineTests
{
	[Fact]
	public void TheEngineKnowsEveryFragmentTheGeneratorsCallFor()
	{
		var engine = new ScribanTemplateEngine();

		foreach (var name in new[]
				{
					"CSharp/File",
					"CSharp/Entity",
					"CSharp/Dto",
					"CSharp/Mapping",
					"CSharp/IService",
					"CSharp/Service",
					"CSharp/IRepository",
					"CSharp/Repository",
					"TypeScript/File",
					"TypeScript/Dto",
					"TypeScript/Types"
				})
			Assert.True(engine.HasTemplate(name), $"The engine is missing the '{name}' template.");

		Assert.Equal(engine.TemplateNames.Count, engine.TemplateNames.Distinct().Count());
	}

	[Fact]
	public void AnAddedTemplateComesBackAsANewEngine()
	{
		var builtIn = new ScribanTemplateEngine();
		var extended = builtIn.WithTemplate("Test/Fragment", "hello {{ domain.name }}");

		Assert.False(builtIn.HasTemplate("Test/Fragment"));
		Assert.True(extended.HasTemplate("Test/Fragment"));
		Assert.True(extended.HasTemplate("CSharp/Entity"));
	}

	[Fact]
	public void AFragmentCanIncludeAnotherFragmentByName()
	{
		var engine = new ScribanTemplateEngine().WithTemplate("Test/EntityOnly", "{{ include \"CSharp/Entity\" }}");

		var rendered = engine.Render("Test/EntityOnly", Model("Customer"));

		Assert.Contains("public class Customer : AuditedEntity", rendered);
	}

	[Fact]
	public void TemplatesCallTheTextHelpers()
	{
		var engine = new ScribanTemplateEngine().WithTemplate(
				"Test/Helpers",
				"{{ to_camel_case(\"FullName\") }} {{ to_pascal_case(\"total\") }} {{ pluralize(\"Order\") }} {{ singularize(\"OrderLines\") }}");

		Assert.Equal("fullName Total Orders OrderLine", engine.Render("Test/Helpers", Model("Customer")).Trim());
	}

	[Fact]
	public void ATemplateTheEngineDoesNotKnowIsNamedAlongsideTheOnesItDoes()
	{
		var exception = Assert.Throws<KeyNotFoundException>(
				() => new ScribanTemplateEngine().Render("Nope/Fragment", Model("Customer")));

		Assert.Contains("Nope/Fragment", exception.Message);
		Assert.Contains("CSharp/Entity", exception.Message);
	}

	[Fact]
	public void ATemplateThatDoesNotParseIsRefusedBeforeGenerationStarts()
	{
		var exception = Assert.Throws<InvalidOperationException>(
				() => new ScribanTemplateEngine().WithTemplate("Broken/Fragment", "{{ end }}"));

		Assert.Contains("Broken/Fragment", exception.Message);
		Assert.Contains("does not parse", exception.Message);
	}

	[Fact]
	public void ARuntimeErrorNamesTheTemplateThatHitIt()
	{
		var engine = new ScribanTemplateEngine().WithTemplate("Broken/Run", "{{ nothing_here() }}");

		var exception = Assert.Throws<InvalidOperationException>(() => engine.Render("Broken/Run", Model("Customer")));

		Assert.Contains("Broken/Run", exception.Message);
		Assert.Contains("failed to render", exception.Message);
	}

	[Fact]
	public void AFragmentWithoutADeclaredClassStillSeesTheWholeDomain()
	{
		var engine = new ScribanTemplateEngine().WithTemplate(
				"Test/AllClasses",
				"{{ for cls in classes }}{{ cls.name }} {{ end }}");

		Assert.Equal("AuditedEntity Customer Order OrderLine", engine.Render("Test/AllClasses", Model(null)).Trim());
	}

	private static TemplateModel Model(string? className)
	{
		var domain = SampleSales.Domain();

		return new TemplateModel
		{
			Domain = domain,
			Context = GenerationContext.Create(),
			Class = className is null ? null : domain.FindClass(className)
		};
	}
}

public class TemplateOutputTests
{
	[Fact]
	public void LineEndingsBecomeTheOneGitAndEveryToolAgreeOn() =>
			Assert.Equal("a\nb\n", TemplateOutput.Normalize("a\r\nb\r\n"));

	[Fact]
	public void SeveralBlankLinesCollapseIntoOne() =>
			Assert.Equal("a\n\nb\n", TemplateOutput.Normalize("a\n\n\n\nb\n"));

	[Fact]
	public void TrailingSpacesAndBlankLinesAroundTheFileGoAway() =>
			Assert.Equal("a\n", TemplateOutput.Normalize("\n\na   \t\n\n\n"));

	[Fact]
	public void ABlankLineBeforeAClosingBraceIsDropped() =>
			Assert.Equal("a {\n}\n", TemplateOutput.Normalize("a {\n\n}\n"));

	[Fact]
	public void ABlankLineBetweenTwoImportsIsDropped() =>
			Assert.Equal("using System;\nusing System.Linq;\n", TemplateOutput.Normalize("using System;\n\nusing System.Linq;\n"));
}

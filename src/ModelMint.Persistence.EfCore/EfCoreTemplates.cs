using ModelMint.Templates;

namespace ModelMint.Persistence.EfCore;

/// <summary>
/// The templates this package contributes to the shared template engine. They are embedded
/// resources addressed the same way the built-in ones are: "EfCore/Repository" and
/// "EfCore/Configuration".
/// </summary>
public static class EfCoreTemplates
{
	private const string ResourcePrefix = "ModelMint.Persistence.EfCore.Templates.";

	/// <summary>Template names this package adds to an engine.</summary>
	public static IReadOnlyList<string> Names { get; } = ["EfCore/Repository", "EfCore/Configuration"];

	/// <summary>Source of one of this package's templates, addressed as "EfCore/Configuration".</summary>
	public static string SourceOf(string templateName)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(templateName);

		var resourceName = ResourcePrefix + templateName.Replace('/', '.') + ".scriban";
		var assembly = typeof(EfCoreTemplates).Assembly;
		var stream = assembly.GetManifestResourceStream(resourceName)
				?? throw new InvalidOperationException(
						$"Embedded template '{templateName}' was not found. Available: {string.Join(", ", Names)}.");

		using var reader = new StreamReader(stream);
		return reader.ReadToEnd();
	}

	/// <summary>Returns an engine that knows the built-in templates plus the EF Core ones.</summary>
	public static ScribanTemplateEngine ExtendEngine(ScribanTemplateEngine engine)
	{
		ArgumentNullException.ThrowIfNull(engine);

		return Names.Aggregate(engine, (current, name) => current.WithTemplate(name, SourceOf(name)));
	}
}

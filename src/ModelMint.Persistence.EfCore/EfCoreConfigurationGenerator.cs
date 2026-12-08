using ModelMint.Core.Domains;
using ModelMint.Core.Generation;
using ModelMint.Core.Rules;
using ModelMint.Templates;

namespace ModelMint.Persistence.EfCore;

/// <summary>
/// Generates an <see cref="Microsoft.EntityFrameworkCore.IEntityTypeConfiguration{TEntity}"/> for every
/// concrete class of the domain: the sizes the constrained data types of its properties ask for, and
/// the owned types its properties hold. An owned type marked 'json: true' on the property that holds
/// it is written as one JSON column; an owned type nested inside an owned type is part of that value.
/// </summary>
/// <remarks>
/// Owned types get no configuration file of their own: EF Core maps them through the builder of the
/// class that owns them, which is what the generated configuration does with OwnsOne and OwnsMany.
/// </remarks>
public sealed class EfCoreConfigurationGenerator : ICodeGenerator
{
	/// <summary>Name of the fragment this generator renders.</summary>
	public const string ConfigurationTemplate = "EfCore/Configuration";

	private const string FileTemplate = "CSharp/File";

	private static readonly GenerationUnit[] DefaultUnits =
	[
		new()
		{
			Name = "EfCoreConfiguration",
			Fragment = ConfigurationTemplate,
			// A folder of its own, so a project can keep its mappings beside the store they describe.
			Folder = "Config",
			Extension = ".cs",
			Suffix = "Configuration",
			SkipAbstractClasses = true,
			// An owned type is mapped by its owner, never as an entity type of its own.
			SkipOwnedClasses = true,
			Usings = ["Microsoft.EntityFrameworkCore", "Microsoft.EntityFrameworkCore.Metadata.Builders"]
		}
	];

	private readonly ITemplateEngine _engine;
	private readonly DomainValidator _validator;

	public EfCoreConfigurationGenerator(ITemplateEngine engine)
			: this(engine, new DomainValidator())
	{
	}

	public EfCoreConfigurationGenerator(ITemplateEngine engine, DomainValidator validator)
	{
		ArgumentNullException.ThrowIfNull(engine);
		ArgumentNullException.ThrowIfNull(validator);

		if (!engine.HasTemplate(FileTemplate))
			throw new ArgumentException($"The engine has no '{FileTemplate}' template.", nameof(engine));
		if (!engine.HasTemplate(ConfigurationTemplate))
			throw new ArgumentException(
					$"The engine has no '{ConfigurationTemplate}' template. Build it with EfCoreTemplates.ExtendEngine(...).",
					nameof(engine));

		_engine = engine;
		_validator = validator;
	}

	/// <summary>An engine carrying the built-in templates and the EF Core configuration fragment.</summary>
	public static ScribanTemplateEngine CreateEngine() => EfCoreTemplates.ExtendEngine(new ScribanTemplateEngine());

	/// <summary>A generator ready to use, with its own engine.</summary>
	public static EfCoreConfigurationGenerator Create() => new(CreateEngine());

	/// <inheritdoc />
	public string Language => "CSharp";

	/// <summary>The units this generator renders, in output order.</summary>
	public static IReadOnlyList<GenerationUnit> Units => DefaultUnits;

	/// <summary>Generate with the default generation context.</summary>
	public IReadOnlyList<GeneratedFile> Generate(Domain domain) => Generate(domain, GenerationContext.Create());

	/// <inheritdoc />
	public IReadOnlyList<GeneratedFile> Generate(Domain domain, GenerationContext context)
	{
		ArgumentNullException.ThrowIfNull(domain);
		ArgumentNullException.ThrowIfNull(context);

		_validator.ValidateOrThrow(domain);

		var header = context.FileHeader ?? CSharpGenerator.DefaultFileHeader;
		var files = new List<GeneratedFile>();

		foreach (var unit in DefaultUnits)
		{
			var scope = InScope(domain.Classes, unit);

			if (scope.Count == 0)
				continue;

			if (unit.DomainScoped || context.Layout == OutputLayout.PerDomain)
			{
				files.Add(Render(unit, domain, context, header, scope, cls: null, unit.PathFor(domain)));
				continue;
			}

			foreach (var cls in scope)
				files.Add(Render(unit, domain, context, header, scope, cls, unit.PathFor(cls)));
		}

		return files;
	}

	/// <summary>
	/// The classes this unit writes a configuration for: a class with a key of its own. An abstract
	/// class is mapped through the concrete classes that inherit it, and an owned type is mapped
	/// inside the configuration of its owner.
	/// </summary>
	private static IReadOnlyList<ClassDescription> InScope(IReadOnlyList<ClassDescription> classes, GenerationUnit unit) =>
			classes
					.Where(cls => !unit.SkipAbstractClasses || !cls.IsAbstract)
					.Where(cls => !unit.SkipOwnedClasses || !cls.IsOwned)
					.Where(cls => !unit.OnlyOwnedClasses || cls.IsOwned)
					.ToList();

	private GeneratedFile Render(
			GenerationUnit unit,
			Domain domain,
			GenerationContext context,
			string header,
			IReadOnlyList<ClassDescription> scope,
			ClassDescription? cls,
			string relativePath) =>
			new()
			{
				RelativePath = relativePath,
				Content = _engine.Render(FileTemplate, new TemplateModel
				{
					Domain = domain,
					Context = context,
					Unit = unit.Name,
					Fragment = unit.Fragment,
					FileHeader = header,
					Class = cls,
					Classes = scope,
					DomainScoped = unit.DomainScoped,
					Usings = unit.Usings
				}),
				Unit = unit.Name,
				Owner = cls?.Name ?? domain.Name,
				Language = Language
			};
}

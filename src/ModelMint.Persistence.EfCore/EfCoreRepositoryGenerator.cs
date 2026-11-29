using ModelMint.Core.Domains;
using ModelMint.Core.Generation;
using ModelMint.Core.Rules;
using ModelMint.Templates;

namespace ModelMint.Persistence.EfCore;

/// <summary>
/// Generates repository implementations that store entities in a <see cref="Microsoft.EntityFrameworkCore.DbContext"/>
/// instead of the in-memory store the built-in C# generator writes. Both implement the same
/// generated repository contract, so the rest of the domain does not change.
/// </summary>
public sealed class EfCoreRepositoryGenerator : ICodeGenerator
{
	/// <summary>Name of the fragment this generator renders.</summary>
	public const string RepositoryTemplate = "EfCore/Repository";

	private const string FileTemplate = "CSharp/File";

	private static readonly GenerationUnit[] DefaultUnits =
	[
		new()
		{
			Name = "EfCoreRepository",
			Fragment = RepositoryTemplate,
			// A folder of its own: the plain generator writes the repository interface and its
			// memory-backed implementation into Repositories, this one writes the DbContext-backed
			// implementation of the same interface next to it.
			Folder = "EfCore",
			Extension = ".cs",
			Suffix = "EfCoreRepository",
			SkipAbstractClasses = true,
			Usings =
			[
				"System",
				"System.Collections.Generic",
				"System.Linq",
				"System.Threading",
				"System.Threading.Tasks",
				"Microsoft.EntityFrameworkCore"
			]
		}
	];

	private readonly ITemplateEngine _engine;
	private readonly DomainValidator _validator;

	public EfCoreRepositoryGenerator(ITemplateEngine engine)
			: this(engine, new DomainValidator())
	{
	}

	public EfCoreRepositoryGenerator(ITemplateEngine engine, DomainValidator validator)
	{
		ArgumentNullException.ThrowIfNull(engine);
		ArgumentNullException.ThrowIfNull(validator);

		if (!engine.HasTemplate(FileTemplate))
			throw new ArgumentException($"The engine has no '{FileTemplate}' template.", nameof(engine));
		if (!engine.HasTemplate(RepositoryTemplate))
			throw new ArgumentException(
					$"The engine has no '{RepositoryTemplate}' template. Build it with EfCoreTemplates.ExtendEngine(...).",
					nameof(engine));

		_engine = engine;
		_validator = validator;
	}

	/// <summary>An engine carrying the built-in templates and the EF Core repository fragment.</summary>
	public static ScribanTemplateEngine CreateEngine() => EfCoreTemplates.ExtendEngine(new ScribanTemplateEngine());

	/// <summary>A generator ready to use, with its own engine.</summary>
	public static EfCoreRepositoryGenerator Create() => new(CreateEngine());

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
			var scope = unit.SkipAbstractClasses
					? domain.Classes.Where(cls => !cls.IsAbstract).ToList()
					: domain.Classes;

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

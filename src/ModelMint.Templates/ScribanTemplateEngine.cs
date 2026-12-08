using System.Text;
using ModelMint.Core.Domains;
using ModelMint.Core.Generation;
using ModelMint.Core.Types;
using Scriban;
using Scriban.Parsing;
using Scriban.Runtime;
using Scriban.Syntax;

namespace ModelMint.Templates;

/// <summary>
/// Scriban-backed <see cref="ITemplateEngine"/>. Templates are embedded resources addressed
/// as "CSharp/Entity". A template can pull another one in with <c>include</c>, which is how a
/// file wrapper assembles one class or the whole domain out of the same fragment.
/// </summary>
public sealed class ScribanTemplateEngine : ITemplateEngine
{
	private const string ResourcePrefix = "ModelMint.Templates.Templates.";

	private readonly Dictionary<string, string> _sources = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, Template> _templates = new(StringComparer.OrdinalIgnoreCase);
	private readonly ScriptObject _globalMembers;

	public ScribanTemplateEngine()
	{
		_globalMembers = new ScriptObject();
		RegisterGlobalFunctions();
		LoadEmbeddedTemplates();
	}

	/// <inheritdoc />
	public IReadOnlyCollection<string> TemplateNames => _templates.Keys;

	/// <summary>
	/// Returns an engine that knows one more template, parsed from the given source. Another
	/// project uses it to contribute a fragment ("EfCore/Repository") to the shared file wrapper
	/// instead of editing the built-in set.
	/// </summary>
	public ScribanTemplateEngine WithTemplate(string templateName, string source)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(templateName);
		ArgumentNullException.ThrowIfNull(source);

		var parsed = Template.Parse(source);
		if (parsed is null || parsed.HasErrors)
			throw new InvalidOperationException(
					$"Template '{templateName}' does not parse:\n" + string.Join("\n", parsed?.Messages ?? []));

		var extended = new ScribanTemplateEngine();
		foreach (var (name, knownSource) in _sources)
			extended._sources[name] = knownSource;
		foreach (var (name, template) in _templates)
			extended._templates[name] = template;

		extended._sources[templateName] = source;
		extended._templates[templateName] = parsed;
		return extended;
	}

	/// <inheritdoc />
	public bool HasTemplate(string templateName) => _templates.ContainsKey(templateName);

	/// <inheritdoc />
	public string Render(string templateName, TemplateModel model)
	{
		ArgumentNullException.ThrowIfNull(model);
		if (!_templates.TryGetValue(templateName, out var template))
			throw new KeyNotFoundException(
					$"Template '{templateName}' is not registered. Available: {string.Join(", ", TemplateNames.OrderBy(n => n, StringComparer.OrdinalIgnoreCase))}.");

		var context = new TemplateContext
		{
			TemplateLoader = new EmbeddedTemplateLoader(_sources)
		};

		context.PushGlobal(_globalMembers);
		context.PushGlobal(BuildScriptObject(model));

		try
		{
			var rendered = template.Render(context);
			return TemplateOutput.Normalize(rendered);
		}
		catch (ScriptRuntimeException exception)
		{
			throw new InvalidOperationException(
					$"Template '{templateName}' failed to render: {exception.Message}", exception);
		}
	}

	// ─── Script model exposed to templates ─────────────────────────────

	private static ScriptObject BuildScriptObject(TemplateModel model)
	{
		var root = new ScriptObject();
		var domain = model.Domain;

		root.Add("domain", BuildDomainObject(domain));
		root.Add("classes", BuildClassObjects(domain, ClassesOf(model)));
		root.Add("cls", model.Class is null ? null : BuildClassObject(domain, model.Class));
		root.Add("enums", BuildEnumObjects(EnumsOf(model)));
		root.Add("type_aliases", BuildTypeAliasObjects(model));

		root.Add("unit", model.Unit);
		root.Add("fragment", model.Fragment);
		root.Add("is_whole_domain_file", model.Class is null);
		root.Add("domain_scoped", model.DomainScoped);
		root.Add("enum_scoped", model.EnumScoped);
		root.Add("usings", model.Usings.ToList());
		root.Add("file_header", model.FileHeader);

		var context = model.Context;
		root.Add("generate_comments", context.GenerateComments);
		root.Add("use_nullable", context.UseNullableAnnotations);
		root.Add("generate_relations", context.GenerateRelations);
		root.Add("layout", context.Layout == OutputLayout.PerDomain ? "per_domain" : "per_class");
		root.Add("options", BuildOptionsObject(context));

		return root;
	}

	private static IReadOnlyList<ClassDescription> ClassesOf(TemplateModel model) =>
			model.Classes ?? model.Domain.Classes;

	private static IReadOnlyList<EnumDescription> EnumsOf(TemplateModel model) =>
			model.Enums ?? model.Domain.Enums;

	private static ScriptObject BuildDomainObject(Domain domain)
	{
		var obj = new ScriptObject();
		obj.Add("name", domain.Name);
		obj.Add("namespace", domain.Namespace);
		obj.Add("description", domain.Description ?? string.Empty);
		obj.Add("has_description", !string.IsNullOrWhiteSpace(domain.Description));
		return obj;
	}

	private static List<ScriptObject> BuildClassObjects(Domain domain, IEnumerable<ClassDescription> classes) =>
			classes.Select(cls => BuildClassObject(domain, cls)).ToList();

	private static ScriptObject BuildClassObject(Domain domain, ClassDescription cls)
	{
		var key = ResolveKey(domain, cls);
		var keyType = key is null
				? domain.Types.Resolve("guid")
				: domain.ResolveType(key.Type);

		var obj = new ScriptObject();
		obj.Add("name", cls.Name);
		obj.Add("description", cls.Description ?? string.Empty);
		obj.Add("has_description", !string.IsNullOrWhiteSpace(cls.Description));
		obj.Add("is_abstract", cls.IsAbstract);
		obj.Add("is_owned", cls.IsOwned);
		obj.Add("base_class_name", cls.BaseClassName ?? string.Empty);
		obj.Add("has_base_class", !string.IsNullOrWhiteSpace(cls.BaseClassName));
		obj.Add("properties", cls.Properties.Select(prop => BuildPropertyObject(domain, prop)).ToList());
		obj.Add("mutable_properties", cls.Properties.Where(prop => !prop.IsComputed).Select(prop => BuildPropertyObject(domain, prop)).ToList());
		obj.Add("relations", cls.Relations.Select(rel => BuildRelationObject(rel)).ToList());
		obj.Add("key_name", key?.Name ?? "Id");
		obj.Add("key_type", keyType.CSharpName);
		obj.Add("key_type_script", keyType.TypeScriptName);

		// Names the unit templates build code under; the domain namespace comes from the domain.
		obj.Add("dto_name", cls.Name + "Dto");
		obj.Add("mapping_name", cls.Name + "Mapping");
		obj.Add("service_name", cls.Name + "Service");
		obj.Add("service_interface_name", "I" + cls.Name + "Service");
		obj.Add("repository_name", cls.Name + "Repository");
		obj.Add("repository_interface_name", "I" + cls.Name + "Repository");

		return obj;
	}

	/// <summary>
	/// The key of a class, taken from the class itself or from the nearest base class of the same
	/// domain: an entity that inherits its identifier from "AuditedEntity" still gets a key name
	/// and a key type in its service and repository.
	/// </summary>
	private static PropertyDescription? ResolveKey(Domain domain, ClassDescription cls)
	{
		var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		for (var current = cls; current is not null && seen.Add(current.Name);
				current = current.BaseClassName is null ? null : domain.FindClass(current.BaseClassName))
		{
			var key = current.Properties.FirstOrDefault(prop => prop.IsKey);
			if (key is not null)
				return key;
		}

		return null;
	}

	private static ScriptObject BuildPropertyObject(Domain domain, PropertyDescription prop)
	{
		var obj = new ScriptObject();
		var type = domain.ResolveType(prop.Type);
		var owned = domain.FindOwnedClass(prop.Type);
		var hasDefault = !string.IsNullOrWhiteSpace(prop.DefaultValue);
		var reference = IsReferenceType(type);
		var scriptType = owned is null ? ScriptTypeOf(domain, prop.Type) : owned.Name + "Dto";

		obj.Add("name", prop.Name);
		obj.Add("type_name", prop.Type);
		obj.Add("is_collection", prop.IsCollection);
		obj.Add("is_required", prop.IsRequired);
		obj.Add("is_optional", !prop.IsRequired);
		obj.Add("is_key", prop.IsKey);
		obj.Add("is_computed", prop.IsComputed);
		obj.Add("is_mutable", !prop.IsComputed);
		obj.Add("is_state", prop.IsState);
		obj.Add("is_owned", owned is not null);
		obj.Add("is_json", prop.IsJson);
		obj.Add("owned_class_name", owned?.Name ?? string.Empty);
		obj.Add("owned_dto_name", owned is null ? string.Empty : owned.Name + "Dto");
		// The owned types this property reaches, listed from the property down through the owned
		// types those owned types hold themselves. Nothing to map when the property is no owned type.
		obj.Add("owned_steps", owned is null
				? new List<ScriptObject>()
				: BuildOwnedSteps(
						domain,
						prop,
						owned,
						ScriptHelpers.ToCamelCase(prop.Name),
						parentVariable: string.Empty,
						new HashSet<string>(StringComparer.OrdinalIgnoreCase)));
		obj.Add("is_reference", reference);
		obj.Add("needs_required", prop.IsRequired && !prop.IsComputed && !prop.IsCollection && reference && !hasDefault);
		obj.Add("needs_null_initializer", prop.IsRequired && prop.IsComputed && !prop.IsCollection && reference && !hasDefault);
		obj.Add("description", prop.Description ?? string.Empty);
		obj.Add("has_description", !string.IsNullOrWhiteSpace(prop.Description));
		obj.Add("default_value", prop.DefaultValue ?? string.Empty);
		obj.Add("has_default_value", hasDefault);
		obj.Add("type", BuildTypeObject(type));
		// The name a transfer object writes for this property: a plain type keeps its own name,
		// an owned type travels as the interface generated for it.
		obj.Add("dto_type", owned is null ? type.CSharpName : owned.Name + "Dto");
		obj.Add("script_type", scriptType);
		obj.Add("script_type_full", prop.IsCollection ? scriptType + "[]" : scriptType);
		return obj;
	}

	/// <summary>
	/// The owned types one property reaches, written in the order a store has to build them: the
	/// owned type of the property first, then the owned types that type holds, each of them hung on
	/// the builder of the type that holds it. A step carries the name of the builder it needs and the
	/// name of the builder it hangs on, so a mapping template writes one statement per owned type and
	/// never repeats a name. A nested owned type is never its own JSON column: only the owned type the
	/// owner reaches directly is stored as one JSON value.
	/// </summary>
	private static List<ScriptObject> BuildOwnedSteps(
			Domain domain,
			PropertyDescription prop,
			ClassDescription owned,
			string variable,
			string parentVariable,
			HashSet<string> chain)
	{
		var step = new ScriptObject();
		step.Add("member", prop.Name);
		step.Add("class_name", owned.Name);
		step.Add("variable", variable);
		step.Add("parent_variable", parentVariable);
		step.Add("is_root", parentVariable.Length == 0);
		step.Add("is_collection", prop.IsCollection);
		step.Add("is_json_column", parentVariable.Length == 0 && prop.IsJson);
		step.Add("properties", owned.Properties
				.Where(nested => domain.FindOwnedClass(nested.Type) is null)
				.Select(nested => BuildPropertyObject(domain, nested))
				.ToList());

		var steps = new List<ScriptObject> { step };

		chain.Add(owned.Name);
		foreach (var nested in owned.Properties)
		{
			if (domain.FindOwnedClass(nested.Type) is not { } held || chain.Contains(held.Name))
				continue;

			steps.AddRange(BuildOwnedSteps(domain, nested, held, variable + ScriptHelpers.ToPascalCase(nested.Name), variable, chain));
		}

		chain.Remove(owned.Name);

		return steps;
	}

	private static ScriptObject BuildRelationObject(RelationDescription rel)
	{
		var obj = new ScriptObject();
		obj.Add("name", rel.Name);
		obj.Add("target_class", rel.TargetClass);
		obj.Add("target_dto_name", rel.TargetClass + "Dto");
		obj.Add("script_type", rel.TargetClass + "Dto");
		obj.Add("script_type_full", rel.IsCollection ? rel.TargetClass + "Dto[]" : rel.TargetClass + "Dto");
		obj.Add("is_collection", rel.IsCollection);
		obj.Add("is_required", rel.IsRequired);
		obj.Add("is_optional", !rel.IsRequired);
		obj.Add("needs_null_initializer", rel.IsRequired && !rel.IsCollection);
		obj.Add("backref_name", rel.BackrefName ?? string.Empty);
		obj.Add("description", rel.Description ?? string.Empty);
		obj.Add("has_description", !string.IsNullOrWhiteSpace(rel.Description));
		return obj;
	}

	private static List<ScriptObject> BuildEnumObjects(IEnumerable<EnumDescription> enums) =>
			enums.Select(BuildEnumObject).ToList();

	/// <summary>
	/// What a template sees of one enum: its members with the number each is written with, the
	/// moves a state allows, and the member a state starts in. Templates spell these out the same
	/// way in C# and in TypeScript, so both languages count the members the same way.
	/// </summary>
	private static ScriptObject BuildEnumObject(EnumDescription enm)
	{
		var obj = new ScriptObject();
		var initial = enm.InitialMember;

		obj.Add("name", enm.Name);
		obj.Add("kind", enm.IsState ? "state" : "enum");
		obj.Add("is_state", enm.IsState);
		obj.Add("is_enum", !enm.IsState);
		obj.Add("description", enm.Description ?? string.Empty);
		obj.Add("has_description", !string.IsNullOrWhiteSpace(enm.Description));
		obj.Add("members", enm.Members.Select((member, index) => BuildEnumMemberObject(enm, member, index)).ToList());
		obj.Add("member_count", enm.Members.Count);
		obj.Add("transitions", enm.Transitions.Select(transition => BuildTransitionObject(enm, transition)).ToList());
		obj.Add("has_transitions", enm.Transitions.Count > 0);
		obj.Add("initial", initial?.Name ?? string.Empty);
		obj.Add("has_initial", initial is not null);

		// Name of the companion a state gets for its rules; the enum name stays the type name.
		obj.Add("rules_name", enm.Name + "Transitions");
		return obj;
	}

	private static ScriptObject BuildEnumMemberObject(EnumDescription enm, EnumMemberDescription member, int index)
	{
		var obj = new ScriptObject();
		obj.Add("name", member.Name);
		obj.Add("value", enm.ValueAt(index));
		obj.Add("has_explicit_value", member.Value is not null);
		obj.Add("description", member.Description ?? string.Empty);
		obj.Add("has_description", !string.IsNullOrWhiteSpace(member.Description));
		return obj;
	}

	private static ScriptObject BuildTransitionObject(EnumDescription enm, StateTransition transition)
	{
		var obj = new ScriptObject();
		obj.Add("from", DeclaredMemberName(enm, transition.From));
		obj.Add("to", transition.To.Select(target => DeclaredMemberName(enm, target)).ToList());
		obj.Add("target_count", transition.To.Count);
		obj.Add("is_final", transition.To.Count == 0);
		obj.Add("description", transition.Description ?? string.Empty);
		obj.Add("has_description", !string.IsNullOrWhiteSpace(transition.Description));
		return obj;
	}

	/// <summary>
	/// Spelling of a member as the enum declares it, so that a description written in another case
	/// still generates code that names the member correctly.
	/// </summary>
	private static string DeclaredMemberName(EnumDescription enm, string name) =>
			enm.FindMember(name) is { } member ? member.Name : name;

	private static ScriptObject BuildTypeObject(DataType type)
	{
		var obj = new ScriptObject();
		obj.Add("name", type.Name);
		obj.Add("kind", type.Kind.ToString().ToLowerInvariant());
		obj.Add("csharp", type.CSharpName);
		obj.Add("typescript", type.TypeScriptName);
		obj.Add("sql", type.SqlName);
		obj.Add("max_length", type.MaxLength ?? 0);
		obj.Add("precision", type.Precision ?? 0);
		obj.Add("scale", type.Scale ?? 0);
		obj.Add("is_numeric", type.IsNumeric);
		obj.Add("is_enum", type.IsEnum);
		obj.Add("is_owned", type.IsOwned);
		obj.Add("has_length_constraint", type.HasLengthConstraint);
		obj.Add("needs_alias", NeedsAlias(type));
		obj.Add("description", type.Description ?? string.Empty);
		return obj;
	}

	/// <summary>
	/// A type earns a name of its own in the generated file when it carries a constraint the
	/// target language cannot express inline: a maximum length, or a precision and scale.
	/// </summary>
	private static bool NeedsAlias(DataType type) => type.HasLengthConstraint || type.Precision is not null;

	/// <summary>Whether C# has to see this type as a reference type that deserves a null strategy.</summary>
	private static bool IsReferenceType(DataType type) =>
			type.Kind is TypeKind.String or TypeKind.Text or TypeKind.Binary or TypeKind.Owned;

	/// <summary>
	/// The name a script language writes for a semantic type: its own name when it carries a
	/// constraint TypeScript has to spell out, otherwise the plain script name of the type.
	/// </summary>
	private static string ScriptTypeOf(Domain domain, string typeName)
	{
		var type = domain.ResolveType(typeName);
		return NeedsAlias(type) ? ScriptHelpers.ToPascalCase(type.Name) : type.TypeScriptName;
	}

	private static List<ScriptObject> BuildTypeAliasObjects(TemplateModel model) =>
			model.TypeAliases
					.Select(type =>
					{
						var obj = new ScriptObject();
						obj.Add("name", type.Name);
						obj.Add("kind", type.Kind.ToString().ToLowerInvariant());
						obj.Add("csharp", type.CSharpName);
						obj.Add("typescript", type.TypeScriptName);
						obj.Add("sql", type.SqlName);
						obj.Add("max_length", type.MaxLength ?? 0);
						obj.Add("precision", type.Precision ?? 0);
						obj.Add("scale", type.Scale ?? 0);
						obj.Add("description", type.Description ?? string.Empty);
						return obj;
					})
					.ToList();

	private static ScriptObject BuildOptionsObject(GenerationContext context)
	{
		var obj = new ScriptObject();
		foreach (var (key, value) in context.Options)
			obj.Add(key, value);

		return obj;
	}

	// ─── Template loading ──────────────────────────────────────────────

	private void LoadEmbeddedTemplates()
	{
		var assembly = typeof(ScribanTemplateEngine).Assembly;

		foreach (var resourceName in assembly.GetManifestResourceNames()
				.Where(name => name.EndsWith(".scriban", StringComparison.OrdinalIgnoreCase)))
		{
			// "ModelMint.Templates.Templates.CSharp.Entity.scriban" -> "CSharp/Entity"
			var templateName = resourceName[ResourcePrefix.Length..].Replace(".scriban", "").Replace('.', '/');

			using var stream = assembly.GetManifestResourceStream(resourceName);
			if (stream is null)
				throw new InvalidOperationException($"Embedded template '{resourceName}' could not be opened.");

			var source = new StreamReader(stream).ReadToEnd();
			var template = Template.Parse(source);

			if (template is null || template.HasErrors)
			{
				throw new InvalidOperationException(
						$"Embedded template '{templateName}' does not parse:\n"
						+ string.Join("\n", template?.Messages ?? []));
			}

			_sources[templateName] = source;
			_templates[templateName] = template;
		}
	}

	private sealed class EmbeddedTemplateLoader : ITemplateLoader
	{
		private readonly Dictionary<string, string> _sources;

		public EmbeddedTemplateLoader(Dictionary<string, string> sources) => _sources = sources;

		public string GetPath(TemplateContext context, SourceSpan callerSpan, string templatePath) => templatePath;

		public string? Load(TemplateContext context, SourceSpan callerSpan, string templatePath)
		{
			if (!_sources.TryGetValue(templatePath, out var source))
			{
				throw new InvalidOperationException(
						$"Template '{templatePath}' included from another template is not registered. "
						+ $"Available: {string.Join(", ", _sources.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase))}.");
			}

			return source;
		}

		public ValueTask<string?> LoadAsync(TemplateContext context, SourceSpan callerSpan, string templatePath) =>
				new(Load(context, callerSpan, templatePath));
	}

	// Scriban exposes public static methods of a type as template functions; the renamer gives them
	// the snake_case spelling templates use.
	private static readonly Dictionary<string, string> HelperNames =
			new(StringComparer.Ordinal)
			{
				[nameof(ScriptHelpers.ToCamelCase)] = "to_camel_case",
				[nameof(ScriptHelpers.ToPascalCase)] = "to_pascal_case",
				[nameof(ScriptHelpers.Pluralize)] = "pluralize",
				[nameof(ScriptHelpers.Singularize)] = "singularize"
			};

	private void RegisterGlobalFunctions() =>
			_globalMembers.Import(
					typeof(ScriptHelpers),
					member => HelperNames.ContainsKey(member.Name),
					member => HelperNames.TryGetValue(member.Name, out var templateName) ? templateName : member.Name);
}

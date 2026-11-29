using ModelMint.Core;
using Scriban;
using Scriban.Parsing;
using Scriban.Runtime;

namespace ModelMint.Templates;

/// <summary>
/// Scriban-backed implementation of <see cref="ITemplateEngine"/>.
/// Loads .scriban templates from embedded resources.
/// </summary>
public sealed class ScribanTemplateEngine : ITemplateEngine
{
	private readonly Dictionary<string, Template> _templates = new(StringComparer.OrdinalIgnoreCase);
	private readonly ScriptObject _globalMembers;

	public ScribanTemplateEngine()
	{
		_globalMembers = new ScriptObject();
		RegisterGlobalFunctions();
		LoadEmbeddedTemplates();
	}

	/// <inheritdoc />
	public string Render(string templateName, IModelDescriptor model, GenerationContext context)
	{
		if (!_templates.TryGetValue(templateName, out var template))
			throw new KeyNotFoundException($"Template '{templateName}' is not registered. Available: {string.Join(", ", _templates.Keys)}");

		return RenderTemplate(template, model, context);
	}

	/// <inheritdoc />
	public string RenderRaw(string templateContent, IModelDescriptor model, GenerationContext context)
	{
		var template = Template.Parse(templateContent);
		if (template is null)
			throw new InvalidOperationException("Failed to parse template.");

		return RenderTemplate(template, model, context);
	}

	/// <inheritdoc />
	public IReadOnlyCollection<string> GetTemplateNames() => _templates.Keys;

	// ─── Private helpers ───────────────────────────────────────────────

	private string RenderTemplate(Template template, IModelDescriptor model, GenerationContext context)
	{
		var scriptObject = BuildScriptObject(model, context);

		var templateContext = new TemplateContext();
		templateContext.PushGlobal(_globalMembers);
		templateContext.PushGlobal(scriptObject);

		var result = template.Render(templateContext);

		if (template.HasErrors)
			throw new InvalidOperationException(
					$"Template rendering failed:\n{string.Join("\n", template.Messages.Where(m => m.Type == ParserMessageType.Error))}");

		return result;
	}

	private void LoadEmbeddedTemplates()
	{
		var assembly = typeof(ScribanTemplateEngine).Assembly;
		var resourceNames = assembly.GetManifestResourceNames()
				.Where(n => n.EndsWith(".scriban", StringComparison.OrdinalIgnoreCase));

		foreach (var resourceName in resourceNames)
		{
			// Convert "ModelMint.Templates.Templates.Entity.Entity.scriban" → "Entity/Entity"
			var templateName = resourceName
					.Replace("ModelMint.Templates.Templates.", "")
					.Replace(".scriban", "")
					.Replace('.', '/');

			using var stream = assembly.GetManifestResourceStream(resourceName);
			if (stream is null) continue;

			using var reader = new StreamReader(stream);
			var content = reader.ReadToEnd();
			var template = Template.Parse(content);

			if (template is null)
				throw new InvalidOperationException($"Failed to parse embedded template '{templateName}'.");

			_templates[templateName] = template;
		}
	}

	private ScriptObject BuildScriptObject(IModelDescriptor model, GenerationContext context)
	{
		var obj = new ScriptObject();

		// Model
		obj.Add("name", model.Name);
		obj.Add("namespace", model.Namespace);
		obj.Add("is_abstract", model.IsAbstract);
		obj.Add("base_type", model.BaseTypeName);
		obj.Add("properties", model.Properties.Select(ToPropertyObject).ToList());
		obj.Add("relations", model.Relations.Select(ToRelationObject).ToList());
		obj.Add("metadata", model.Metadata);

		// Context
		obj.Add("root_namespace", context.RootNamespace);
		obj.Add("generate_xml_docs", context.GenerateXmlDocs);
		obj.Add("use_nullable", context.UseNullableReferenceTypes);
		obj.Add("file_header", context.FileHeader);
		obj.Add("options", context.Options);

		return obj;
	}

	private static ScriptObject ToPropertyObject(IPropertyDescriptor p)
	{
		var obj = new ScriptObject();
		obj.Add("name", p.Name);
		obj.Add("type_name", p.TypeName);
		obj.Add("is_nullable", p.IsNullable);
		obj.Add("is_primary_key", p.IsPrimaryKey);
		obj.Add("is_foreign_key", p.IsForeignKey);
		obj.Add("max_length", p.MaxLength);
		obj.Add("default_value", p.DefaultValue);
		obj.Add("is_read_only", p.IsReadOnly);
		obj.Add("is_computed", p.IsComputed);
		return obj;
	}

	private static ScriptObject ToRelationObject(IRelationDescriptor r)
	{
		var obj = new ScriptObject();
		obj.Add("name", r.Name);
		obj.Add("target_type", r.TargetTypeName);
		obj.Add("is_collection", r.IsCollection);
		obj.Add("is_required", r.IsRequired);
		obj.Add("is_inverse", r.IsInverse);
		obj.Add("foreign_key", r.ForeignKeyName);
		return obj;
	}

	private void RegisterGlobalFunctions()
	{
		_globalMembers.Add("to_camel_case", (string s) =>
				string.IsNullOrEmpty(s) ? s : char.ToLowerInvariant(s[0]) + s[1..]);

		_globalMembers.Add("to_pascal_case", (string s) =>
				string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s[1..]);

		_globalMembers.Add("pluralize", (string s) =>
				s.EndsWith("y", StringComparison.OrdinalIgnoreCase)
						? s[..^1] + "ies"
						: s + "s");

		_globalMembers.Add("singularize", (string s) =>
				s.EndsWith("ies", StringComparison.OrdinalIgnoreCase)
						? s[..^3] + "y"
						: s.EndsWith("s", StringComparison.OrdinalIgnoreCase)
								? s[..^1]
								: s);
	}
}

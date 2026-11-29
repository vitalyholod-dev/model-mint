namespace ModelMint.Core.Generation;

/// <summary>
/// Switches a code generator obeys. The domain owns names and types; the context owns layout
/// and comment style.
/// </summary>
public sealed class GenerationContext
{
	/// <summary>Render comments on classes, properties and relations (XML docs in C#, JSDoc in TypeScript).</summary>
	public bool GenerateComments { get; init; } = true;

	/// <summary>Mark optional members as nullable: "string?" in C#, "name?: string" in TypeScript.</summary>
	public bool UseNullableAnnotations { get; init; } = true;

	/// <summary>One file per class, or one file per unit for the whole domain.</summary>
	public OutputLayout Layout { get; init; } = OutputLayout.PerClass;

	/// <summary>Render relation navigations on entities.</summary>
	public bool GenerateRelations { get; init; } = true;

	/// <summary>
	/// Header written at the top of every file. Null lets each language pick its own
	/// ("// &lt;auto-generated /&gt;" for C#, "// Auto-generated ..." for TypeScript).
	/// </summary>
	public string? FileHeader { get; init; }

	/// <summary>Escape hatch for template authors; passed to templates as "options".</summary>
	public IReadOnlyDictionary<string, object?> Options { get; init; } = new Dictionary<string, object?>();

	public static GenerationContext Create() => new();

	public GenerationContext WithLayout(OutputLayout layout) => CopyWith(layout: layout);

	public GenerationContext WithComments(bool enabled) => CopyWith(comments: enabled);

	public GenerationContext WithNullableAnnotations(bool enabled) => CopyWith(nullable: enabled);

	public override string ToString() => $"{Layout}, comments: {GenerateComments}, nullable: {UseNullableAnnotations}";

	private GenerationContext CopyWith(
			OutputLayout? layout = null,
			bool? comments = null,
			bool? nullable = null) =>
			new()
			{
				GenerateComments = comments ?? GenerateComments,
				UseNullableAnnotations = nullable ?? UseNullableAnnotations,
				Layout = layout ?? Layout,
				GenerateRelations = GenerateRelations,
				FileHeader = FileHeader,
				Options = Options
			};
}

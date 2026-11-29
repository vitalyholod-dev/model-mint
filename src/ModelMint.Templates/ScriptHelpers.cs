namespace ModelMint.Templates;

/// <summary>
/// Text helpers a template can call: <c>to_camel_case(name)</c>, <c>to_pascal_case(name)</c>,
/// <c>pluralize(name)</c> and <c>singularize(name)</c>. Scriban calls public static methods of a
/// type, so they live here rather than as delegates.
/// </summary>
internal static class ScriptHelpers
{
	public static string ToCamelCase(string value) =>
			string.IsNullOrEmpty(value) ? value : char.ToLowerInvariant(value[0]) + value[1..];

	public static string ToPascalCase(string value) =>
			string.IsNullOrEmpty(value) ? value : char.ToUpperInvariant(value[0]) + value[1..];

	public static string Pluralize(string value) =>
			value.EndsWith("y", StringComparison.OrdinalIgnoreCase) ? value[..^1] + "ies" : value + "s";

	public static string Singularize(string value) =>
			value.EndsWith("ies", StringComparison.OrdinalIgnoreCase)
					? value[..^3] + "y"
					: value.EndsWith("s", StringComparison.OrdinalIgnoreCase) ? value[..^1] : value;
}

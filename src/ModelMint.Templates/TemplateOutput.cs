using System.Text;

namespace ModelMint.Templates;

/// <summary>
/// Whitespace cleanup applied to rendered templates. Block directives leave blank lines behind;
/// the renderer keeps one blank line between members and none right after "{" or before "}".
/// </summary>
public static class TemplateOutput
{
	/// <summary>Normalize line endings, collapse blank-line runs, and end with a single newline.</summary>
	public static string Normalize(string rendered)
	{
		if (string.IsNullOrEmpty(rendered))
			return string.Empty;

		var lines = rendered.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
		var result = new List<string>(lines.Length);

		foreach (var raw in lines)
		{
			var line = raw.TrimEnd();

			if (line.Length == 0)
			{
				// No blank line at the start of a file, and never two in a row.
				if (result.Count == 0 || result[^1].Length == 0)
					continue;

				result.Add(string.Empty);
				continue;
			}

			var trimmedStart = line.TrimStart();

			// A closing brace goes straight after the last member.
			if (trimmedStart.StartsWith('}'))
			{
				while (result.Count > 0 && result[^1].Length == 0)
					result.RemoveAt(result.Count - 1);
			}
			// A blank line the block directives left where none belongs.
			else if (result.Count > 1 && result[^1].Length == 0 && SuppressesBlankLine(result[^2], trimmedStart))
			{
				result.RemoveAt(result.Count - 1);
			}

			result.Add(line);
		}

		while (result.Count > 0 && result[^1].Length == 0)
			result.RemoveAt(result.Count - 1);

		if (result.Count == 0)
			return string.Empty;

		var builder = new StringBuilder();
		foreach (var line in result)
			builder.Append(line).Append('\n');

		return builder.ToString();
	}

	/// <summary>
	/// Places where a blank line is noise rather than structure: right after an opening brace,
	/// between two consecutive using/import lines, and between a documentation comment and the
	/// declaration it documents.
	/// </summary>
	private static bool SuppressesBlankLine(string previous, string current)
	{
		var previousTrimmed = previous.TrimStart();
		var currentTrimmed = current.TrimStart();

		if (previousTrimmed.EndsWith("{", StringComparison.Ordinal))
			return true;

		if (!IsCommentStart(currentTrimmed)
				&& (previousTrimmed.EndsWith("</summary>", StringComparison.Ordinal)
						|| previousTrimmed.EndsWith("*/", StringComparison.Ordinal)
						|| previousTrimmed.EndsWith("-->", StringComparison.Ordinal)))
			return true;

		return IsImportLine(previousTrimmed) && IsImportLine(currentTrimmed);
	}

	private static bool IsCommentStart(string line) =>
			line.StartsWith("///", StringComparison.Ordinal)
			|| line.StartsWith("/*", StringComparison.Ordinal)
			|| line.StartsWith("<!--", StringComparison.Ordinal);

	private static bool IsImportLine(string line) =>
			line.StartsWith("using ", StringComparison.Ordinal)
			|| line.StartsWith("import ", StringComparison.Ordinal)
			|| line.StartsWith("#nullable ", StringComparison.Ordinal);
}

using ModelMint.Core.Generation;

namespace ModelMint.Cli;

/// <summary>The text a caller sees when asking for help or when the arguments do not fit.</summary>
public static class CliUsage
{
	public const string Text = """
		modelmint validate <domain-file>
		modelmint generate <domain-file> <output-directory> [options]

		Commands:
		  validate   load a domain file and report what the domain rules say about it
		  generate   load a domain file and write generated files into a directory

		Options:
		  --layout per-class|per-domain   one file per class (default) or one file per layer
		                                  for the whole domain
		  --languages csharp,typescript   which languages to write; the default is both
		  --no-comments                   leave comments out of the generated files
		  --no-nullable                   leave "#nullable enable" and "?" annotations out
		  --no-relations                  leave navigation properties and relation DTO
		                                  references out
		  --header <text>                 header line for every file; --header "" writes none
		  -h, --help                      show this text

		Exit codes: 0 ok, 1 the arguments do not describe a command, 2 the domain breaks rules
		that carry the error severity, 3 the domain file could not be read.
		""";

	/// <summary>Layout names in words, for the lines the runner writes.</summary>
	public static string Describe(OutputLayout layout) => layout switch
	{
		OutputLayout.PerClass => "one file per class",
		OutputLayout.PerDomain => "one file per layer for the whole domain",
		_ => layout.ToString()
	};
}

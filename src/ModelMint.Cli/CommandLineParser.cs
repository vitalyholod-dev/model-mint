using ModelMint.Core.Generation;

namespace ModelMint.Cli;

/// <summary>
/// Turns command line arguments into a <see cref="CliRequest"/>. Parsing never throws: a missing
/// argument or an option nobody knows comes back as a one line reason, which the runner prints
/// above the usage text.
/// </summary>
public static class CommandLineParser
{
	/// <summary>
	/// The parsed request, or null together with the reason the arguments do not describe one.
	/// No arguments at all is not an error: it asks for the usage text.
	/// </summary>
	public static bool TryParse(IReadOnlyList<string> args, out CliRequest? request, out string? error)
	{
		ArgumentNullException.ThrowIfNull(args);

		request = null;
		error = null;

		if (args.Count == 0 || args[0] is "-h" or "--help" or "help")
		{
			request = new CliRequest { Command = CliCommand.Help };
			return true;
		}

		var command = args[0].ToLowerInvariant();
		if (command is not ("validate" or "generate"))
		{
			error = $"Unknown command '{args[0]}'; expected 'validate', 'generate' or 'help'.";
			return false;
		}

		var layout = OutputLayout.PerClass;
		var comments = true;
		var nullable = true;
		var relations = true;
		var csharp = true;
		var typescript = true;
		string? header = null;
		var positional = new List<string>();

		for (var index = 1; index < args.Count; index++)
		{
			var argument = args[index];

			if (!argument.StartsWith('-'))
			{
				positional.Add(argument);
				continue;
			}

			switch (argument.ToLowerInvariant())
			{
				case "--layout":
				{
					if (!TryValue(args, ref index, out error))
						return false;

					if (!TryLayout(args[index], out var parsed))
					{
						error = $"Unknown layout '{args[index]}'; expected 'per-class' or 'per-domain'.";
						return false;
					}

					layout = parsed;
					break;
				}

				case "--languages":
				{
					if (!TryValue(args, ref index, out error))
						return false;

					if (!TryLanguages(args[index], out csharp, out typescript))
					{
						error = $"Unknown language '{args[index]}'; expected 'csharp', 'typescript' or both.";
						return false;
					}

					break;
				}

				case "--no-comments":
					comments = false;
					break;

				case "--no-nullable":
					nullable = false;
					break;

				case "--no-relations":
					relations = false;
					break;

				case "--header":
				{
					if (!TryValue(args, ref index, out error))
						return false;

					header = args[index];
					break;
				}

				default:
					error = $"Unknown option '{argument}'.";
					return false;
			}
		}

		if (command == "validate")
		{
			if (positional.Count != 1)
			{
				error = "'validate' needs one argument: the domain file.";
				return false;
			}

			request = new CliRequest { Command = CliCommand.Validate, DomainFile = positional[0] };
			return true;
		}

		if (positional.Count != 2)
		{
			error = "'generate' needs two arguments: the domain file and the output directory.";
			return false;
		}

		request = new CliRequest
		{
			Command = CliCommand.Generate,
			DomainFile = positional[0],
			OutputDirectory = positional[1],
			Context = new GenerationContext
			{
				Layout = layout,
				GenerateComments = comments,
				UseNullableAnnotations = nullable,
				GenerateRelations = relations,
				FileHeader = header
			},
			GenerateCSharp = csharp,
			GenerateTypeScript = typescript
		};

		return true;
	}

	/// <summary>Takes the argument after an option. The option stays where it was; index moves to the value.</summary>
	private static bool TryValue(IReadOnlyList<string> args, ref int index, out string? error)
	{
		if (index + 1 >= args.Count)
		{
			error = $"'{args[index]}' needs a value.";
			return false;
		}

		error = null;
		index++;
		return true;
	}

	/// <summary>Accepts both spellings, so the flag can be written without the hyphen too.</summary>
	private static bool TryLayout(string value, out OutputLayout layout)
	{
		var name = value.Replace("-", string.Empty).ToLowerInvariant();
		switch (name)
		{
			case "perclass":
				layout = OutputLayout.PerClass;
				return true;
			case "perdomain":
				layout = OutputLayout.PerDomain;
				return true;
			default:
				layout = OutputLayout.PerClass;
				return false;
		}
	}

	private static bool TryLanguages(string value, out bool csharp, out bool typescript)
	{
		csharp = false;
		typescript = false;

		var names = value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		if (names.Length == 0)
			return false;

		foreach (var name in names)
		{
			switch (name.ToLowerInvariant())
			{
				case "csharp":
					csharp = true;
					break;
				case "typescript":
					typescript = true;
					break;
				default:
					return false;
			}
		}

		return true;
	}
}

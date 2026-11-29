using ModelMint.Core.Domains;
using ModelMint.Core.Generation;
using ModelMint.Core.Loading;
using ModelMint.Core.Rules;
using ModelMint.Core.Types;
using ModelMint.Templates;

namespace ModelMint.Cli;

/// <summary>
/// Runs one command and writes what happened through the two writers it is given. Tests pass
/// their own writers and a temporary folder, so nothing about this class depends on a console.
/// </summary>
public static class CliRunner
{
	/// <summary>The command did what it was asked to do.</summary>
	public const int ExitOk = 0;

	/// <summary>The arguments do not describe a command.</summary>
	public const int ExitUsage = 1;

	/// <summary>The domain breaks rules that carry the error severity, so nothing was generated.</summary>
	public const int ExitValidation = 2;

	/// <summary>The domain file is missing, unreadable or malformed.</summary>
	public const int ExitLoadFailed = 3;

	public static int Run(IReadOnlyList<string> args, TextWriter output, TextWriter error)
	{
		ArgumentNullException.ThrowIfNull(args);
		ArgumentNullException.ThrowIfNull(output);
		ArgumentNullException.ThrowIfNull(error);

		if (!CommandLineParser.TryParse(args, out var request, out var parseError))
		{
			error.WriteLine(parseError);
			error.WriteLine();
			output.WriteLine(CliUsage.Text);
			return ExitUsage;
		}

		return request!.Command switch
		{
			CliCommand.Validate => Validate(request, output, error),
			CliCommand.Generate => Generate(request, output, error),
			_ => PrintUsage(output)
		};
	}

	private static int PrintUsage(TextWriter output)
	{
		output.WriteLine(CliUsage.Text);
		return ExitOk;
	}

	private static int Validate(CliRequest request, TextWriter output, TextWriter error)
	{
		if (!TryLoad(request, output, error, out var domain))
			return ExitLoadFailed;

		var violations = new DomainValidator().Validate(domain!);

		output.WriteLine($"Domain '{domain!.Name}': {domain.Classes.Count} classes, {domain.Types.KnownTypes.Count} data types{DescribeEnums(domain!)}.");

		if (violations.Count == 0)
		{
			output.WriteLine("No violations: the domain is valid.");
			return ExitOk;
		}

		foreach (var violation in violations)
			output.WriteLine("  " + violation);

		var errors = violations.Count(v => v.Severity == RuleSeverity.Error);
		output.WriteLine($"{errors} error(s), {violations.Count - errors} warning(s).");

		return errors > 0 ? ExitValidation : ExitOk;
	}

	/// <summary>
	/// The enums a domain declares, said only when it declares any; a reader of 'validate' also
	/// learns how many of them are states.
	/// </summary>
	private static string DescribeEnums(Domain domain)
	{
		if (domain.Enums.Count == 0)
			return "";

		var states = domain.States.Count;

		return states == 0
				? $", {domain.Enums.Count} enums"
				: $", {domain.Enums.Count} enums ({states} {(states == 1 ? "state" : "states")})";
	}

	private static int Generate(CliRequest request, TextWriter output, TextWriter error)
	{
		if (!TryLoad(request, output, error, out var domain))
			return ExitLoadFailed;

		var generators = new List<ICodeGenerator>();
		if (request.GenerateCSharp)
			generators.Add(new CSharpGenerator(new ScribanTemplateEngine()));
		if (request.GenerateTypeScript)
			generators.Add(new TypeScriptGenerator(new ScribanTemplateEngine()));

		List<GeneratedFile> files;
		try
		{
			files = generators.SelectMany(generator => generator.Generate(domain!, request.Context)).ToList();
		}
		catch (DomainValidationException exception)
		{
			error.WriteLine(exception.Message);
			return ExitValidation;
		}
		catch (UnknownTypeException exception)
		{
			// Reachable only when the caller switched the known-type rule off.
			error.WriteLine(exception.Message);
			return ExitValidation;
		}

		FileOutput.WriteToDisk(files, request.OutputDirectory);

		var directory = Path.GetFullPath(request.OutputDirectory);
		output.WriteLine($"Domain '{domain!.Name}' as {CliUsage.Describe(request.Context.Layout)} into {directory}:");
		foreach (var file in files)
			output.WriteLine($"  {file.RelativePath}");

		output.WriteLine($"{files.Count} files written.");
		return ExitOk;
	}

	private static bool TryLoad(CliRequest request, TextWriter output, TextWriter error, out Domain? domain)
	{
		try
		{
			domain = new DomainLoader().LoadFromFile(request.DomainFile);
			return true;
		}
		catch (DomainLoadException exception)
		{
			error.WriteLine(exception.Message);
			domain = null;
			return false;
		}
	}
}

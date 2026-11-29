using ModelMint.Core.Generation;

namespace ModelMint.Cli;

/// <summary>
/// What the arguments describe, after parsing. Defaults are the choices a caller did not ask to
/// change, so a request is always something a generator can act on.
/// </summary>
public enum CliCommand
{
	Help,
	Validate,
	Generate
}

/// <summary>A parsed command: which command, which file, and what the generators should obey.</summary>
public sealed class CliRequest
{
	public CliCommand Command { get; init; } = CliCommand.Help;

	/// <summary>The domain file the command reads.</summary>
	public string DomainFile { get; init; } = string.Empty;

	/// <summary>Where generated files are written. Empty for commands that write nothing.</summary>
	public string OutputDirectory { get; init; } = string.Empty;

	/// <summary>Layout, comments, nullable annotations, relations and header.</summary>
	public GenerationContext Context { get; init; } = GenerationContext.Create();

	public bool GenerateCSharp { get; init; } = true;

	public bool GenerateTypeScript { get; init; } = true;
}

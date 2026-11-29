namespace ModelMint.Cli;

/// <summary>Entry point: hands the arguments to the runner and its exit code to the process.</summary>
public static class Program
{
	public static int Main(string[] args) => CliRunner.Run(args, Console.Out, Console.Error);
}

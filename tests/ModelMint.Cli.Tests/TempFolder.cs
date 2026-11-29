namespace ModelMint.Cli.Tests;

/// <summary>
/// A folder under the system temp path that removes itself when the test is done. It carries an
/// 'generated' subfolder, so a test points the command line at it and reads the results back.
/// </summary>
internal sealed class TempFolder : IDisposable
{
	public TempFolder()
	{
		FullPath = Path.Combine(Path.GetTempPath(), "modelmint-cli-tests", Guid.NewGuid().ToString("N"));
		Output = Path.Combine(FullPath, "generated");

		Directory.CreateDirectory(Output);
	}

	/// <summary>Root of the folder: the domain file a test writes lives here.</summary>
	public string FullPath { get; }

	/// <summary>The directory a test hands to 'generate'.</summary>
	public string Output { get; }

	public string WriteFile(string name, string content)
	{
		var path = Path.Combine(FullPath, name);
		File.WriteAllText(path, content);
		return path;
	}

	/// <summary>Generated paths are written with forward slashes; this reads them on any system.</summary>
	public bool HasGenerated(string relativePath) => File.Exists(GeneratedPath(relativePath));

	public string ReadGenerated(string relativePath) => File.ReadAllText(GeneratedPath(relativePath));

	public string[] GeneratedEntries() => Directory.GetFileSystemEntries(Output);

	private string GeneratedPath(string relativePath) =>
			Path.Combine(Output, relativePath.Replace('/', Path.DirectorySeparatorChar));

	public void Dispose()
	{
		try
		{
			Directory.Delete(FullPath, recursive: true);
		}
		catch (IOException)
		{
			// The folder lives under the temp path; the system will take it eventually.
		}
		catch (UnauthorizedAccessException)
		{
			// Same here: a leftover folder is noise, not a failed test.
		}
	}
}

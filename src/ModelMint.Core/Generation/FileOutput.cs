using System.Text;

namespace ModelMint.Core.Generation;

/// <summary>Writes generated files to disk, creating the folders the paths ask for.</summary>
public static class FileOutput
{
	public static void WriteToDisk(IEnumerable<GeneratedFile> files, string outputDirectory)
	{
		ArgumentNullException.ThrowIfNull(files);
		if (string.IsNullOrWhiteSpace(outputDirectory))
			throw new ArgumentException("An output directory is required.", nameof(outputDirectory));

		foreach (var file in files)
		{
			var fullPath = System.IO.Path.Combine(outputDirectory, file.RelativePath.Replace('/', System.IO.Path.DirectorySeparatorChar));
			var directory = System.IO.Path.GetDirectoryName(fullPath);
			if (!string.IsNullOrEmpty(directory))
				Directory.CreateDirectory(directory);

			File.WriteAllText(fullPath, file.Content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		}
	}
}

namespace ModelMint.Core.Loading;

/// <summary>Thrown when a domain description cannot be read or does not match the expected shape.</summary>
public sealed class DomainLoadException : InvalidOperationException
{
	public DomainLoadException(string message, string? source = null, Exception? inner = null)
			: base(Describe(message, source), inner)
	{
		SourceFile = source;
	}

	/// <summary>File the description came from, when there was one.</summary>
	public string? SourceFile { get; }

	private static string Describe(string message, string? source) =>
			string.IsNullOrEmpty(source) ? message : $"{source}: {message}";
}

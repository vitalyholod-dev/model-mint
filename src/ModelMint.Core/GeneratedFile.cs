namespace ModelMint.Core;

/// <summary>
/// Represents a single generated source file.
/// </summary>
public sealed record GeneratedFile
{
	/// <summary>Relative file path (e.g. "Entities/Customer.cs").</summary>
	public required string RelativePath { get; init; }

	/// <summary>Full generated source code.</summary>
	public required string Content { get; init; }

	/// <summary>Which layer this file belongs to (Entity, Dto, Service, Repository).</summary>
	public required string Layer { get; init; }

	/// <summary>Source entity name this file was generated from.</summary>
	public required string SourceEntity { get; init; }
}

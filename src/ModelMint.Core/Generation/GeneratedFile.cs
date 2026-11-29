namespace ModelMint.Core.Generation;

/// <summary>One generated file, addressed by a slash-separated path relative to the output directory.</summary>
public sealed record GeneratedFile
{
	public required string RelativePath { get; init; }

	public required string Content { get; init; }

	/// <summary>Which piece of code the file holds: Entity, Dto, Mapping, Service, Repository, DtoInterface.</summary>
	public required string Unit { get; init; }

	/// <summary>Class the file describes, or the domain name for a whole-domain file.</summary>
	public required string Owner { get; init; }

	public required string Language { get; init; }

	public override string ToString() => $"{Unit} -> {RelativePath}";
}

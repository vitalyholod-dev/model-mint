using ModelMint.Core.Rules;
using ModelMint.Core.Types;

namespace ModelMint.Core.Domains;

/// <summary>
/// A bounded context: the namespace every generated type lives in, the classes that make it
/// up, the semantic types its properties are expressed with, and the rules its classes obey.
/// </summary>
public sealed class Domain
{
	public required string Name { get; init; }

	/// <summary>Namespace shared by all classes of the domain; classes carry no namespace of their own.</summary>
	public required string Namespace { get; init; }

	/// <summary>Comment for the domain; rendered as a file-level comment.</summary>
	public string? Description { get; init; }

	public IReadOnlyList<ClassDescription> Classes { get; init; } = [];

	/// <summary>
	/// Rules this domain adds or overrides. A rule whose name matches a default one replaces
	/// it, so a domain can tighten or replace a check without rewriting the others.
	/// </summary>
	public IReadOnlyList<IDomainRule> Rules { get; init; } = [];

	/// <summary>Names of rules switched off for this domain.</summary>
	public IReadOnlyList<string> DisabledRules { get; init; } = [];

	public TypeFactory Types { get; init; } = TypeFactory.CreateDefault();

	/// <summary>Returns a copy of the domain with additional rules appended.</summary>
	public Domain WithRules(params IDomainRule[] extraRules)
	{
		ArgumentNullException.ThrowIfNull(extraRules);
		if (extraRules.Any(rule => rule is null))
			throw new ArgumentException("A domain rule cannot be null.", nameof(extraRules));

		return CopyWith(rules: [.. Rules, .. extraRules]);
	}

	/// <summary>Returns a copy of the domain with one rule switched off by name.</summary>
	public Domain WithoutRule(string ruleName)
	{
		if (string.IsNullOrWhiteSpace(ruleName))
			throw new ArgumentException("A rule name is required.", nameof(ruleName));

		return CopyWith(disabled: [.. DisabledRules, ruleName]);
	}

	/// <summary>Looks up a class by name, ignoring case.</summary>
	public ClassDescription? FindClass(string name) =>
			Classes.FirstOrDefault(cls => string.Equals(cls.Name, name, StringComparison.OrdinalIgnoreCase));

	public override string ToString() => $"{Name} ({Namespace}, {Classes.Count} classes)";

	private Domain CopyWith(
			IReadOnlyList<IDomainRule>? rules = null,
			IReadOnlyList<string>? disabled = null) =>
			new()
			{
				Name = Name,
				Namespace = Namespace,
				Description = Description,
				Classes = Classes,
				Types = Types,
				Rules = rules ?? Rules,
				DisabledRules = disabled ?? DisabledRules
			};
}

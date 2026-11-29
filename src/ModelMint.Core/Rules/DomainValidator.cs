using ModelMint.Core.Domains;

namespace ModelMint.Core.Rules;

/// <summary>
/// Runs rules over a domain. The validator's own rule set is the default; a domain adds to
/// it with <see cref="Domain.Rules"/> (a rule with the same name replaces the default one)
/// and switches one off with <see cref="Domain.DisabledRules"/>.
/// </summary>
public sealed class DomainValidator
{
	private readonly IReadOnlyList<IDomainRule> _rules;

	public DomainValidator() : this(DomainRules.Default())
	{
	}

	public DomainValidator(IEnumerable<IDomainRule> rules)
	{
		ArgumentNullException.ThrowIfNull(rules);
		if (!rules.Any())
			throw new ArgumentException("A validator needs at least one rule.", nameof(rules));

		_rules = rules.ToList();
	}

	/// <summary>Rules that actually run for this domain: validator defaults plus domain overrides.</summary>
	public IReadOnlyList<IDomainRule> EffectiveRules(Domain domain)
	{
		ArgumentNullException.ThrowIfNull(domain);

		var effective = new List<IDomainRule>(_rules);
		foreach (var rule in domain.Rules)
		{
			var index = effective.FindIndex(r => string.Equals(r.Name, rule.Name, StringComparison.OrdinalIgnoreCase));
			if (index >= 0)
				effective[index] = rule;
			else
				effective.Add(rule);
		}

		if (domain.DisabledRules.Count > 0)
		{
			effective = effective
					.Where(rule => !domain.DisabledRules.Contains(rule.Name, StringComparer.OrdinalIgnoreCase))
					.ToList();
		}

		return effective;
	}

	/// <summary>Runs every effective rule; errors first, then the rest, ordered by path.</summary>
	public IReadOnlyList<DomainViolation> Validate(Domain domain)
	{
		var violations = EffectiveRules(domain)
				.SelectMany(rule => rule.Validate(domain))
				.ToList();

		violations.Sort((left, right) =>
		{
			var bySeverity = SeverityRank(left.Severity).CompareTo(SeverityRank(right.Severity));
			return bySeverity != 0 ? bySeverity : string.Compare(left.Path, right.Path, StringComparison.Ordinal);
		});

		return violations;
	}

	/// <exception cref="DomainValidationException">At least one rule reported an error.</exception>
	public void ValidateOrThrow(Domain domain)
	{
		var violations = Validate(domain);
		if (violations.Any(v => v.Severity == RuleSeverity.Error))
			throw new DomainValidationException(domain, violations);
	}

	private static int SeverityRank(RuleSeverity severity) => severity switch
	{
		RuleSeverity.Error => 0,
		RuleSeverity.Warning => 1,
		_ => 2
	};
}

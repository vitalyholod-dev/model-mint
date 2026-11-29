using ModelMint.Core.Domains;

namespace ModelMint.Core.Rules;

/// <summary>Thrown when a domain breaks one or more rules that carry the error severity.</summary>
public sealed class DomainValidationException : InvalidOperationException
{
	public DomainValidationException(Domain domain, IReadOnlyList<DomainViolation> violations)
			: base(FormatMessage(domain, violations))
	{
		DomainName = domain.Name;
		Violations = violations;
	}

	public string DomainName { get; }

	public IReadOnlyList<DomainViolation> Violations { get; }

	public IReadOnlyList<DomainViolation> Errors =>
			Violations.Where(v => v.Severity == RuleSeverity.Error).ToList();

	private static string FormatMessage(Domain domain, IReadOnlyList<DomainViolation> violations)
	{
		var lines = new List<string> { $"Domain '{domain.Name}' failed validation:" };
		lines.AddRange(violations
				.Where(v => v.Severity == RuleSeverity.Error)
				.Select(v => "  error   " + v));
		lines.AddRange(violations
				.Where(v => v.Severity != RuleSeverity.Error)
				.Select(v => "  warning " + v));

		return string.Join(Environment.NewLine, lines);
	}
}

namespace ModelMint.Core.Rules;

/// <summary>How a violated rule is reported: errors block generation, warnings do not.</summary>
public enum RuleSeverity
{
	Info,
	Warning,
	Error
}

/// <summary>One problem found by one rule at one place in a domain.</summary>
public sealed record DomainViolation(string RuleName, RuleSeverity Severity, string Path, string Message)
{
	public override string ToString() => $"{Severity} {RuleName} at {Path}: {Message}";
}

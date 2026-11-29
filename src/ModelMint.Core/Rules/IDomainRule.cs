using ModelMint.Core.Domains;

namespace ModelMint.Core.Rules;

/// <summary>
/// A check the classes of a domain must satisfy. Rules only read the domain, so one
/// instance can be shared by many domains and by many validations.
/// </summary>
public interface IDomainRule
{
	/// <summary>Stable identifier; a rule declared by a domain replaces the default rule with the same name.</summary>
	string Name { get; }

	RuleSeverity Severity { get; }

	IEnumerable<DomainViolation> Validate(Domain domain);
}

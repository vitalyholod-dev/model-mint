using ModelMint.Core.Domains;

namespace ModelMint.Core.Rules;

/// <summary>
/// Built-in domain rules, plus <see cref="For"/> for an ad-hoc rule a domain can add.
/// </summary>
public static class DomainRules
{
	/// <summary>Rule set used when a domain does not declare rules of its own.</summary>
	public static IReadOnlyList<IDomainRule> Default() =>
	[
		UniqueClassNames(),
		UniqueMemberNames(),
		ConsistentPropertyTypes(),
		KnownPropertyTypes(),
		RelationTargetsExist(),
		PrimaryKeyPerClass(),
		AllMembersDocumented()
	];

	/// <summary>Inside one class, a property and a relation cannot share a name.</summary>
	public static IDomainRule UniqueMemberNames(RuleSeverity severity = RuleSeverity.Error) =>
			new DelegateRule("unique_member_names", severity, CheckUniqueMemberNames);

	/// <summary>
	/// A property name used by several classes must mean the same thing everywhere: the same
	/// semantic type and the same dimensionality (single value or collection).
	/// </summary>
	public static IDomainRule ConsistentPropertyTypes(RuleSeverity severity = RuleSeverity.Error) =>
			new DelegateRule("consistent_property_types", severity, CheckConsistentPropertyTypes);

	/// <summary>Two classes of the domain cannot share a name.</summary>
	public static IDomainRule UniqueClassNames(RuleSeverity severity = RuleSeverity.Error) =>
			new DelegateRule("unique_class_names", severity, CheckUniqueClassNames);

	/// <summary>Every property type name must resolve in the domain's type factory.</summary>
	public static IDomainRule KnownPropertyTypes(RuleSeverity severity = RuleSeverity.Error) =>
			new DelegateRule("known_property_types", severity, CheckKnownPropertyTypes);

	/// <summary>Every relation must point to a class of the same domain.</summary>
	public static IDomainRule RelationTargetsExist(RuleSeverity severity = RuleSeverity.Error) =>
			new DelegateRule("relation_targets_exist", severity, CheckRelationTargetsExist);

	/// <summary>A concrete class should declare a primary key.</summary>
	public static IDomainRule PrimaryKeyPerClass(RuleSeverity severity = RuleSeverity.Warning) =>
			new DelegateRule("primary_key_per_class", severity, CheckPrimaryKeyPerClass);

	/// <summary>Classes, properties and relations should carry a comment.</summary>
	public static IDomainRule AllMembersDocumented(RuleSeverity severity = RuleSeverity.Warning) =>
			new DelegateRule("all_members_documented", severity, CheckAllMembersDocumented);

	/// <summary>Declares a rule from a check function; use it for domain-specific constraints.</summary>
	public static IDomainRule For(
			string name,
			RuleSeverity severity,
			Func<Domain, IEnumerable<(string Path, string Message)>> check)
	{
		ArgumentNullException.ThrowIfNull(check);
		if (string.IsNullOrWhiteSpace(name))
			throw new ArgumentException("A rule must have a name.", nameof(name));

		return new DelegateRule(name, severity, check);
	}

	private static IEnumerable<(string Path, string Message)> CheckConsistentPropertyTypes(Domain domain)
	{
		var declarations =
				from cls in domain.Classes
				from prop in cls.Properties
				group (cls, prop) by prop.Name into grouped
				where grouped.Count() > 1
				select grouped;

		foreach (var group in declarations)
		{
			var variants = group
					.GroupBy(entry => entry.prop.Signature, StringComparer.OrdinalIgnoreCase)
					.ToList();

			if (variants.Count < 2)
				continue;

			var detail = string.Join("; ", variants.Select(variant =>
					$"'{variant.Key}' in {string.Join(", ", variant.Select(entry => entry.cls.Name))}"));

			yield return ($"{domain.Name}.{group.Key}",
					$"Property '{group.Key}' must have the same type and dimensionality across the domain: {detail}.");
		}
	}

	private static IEnumerable<(string Path, string Message)> CheckUniqueClassNames(Domain domain)
	{
		foreach (var group in domain.Classes
				.GroupBy(cls => cls.Name, StringComparer.OrdinalIgnoreCase)
				.Where(group => group.Count() > 1))
		{
			yield return ($"{domain.Name}.{group.Key}",
					$"Class '{group.Key}' is declared {group.Count()} times.");
		}
	}

	private static IEnumerable<(string Path, string Message)> CheckUniqueMemberNames(Domain domain)
	{
		foreach (var cls in domain.Classes)
		{
			var collisions = cls.Properties.Select(prop => prop.Name)
					.Concat(cls.Relations.Select(rel => rel.Name))
					.GroupBy(name => name, StringComparer.OrdinalIgnoreCase)
					.Where(group => group.Count() > 1);

			foreach (var group in collisions)
			{
				yield return ($"{domain.Name}.{cls.Name}.{group.Key}",
						$"Class '{cls.Name}' declares '{group.Key}' {group.Count()} times.");
			}
		}
	}

	private static IEnumerable<(string Path, string Message)> CheckKnownPropertyTypes(Domain domain)
	{
		foreach (var cls in domain.Classes)
		{
			foreach (var prop in cls.Properties)
			{
				if (!domain.Types.TryResolve(prop.Type, out _))
				{
					yield return ($"{domain.Name}.{cls.Name}.{prop.Name}",
							$"Data type '{prop.Type}' is not registered in the domain's type factory.");
				}
			}
		}
	}

	private static IEnumerable<(string Path, string Message)> CheckRelationTargetsExist(Domain domain)
	{
		foreach (var cls in domain.Classes)
		{
			foreach (var rel in cls.Relations)
			{
				if (domain.FindClass(rel.TargetClass) is null)
				{
					yield return ($"{domain.Name}.{cls.Name}.{rel.Name}",
							$"Relation '{rel.Name}' points to '{rel.TargetClass}', which is not a class of domain '{domain.Name}'.");
				}
			}
		}
	}

	private static IEnumerable<(string Path, string Message)> CheckPrimaryKeyPerClass(Domain domain)
	{
		foreach (var cls in domain.Classes)
		{
			if (!cls.IsAbstract && !HasDeclaredOrInheritedKey(domain, cls))
			{
				yield return ($"{domain.Name}.{cls.Name}",
						"Class and the classes it extends have no primary key; mark one property with 'key: true'.");
			}
		}
	}

	/// <summary>Whether the class or a class it extends declares a key property.</summary>
	private static bool HasDeclaredOrInheritedKey(Domain domain, ClassDescription cls)
	{
		var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		for (var current = cls; current is not null && seen.Add(current.Name);
				current = current.BaseClassName is null ? null : domain.FindClass(current.BaseClassName))
		{
			if (current.Properties.Any(prop => prop.IsKey))
				return true;
		}

		return false;
	}

	private static IEnumerable<(string Path, string Message)> CheckAllMembersDocumented(Domain domain)
	{
		foreach (var cls in domain.Classes)
		{
			if (string.IsNullOrWhiteSpace(cls.Description))
				yield return ($"{domain.Name}.{cls.Name}", "Class has no description comment.");

			foreach (var prop in cls.Properties)
			{
				if (string.IsNullOrWhiteSpace(prop.Description))
					yield return ($"{domain.Name}.{cls.Name}.{prop.Name}", "Property has no description comment.");
			}

			foreach (var rel in cls.Relations)
			{
				if (string.IsNullOrWhiteSpace(rel.Description))
					yield return ($"{domain.Name}.{cls.Name}.{rel.Name}", "Relation has no description comment.");
			}
		}
	}

	private sealed class DelegateRule : IDomainRule
	{
		private readonly Func<Domain, IEnumerable<(string Path, string Message)>> _check;

		public DelegateRule(string name, RuleSeverity severity, Func<Domain, IEnumerable<(string Path, string Message)>> check)
		{
			Name = name;
			Severity = severity;
			_check = check;
		}

		public string Name { get; }

		public RuleSeverity Severity { get; }

		public IEnumerable<DomainViolation> Validate(Domain domain) =>
				_check(domain).Select(found => new DomainViolation(Name, Severity, found.Path, found.Message));
	}
}

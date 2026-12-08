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
		AllMembersDocumented(),
		UniqueEnumNames(),
		UniqueEnumMembers(),
		StateTransitionsAreKnown(),
		StateInitialDeclared(),
		StatesAreReachable(),
		StatePropertiesMarked(),
		MarkedPropertyIsStateType(),
		OwnedTypesHaveOwners(),
		OwnedTypesHaveNoCycle(),
		OwnedTypesHaveNoKey(),
		OwnedTypesAreNotRelations(),
		JsonNeedsOwnedType()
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

	/// <summary>An enum name is declared once and is not the name of a class too.</summary>
	public static IDomainRule UniqueEnumNames(RuleSeverity severity = RuleSeverity.Error) =>
			new DelegateRule("unique_enum_names", severity, CheckUniqueEnumNames);

	/// <summary>Inside one enum, a member name is declared once.</summary>
	public static IDomainRule UniqueEnumMembers(RuleSeverity severity = RuleSeverity.Error) =>
			new DelegateRule("unique_enum_members", severity, CheckUniqueEnumMembers);

	/// <summary>Every move a state declares names members of that same state.</summary>
	public static IDomainRule StateTransitionsAreKnown(RuleSeverity severity = RuleSeverity.Error) =>
			new DelegateRule("state_transitions_are_known", severity, CheckStateTransitionsAreKnown);

	/// <summary>A state names the member a value starts in, and that member is one of its own.</summary>
	public static IDomainRule StateInitialDeclared(RuleSeverity severity = RuleSeverity.Error) =>
			new DelegateRule("state_initial_declared", severity, CheckStateInitialDeclared);

	/// <summary>Every member of a state is reachable from the initial one through the declared moves.</summary>
	public static IDomainRule StatesAreReachable(RuleSeverity severity = RuleSeverity.Warning) =>
			new DelegateRule("states_are_reachable", severity, CheckStatesAreReachable);

	/// <summary>A property whose type is a state should say so with <c>state: true</c>.</summary>
	public static IDomainRule StatePropertiesMarked(RuleSeverity severity = RuleSeverity.Warning) =>
			new DelegateRule("state_properties_marked", severity, CheckStatePropertiesMarked);

	/// <summary>A property marked <c>state: true</c> must hold an enum that is a state.</summary>
	public static IDomainRule MarkedPropertyIsStateType(RuleSeverity severity = RuleSeverity.Error) =>
			new DelegateRule("marked_property_is_state", severity, CheckMarkedPropertyIsState);

	/// <summary>An owned type is held by at least one property of another class of the domain.</summary>
	public static IDomainRule OwnedTypesHaveOwners(RuleSeverity severity = RuleSeverity.Error) =>
			new DelegateRule("owned_types_have_owners", severity, CheckOwnedTypesHaveOwners);

	/// <summary>An owned type is not held, directly or indirectly, by a chain of owned types that leads back to it.</summary>
	public static IDomainRule OwnedTypesHaveNoCycle(RuleSeverity severity = RuleSeverity.Error) =>
			new DelegateRule("owned_types_have_no_cycle", severity, CheckOwnedTypesHaveNoCycle);

	/// <summary>An owned type declares no primary key of its own.</summary>
	public static IDomainRule OwnedTypesHaveNoKey(RuleSeverity severity = RuleSeverity.Error) =>
			new DelegateRule("owned_types_have_no_key", severity, CheckOwnedTypesHaveNoKey);

	/// <summary>An owned type is held by a property: never by a relation, and never as a base class.</summary>
	public static IDomainRule OwnedTypesAreNotRelations(RuleSeverity severity = RuleSeverity.Error) =>
			new DelegateRule("owned_types_are_not_relations", severity, CheckOwnedTypesAreNotRelations);

	/// <summary><c>json: true</c> belongs to a property holding an owned type directly.</summary>
	public static IDomainRule JsonNeedsOwnedType(RuleSeverity severity = RuleSeverity.Error) =>
			new DelegateRule("json_needs_owned_type", severity, CheckJsonNeedsOwnedType);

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
				if (domain.TryResolveType(prop.Type, out _))
					continue;

				if (domain.FindClass(prop.Type) is { } named)
				{
					yield return ($"{domain.Name}.{cls.Name}.{prop.Name}",
							$"Data type '{prop.Type}' names class '{named.Name}', which is not an owned type; write 'owned: true' on the class to hold it in a property.");
					continue;
				}

				yield return ($"{domain.Name}.{cls.Name}.{prop.Name}",
						$"Data type '{prop.Type}' is neither a type registered in the domain's type factory nor an enum of the domain.");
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
			if (cls.IsOwned)
				continue;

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

		foreach (var enm in domain.Enums)
		{
			if (string.IsNullOrWhiteSpace(enm.Description))
				yield return ($"{domain.Name}.{enm.Name}", "Enum has no description comment.");

			foreach (var member in enm.Members)
			{
				if (string.IsNullOrWhiteSpace(member.Description))
					yield return ($"{domain.Name}.{enm.Name}.{member.Name}", "Enum member has no description comment.");
			}
		}
	}

	private static IEnumerable<(string Path, string Message)> CheckUniqueEnumNames(Domain domain)
	{
		foreach (var group in domain.Enums
				.GroupBy(enm => enm.Name, StringComparer.OrdinalIgnoreCase)
				.Where(group => group.Count() > 1))
		{
			yield return ($"{domain.Name}.{group.Key}",
					$"Enum '{group.Key}' is declared {group.Count()} times.");
		}

		foreach (var enm in domain.Enums)
		{
			if (domain.FindClass(enm.Name) is { } cls)
			{
				yield return ($"{domain.Name}.{enm.Name}",
						$"Enum '{enm.Name}' and class '{cls.Name}' would be generated under the same name.");
			}
		}
	}

	private static IEnumerable<(string Path, string Message)> CheckUniqueEnumMembers(Domain domain)
	{
		foreach (var enm in domain.Enums)
		{
			foreach (var group in enm.Members
					.GroupBy(member => member.Name, StringComparer.OrdinalIgnoreCase)
					.Where(group => group.Count() > 1))
			{
				yield return ($"{domain.Name}.{enm.Name}.{group.Key}",
						$"Enum '{enm.Name}' declares member '{group.Key}' {group.Count()} times.");
			}
		}
	}

	private static IEnumerable<(string Path, string Message)> CheckStateTransitionsAreKnown(Domain domain)
	{
		foreach (var enm in domain.Enums.Where(enm => enm.IsState))
		{
			foreach (var transition in enm.Transitions)
			{
				if (enm.FindMember(transition.From) is null)
				{
					yield return ($"{domain.Name}.{enm.Name}.{transition.From}",
							$"State '{enm.Name}' declares a move from '{transition.From}', which it does not declare as a member.");
				}

				foreach (var target in transition.To)
				{
					if (enm.FindMember(target) is null)
					{
						yield return ($"{domain.Name}.{enm.Name}.{transition.From}",
								$"State '{enm.Name}' allows moving to '{target}', which it does not declare as a member.");
					}
				}
			}
		}
	}

	private static IEnumerable<(string Path, string Message)> CheckStateInitialDeclared(Domain domain)
	{
		foreach (var enm in domain.Enums.Where(enm => enm.IsState))
		{
			var initial = enm.InitialState;

			if (string.IsNullOrWhiteSpace(initial))
			{
				yield return ($"{domain.Name}.{enm.Name}", "State has no initial member; declare one with 'initial: <member>'.");
				continue;
			}

			if (enm.FindMember(initial) is null)
			{
				yield return ($"{domain.Name}.{enm.Name}.{initial}",
						$"State '{enm.Name}' starts in '{initial}', which it does not declare as a member.");
			}
		}
	}

	private static IEnumerable<(string Path, string Message)> CheckStatesAreReachable(Domain domain)
	{
		foreach (var enm in domain.Enums.Where(enm => enm.IsState))
		{
			// state_initial_declared reports a missing or unknown initial member; the walk needs one.
			if (enm.InitialMember is not { } initial)
				continue;

			var reachable = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { initial.Name };
			var pending = new Queue<string>();
			pending.Enqueue(initial.Name);

			while (pending.Count > 0)
			{
				foreach (var target in enm.AllowedFrom(pending.Dequeue()))
				{
					if (reachable.Add(target))
						pending.Enqueue(target);
				}
			}

			var unreachable = enm.Members
					.Select(member => member.Name)
					.Where(name => !reachable.Contains(name))
					.ToList();

			if (unreachable.Count > 0)
			{
				yield return ($"{domain.Name}.{enm.Name}",
						$"No declared move leads to {string.Join(", ", unreachable)} from '{initial.Name}'.");
			}
		}
	}

	private static IEnumerable<(string Path, string Message)> CheckStatePropertiesMarked(Domain domain)
	{
		foreach (var cls in domain.Classes)
		{
			foreach (var prop in cls.Properties)
			{
				if (!prop.IsState && domain.FindEnum(prop.Type) is { IsState: true })
				{
					yield return ($"{domain.Name}.{cls.Name}.{prop.Name}",
							$"Property holds the state '{prop.Type}'; mark it with 'state: true' to take part in its rules.");
				}
			}
		}
	}

	private static IEnumerable<(string Path, string Message)> CheckMarkedPropertyIsState(Domain domain)
	{
		foreach (var cls in domain.Classes)
		{
			foreach (var prop in cls.Properties)
			{
				if (prop.IsState && domain.FindEnum(prop.Type) is not { IsState: true })
				{
					yield return ($"{domain.Name}.{cls.Name}.{prop.Name}",
							$"Property is marked 'state: true', but '{prop.Type}' is not a state enum of the domain.");
				}
			}
		}
	}

	private static IEnumerable<(string Path, string Message)> CheckOwnedTypesHaveOwners(Domain domain)
	{
		var held =
				from cls in domain.Classes
				from prop in cls.Properties
				where domain.FindOwnedClass(prop.Type) is not null
				select prop.Type;

		var heldBySomeone = new HashSet<string>(held, StringComparer.OrdinalIgnoreCase);

		foreach (var cls in domain.Classes.Where(cls => cls.IsOwned))
		{
			if (!heldBySomeone.Contains(cls.Name))
			{
				yield return ($"{domain.Name}.{cls.Name}",
						$"Owned type '{cls.Name}' has no owner; no property of domain '{domain.Name}' is of that type.");
			}
		}
	}

	private static IEnumerable<(string Path, string Message)> CheckOwnedTypesHaveNoKey(Domain domain)
	{
		foreach (var cls in domain.Classes.Where(cls => cls.IsOwned))
		{
			if (HasDeclaredOrInheritedKey(domain, cls))
			{
				yield return ($"{domain.Name}.{cls.Name}",
						$"Owned type '{cls.Name}' declares a primary key; an owned type is identified by the class that owns it.");
			}
		}
	}

	private static IEnumerable<(string Path, string Message)> CheckOwnedTypesHaveNoCycle(Domain domain)
	{
		foreach (var start in domain.Classes.Where(candidate => candidate.IsOwned))
		{
			var path = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { start.Name };

			foreach (var problem in CheckOwnedCycleFrom(domain, start, start, path))
				yield return problem;
		}
	}

	private static IEnumerable<(string Path, string Message)> CheckOwnedCycleFrom(
			Domain domain,
			ClassDescription start,
			ClassDescription current,
			HashSet<string> path)
	{
		foreach (var prop in current.Properties)
		{
			if (domain.FindOwnedClass(prop.Type) is not { } held)
				continue;

			if (string.Equals(held.Name, start.Name, StringComparison.OrdinalIgnoreCase))
			{
				yield return ($"{domain.Name}.{current.Name}.{prop.Name}",
						$"Owned type '{current.Name}' holds '{held.Name}' back to the owned type the path started from; an owned type is held by another class, never by a chain that leads back to itself.");
				continue;
			}

			if (!path.Add(held.Name))
				continue;

			foreach (var problem in CheckOwnedCycleFrom(domain, start, held, path))
				yield return problem;

			path.Remove(held.Name);
		}
	}

	private static IEnumerable<(string Path, string Message)> CheckOwnedTypesAreNotRelations(Domain domain)
	{
		foreach (var cls in domain.Classes)
		{
			foreach (var rel in cls.Relations)
			{
				if (cls.IsOwned)
				{
					yield return ($"{domain.Name}.{cls.Name}.{rel.Name}",
							$"Owned type '{cls.Name}' declares relation '{rel.Name}'; an owned type holds properties only.");
					continue;
				}

				if (domain.FindOwnedClass(rel.TargetClass) is { } owned)
				{
					yield return ($"{domain.Name}.{cls.Name}.{rel.Name}",
							$"Relation '{rel.Name}' points to owned type '{owned.Name}'; hold an owned type in a property instead of a relation.");
				}
			}

			if (!cls.IsOwned && cls.BaseClassName is { } baseName && domain.FindOwnedClass(baseName) is { } ownedBase)
			{
				yield return ($"{domain.Name}.{cls.Name}",
						$"Class '{cls.Name}' extends owned type '{ownedBase.Name}'; an owned type is not a base class of a class with its own identity.");
			}
		}
	}

	private static IEnumerable<(string Path, string Message)> CheckJsonNeedsOwnedType(Domain domain)
	{
		foreach (var cls in domain.Classes)
		{
			foreach (var prop in cls.Properties.Where(prop => prop.IsJson))
			{
				if (domain.FindOwnedClass(prop.Type) is null)
				{
					yield return ($"{domain.Name}.{cls.Name}.{prop.Name}",
							$"Property is marked 'json: true', but '{prop.Type}' is not an owned type of the domain; only an owned type is stored as one JSON value.");
					continue;
				}

				if (cls.IsOwned)
				{
					yield return ($"{domain.Name}.{cls.Name}.{prop.Name}",
							$"Property is marked 'json: true' inside owned type '{cls.Name}', which already lives in the JSON of its owner; mark the owned type its owner reaches directly.");
				}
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

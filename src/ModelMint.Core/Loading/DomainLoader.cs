using ModelMint.Core.Domains;
using ModelMint.Core.Rules;
using ModelMint.Core.Types;
using YamlDotNet.Core;
using YamlDotNet.Serialization;

namespace ModelMint.Core.Loading;

/// <summary>
/// Reads a domain from its YAML description: the domain name and namespace, data types the
/// domain adds, rule toggles, the enums and states it declares, and the classes with their
/// comments.
/// </summary>
public sealed class DomainLoader
{
	private static readonly Dictionary<string, Func<RuleSeverity, IDomainRule>> ToggleableRules =
			new(StringComparer.OrdinalIgnoreCase)
			{
				["unique_class_names"] = DomainRules.UniqueClassNames,
				["unique_member_names"] = DomainRules.UniqueMemberNames,
				["consistent_property_types"] = DomainRules.ConsistentPropertyTypes,
				["known_property_types"] = DomainRules.KnownPropertyTypes,
				["relation_targets_exist"] = DomainRules.RelationTargetsExist,
				["primary_key_per_class"] = DomainRules.PrimaryKeyPerClass,
				["all_members_documented"] = DomainRules.AllMembersDocumented,
				["unique_enum_names"] = DomainRules.UniqueEnumNames,
				["unique_enum_members"] = DomainRules.UniqueEnumMembers,
				["state_transitions_are_known"] = DomainRules.StateTransitionsAreKnown,
				["state_initial_declared"] = DomainRules.StateInitialDeclared,
				["states_are_reachable"] = DomainRules.StatesAreReachable,
				["state_properties_marked"] = DomainRules.StatePropertiesMarked,
				["marked_property_is_state"] = DomainRules.MarkedPropertyIsStateType,
				["owned_types_have_owners"] = DomainRules.OwnedTypesHaveOwners,
				["owned_types_have_no_cycle"] = DomainRules.OwnedTypesHaveNoCycle,
				["owned_types_have_no_key"] = DomainRules.OwnedTypesHaveNoKey,
				["owned_types_are_not_relations"] = DomainRules.OwnedTypesAreNotRelations,
				["json_needs_owned_type"] = DomainRules.JsonNeedsOwnedType
			};

	private static readonly Dictionary<string, RuleSeverity> DefaultSeverities =
			new(StringComparer.OrdinalIgnoreCase)
			{
				["unique_class_names"] = RuleSeverity.Error,
				["unique_member_names"] = RuleSeverity.Error,
				["consistent_property_types"] = RuleSeverity.Error,
				["known_property_types"] = RuleSeverity.Error,
				["relation_targets_exist"] = RuleSeverity.Error,
				["primary_key_per_class"] = RuleSeverity.Warning,
				["all_members_documented"] = RuleSeverity.Warning,
				["unique_enum_names"] = RuleSeverity.Error,
				["unique_enum_members"] = RuleSeverity.Error,
				["state_transitions_are_known"] = RuleSeverity.Error,
				["state_initial_declared"] = RuleSeverity.Error,
				["states_are_reachable"] = RuleSeverity.Warning,
				["state_properties_marked"] = RuleSeverity.Warning,
				["marked_property_is_state"] = RuleSeverity.Error,
				["owned_types_have_owners"] = RuleSeverity.Error,
				["owned_types_have_no_cycle"] = RuleSeverity.Error,
				["owned_types_have_no_key"] = RuleSeverity.Error,
				["owned_types_are_not_relations"] = RuleSeverity.Error,
				["json_needs_owned_type"] = RuleSeverity.Error
			};

	/// <exception cref="DomainLoadException">The file is missing, unreadable or malformed.</exception>
	public Domain LoadFromFile(string path)
	{
		if (string.IsNullOrWhiteSpace(path))
			throw new ArgumentException("A file path is required.", nameof(path));
		if (!File.Exists(path))
			throw new DomainLoadException($"Domain file '{path}' was not found.", path);

		string text;
		try
		{
			text = File.ReadAllText(path);
		}
		catch (IOException exception)
		{
			throw new DomainLoadException($"Domain file '{path}' could not be read: {exception.Message}", path, exception);
		}

		return LoadFromText(text, path);
	}

	/// <param name="source">Name mentioned in error messages, usually the file the text came from.</param>
	/// <exception cref="DomainLoadException">The YAML is malformed or does not describe a domain.</exception>
	public Domain LoadFromText(string yaml, string? source = null)
	{
		if (string.IsNullOrWhiteSpace(yaml))
			throw new DomainLoadException("The domain description is empty.", source);

		DomainDocument document;
		try
		{
			document = new DeserializerBuilder()
					.WithCaseInsensitivePropertyMatching()
					.Build()
					.Deserialize<DomainDocument>(yaml);
		}
		catch (YamlException exception)
		{
			throw new DomainLoadException(
					$"The domain description is not valid: {exception.Message.Replace(Environment.NewLine, " ")}",
					source,
					exception);
		}

		if (document is null)
			throw new DomainLoadException("The domain description is empty.", source);

		return BuildDomain(document, source);
	}

	private static Domain BuildDomain(DomainDocument document, string? source)
	{
		var name = Require(document.Name, "name", source);
		var domainNamespace = Require(document.Namespace, "namespace", source);

		var classes = new List<ClassDescription>();
		foreach (var classDocument in NullSafe(document.Classes))
			classes.Add(BuildClass(classDocument, source));

		if (classes.Count == 0)
			throw new DomainLoadException($"Domain '{name}' declares no classes.", source);

		var (rules, disabledRules) = BuildRules(document, source);

		return new Domain
		{
			Name = name,
			Namespace = domainNamespace,
			Description = document.Description,
			Classes = classes,
			Enums = BuildEnums(document, source),
			Types = BuildTypeFactory(document, source),
			Rules = rules,
			DisabledRules = disabledRules
		};
	}

	private static ClassDescription BuildClass(ClassDocument document, string? source)
	{
		var name = Require(document.Name, "class name", source);

		var properties = new List<PropertyDescription>();
		foreach (var property in NullSafe(document.Properties))
		{
			var propertyName = Require(property.Name, "property name", source);
			properties.Add(new PropertyDescription
			{
				Name = propertyName,
				Type = Require(property.Type, $"type of property '{propertyName}' of class '{name}'", source),
				IsCollection = property.IsCollection,
				IsRequired = property.IsRequired,
				IsKey = property.IsKey,
				IsComputed = property.IsComputed,
				IsState = property.IsState,
				IsJson = property.IsJson,
				Description = property.Description,
				DefaultValue = property.DefaultValue
			});
		}

		var relations = new List<RelationDescription>();
		foreach (var relation in NullSafe(document.Relations))
		{
			var relationName = Require(relation.Name, "relation name", source);
			relations.Add(new RelationDescription
			{
				Name = relationName,
				TargetClass = Require(relation.TargetClass, $"target of relation '{relationName}' of class '{name}'", source),
				Cardinality = ParseCardinality(relation.Cardinality, relationName, source),
				IsRequired = relation.IsRequired,
				BackrefName = relation.BackrefName,
				Description = relation.Description
			});
		}

		return new ClassDescription
		{
			Name = name,
			Description = document.Description,
			IsAbstract = document.IsAbstract,
			IsOwned = document.IsOwned,
			BaseClassName = document.BaseClassName,
			Properties = properties,
			Relations = relations
		};
	}

	private static TypeFactory BuildTypeFactory(DomainDocument document, string? source)
	{
		var factory = TypeFactory.CreateDefault();

		foreach (var type in NullSafe(document.Types))
			factory.Register(BuildType(type, source));

		return factory;
	}

	private static DataType BuildType(TypeDocument document, string? source)
	{
		var name = Require(document.Name, "data type name", source);

		if (string.IsNullOrWhiteSpace(document.Kind))
		{
			throw new DomainLoadException(
					$"Data type '{name}' needs a kind: {string.Join(", ", Enum.GetNames<TypeKind>())}.",
					source);
		}

		if (!Enum.TryParse(document.Kind, ignoreCase: true, out TypeKind kind))
		{
			throw new DomainLoadException(
					$"Data type '{name}' has kind '{document.Kind}'; expected one of {string.Join(", ", Enum.GetNames<TypeKind>())}.",
					source);
		}

		if (kind == TypeKind.Enum)
		{
			throw new DomainLoadException(
					$"Data type '{name}' has kind 'enum'; an enum is declared in the 'enums' section of the domain.",
					source);
		}

		var maxLength = PositiveLength(document.MaxLength, name, "max_length", source);
		var precision = PositiveLength(document.Precision, name, "precision", source);
		var scale = NonNegativeLength(document.Scale, name, "scale", source);

		return new DataType(
				name,
				kind,
				document.CSharp ?? KindDefaults.CSharpName(kind, name, source),
				document.TypeScript ?? KindDefaults.TypeScriptName(kind, name, source),
				document.Sql ?? KindDefaults.SqlName(kind, name, maxLength, precision, scale, source),
				maxLength,
				precision,
				scale,
				document.Description);
	}

	private static IReadOnlyList<EnumDescription> BuildEnums(DomainDocument document, string? source)
	{
		var enums = new List<EnumDescription>();

		foreach (var enumDocument in NullSafe(document.Enums))
			enums.Add(BuildEnum(enumDocument, source));

		return enums;
	}

	private static EnumDescription BuildEnum(EnumDocument document, string? source)
	{
		var name = Require(document.Name, "enum name", source);
		var kind = ParseEnumKind(document, name, source);

		var members = new List<EnumMemberDescription>();
		foreach (var member in NullSafe(document.Members))
		{
			var memberName = Require(member.Name, $"member name of enum '{name}'", source);
			members.Add(new EnumMemberDescription(memberName, member.Value, member.Description));
		}

		if (members.Count == 0)
			throw new DomainLoadException($"Enum '{name}' declares no members.", source);

		var transitions = new List<StateTransition>();
		foreach (var transition in NullSafe(document.Transitions))
		{
			var from = Require(transition.From, $"the start of a transition of enum '{name}'", source);
			var to = TransitionTargets(transition.To, from, name, source);
			transitions.Add(new StateTransition(from, to, transition.Description));
		}

		// Transitions and an initial member are what makes a state, so they belong to a state.
		if (kind == EnumKind.Enum && transitions.Count > 0)
		{
			throw new DomainLoadException(
					$"Enum '{name}' declares transitions; write 'kind: state' to describe a state.",
					source);
		}

		if (kind == EnumKind.Enum && !string.IsNullOrWhiteSpace(document.InitialState))
		{
			throw new DomainLoadException(
					$"Enum '{name}' declares an initial member; write 'kind: state' to describe a state.",
					source);
		}

		return new EnumDescription
		{
			Name = name,
			Kind = kind,
			Description = document.Description,
			Members = members,
			InitialState = document.InitialState,
			Transitions = transitions
		};
	}

	private static EnumKind ParseEnumKind(EnumDocument document, string enumName, string? source)
	{
		if (string.IsNullOrWhiteSpace(document.Kind))
			return EnumKind.Enum;

		return document.Kind.Trim().ToLowerInvariant() switch
		{
			"enum" => EnumKind.Enum,
			"state" => EnumKind.State,
			_ => throw new DomainLoadException(
					$"Enum '{enumName}' has kind '{document.Kind}'; expected 'enum' or 'state'.",
					source)
		};
	}

	/// <summary>
	/// Targets of one transition: the YAML writes either a single state name or a list of them,
	/// and both are read into the same list. An empty list makes the starting member final.
	/// </summary>
	private static IReadOnlyList<string> TransitionTargets(object? to, string from, string enumName, string? source)
	{
		if (to is null)
			return [];

		if (to is string single)
			return [single];

		if (to is List<object?> listed)
		{
			var targets = new List<string>();

			foreach (var item in listed)
			{
				if (item is not string name || string.IsNullOrWhiteSpace(name))
				{
					throw new DomainLoadException(
							$"Transition from '{from}' of enum '{enumName}' lists {NotAStateName(item)}, which is not a state name.",
							source);
				}

				targets.Add(name);
			}

			return targets;
		}

		throw new DomainLoadException(
				$"Transition from '{from}' of enum '{enumName}' needs one state name or a list of them.",
				source);
	}

	/// <summary>
	/// How to say what a transition target was written as, when it is not a state name: the reader
	/// sees the shape in its own file, not the name of a .NET type it never wrote.
	/// </summary>
	private static string NotAStateName(object? item) => item switch
	{
		null => "an empty value",
		string text when string.IsNullOrWhiteSpace(text) => "an empty value",
		string text => $"'{text}'",
		System.Collections.IDictionary => "a mapping",
		System.Collections.IList => "a list",
		_ => $"'{item}'"
	};

	private static (IReadOnlyList<IDomainRule> Rules, IReadOnlyList<string> Disabled) BuildRules(
			DomainDocument document,
			string? source)
	{
		var rules = new List<IDomainRule>();
		var disabled = new List<string>();

		if (document.Rules is null)
			return (rules, disabled);

		foreach (var (key, value) in document.Rules)
		{
			if (!ToggleableRules.TryGetValue(key, out var createRule))
			{
				throw new DomainLoadException(
						$"Unknown rule '{key}'. Known rules: {string.Join(", ", ToggleableRules.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase))}. "
						+ "Custom rules are added in code with Domain.WithRules.",
						source);
			}

			var (enabled, severity) = ParseRuleToggle(key, value, source);
			if (!enabled)
			{
				disabled.Add(key);
				continue;
			}

			rules.Add(createRule(severity ?? DefaultSeverities[key]));
		}

		return (rules, disabled);
	}

	private static (bool Enabled, RuleSeverity? Severity) ParseRuleToggle(string key, object? value, string? source)
	{
		var text = value switch
		{
			null => "on",
			bool enabled => enabled ? "on" : "off",
			string s => s,
			_ => value.ToString() ?? "on"
		};

		switch (text.Trim().ToLowerInvariant())
		{
			case "on":
			case "true":
			case "default":
				return (true, null);
			case "off":
			case "false":
				return (false, null);
			case "error":
				return (true, RuleSeverity.Error);
			case "warn":
			case "warning":
				return (true, RuleSeverity.Warning);
			case "info":
				return (true, RuleSeverity.Info);
			default:
				throw new DomainLoadException(
						$"Rule '{key}' expects on, off, error, warning or info, but got '{text}'.",
						source);
		}
	}

	private static RelationCardinality ParseCardinality(string? value, string relationName, string? source)
	{
		if (string.IsNullOrWhiteSpace(value))
			return RelationCardinality.One;

		return value.Trim().ToLowerInvariant() switch
		{
			"one" or "single" or "1" => RelationCardinality.One,
			"many" or "collection" => RelationCardinality.Many,
			_ => throw new DomainLoadException(
					$"Relation '{relationName}' has cardinality '{value}'; use 'one' or 'many'.",
					source)
		};
	}

	private static string Require(string? value, string field, string? source)
	{
		if (string.IsNullOrWhiteSpace(value))
			throw new DomainLoadException($"The domain description is missing {field}.", source);

		return value.Trim();
	}

	private static int? PositiveLength(int? value, string typeName, string field, string? source)
	{
		if (value is null)
			return null;
		if (value <= 0)
			throw new DomainLoadException($"Data type '{typeName}' has {field} '{value}'; it must be greater than zero.", source);

		return value;
	}

	private static int? NonNegativeLength(int? value, string typeName, string field, string? source)
	{
		if (value is null)
			return null;
		if (value < 0)
			throw new DomainLoadException($"Data type '{typeName}' has {field} '{value}'; it cannot be negative.", source);

		return value;
	}

	private static IEnumerable<T> NullSafe<T>(IEnumerable<T>? items) => items ?? [];

	private static class KindDefaults
	{
		public static string CSharpName(TypeKind kind, string typeName, string? source) => kind switch
		{
			TypeKind.String or TypeKind.Text => "string",
			TypeKind.Integer => "int",
			TypeKind.Decimal => "decimal",
			TypeKind.Boolean => "bool",
			TypeKind.Guid => "Guid",
			TypeKind.DateTime => "DateTime",
			TypeKind.Binary => "byte[]",
			_ => throw new DomainLoadException($"Data type '{typeName}' has unsupported kind '{kind}'.", source)
		};

		public static string TypeScriptName(TypeKind kind, string typeName, string? source) => kind switch
		{
			TypeKind.String or TypeKind.Text => "string",
			TypeKind.Integer or TypeKind.Decimal => "number",
			TypeKind.Boolean => "boolean",
			TypeKind.Guid or TypeKind.DateTime or TypeKind.Binary => "string",
			_ => throw new DomainLoadException($"Data type '{typeName}' has unsupported kind '{kind}'.", source)
		};

		public static string SqlName(TypeKind kind, string typeName, int? maxLength, int? precision, int? scale, string? source) =>
				kind switch
				{
					TypeKind.String => maxLength is > 0 ? $"nvarchar({maxLength})" : "nvarchar(max)",
					TypeKind.Text => "nvarchar(max)",
					TypeKind.Integer => "int",
					TypeKind.Decimal => $"numeric({precision ?? 18}, {scale ?? 2})",
					TypeKind.Boolean => "bit",
					TypeKind.Guid => "uniqueidentifier",
					TypeKind.DateTime => "datetime2",
					TypeKind.Binary => maxLength is > 0 ? $"varbinary({maxLength})" : "varbinary(max)",
					_ => throw new DomainLoadException($"Data type '{typeName}' has unsupported kind '{kind}'.", source)
				};
	}
}

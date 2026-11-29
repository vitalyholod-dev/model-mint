using ModelMint.Core.Types;

namespace ModelMint.Core.Domains;

/// <summary>
/// A named set of members a property can hold. A plain enum only lists them; a state also says
/// which member a value starts in and which moves from one member to another are allowed.
/// </summary>
public sealed class EnumDescription
{
	private DataType? _asType;

	public required string Name { get; init; }

	/// <summary>An enum lists values; a state carries the rules for moving between them.</summary>
	public EnumKind Kind { get; init; } = EnumKind.Enum;

	/// <summary>Comment for the enum; rendered as a doc comment on the generated type.</summary>
	public string? Description { get; init; }

	public IReadOnlyList<EnumMemberDescription> Members { get; init; } = [];

	/// <summary>Name of the member a state value starts in; only a state declares one.</summary>
	public string? InitialState { get; init; }

	/// <summary>Moves the state allows; empty for a plain enum.</summary>
	public IReadOnlyList<StateTransition> Transitions { get; init; } = [];

	public bool IsState => Kind == EnumKind.State;

	public bool HasTransitions => Transitions.Count > 0;

	/// <summary>The member declared under this name, ignoring case; null when the enum has none.</summary>
	public EnumMemberDescription? FindMember(string name) =>
			Members.FirstOrDefault(member => string.Equals(member.Name, name, StringComparison.OrdinalIgnoreCase));

	/// <summary>The initial member as the enum declares it, so generated code uses its spelling.</summary>
	public EnumMemberDescription? InitialMember => InitialState is null ? null : FindMember(InitialState);

	/// <summary>Members one move leads to; empty when the member declares no transitions.</summary>
	public IReadOnlyList<string> AllowedFrom(string memberName) =>
			Transitions
					.FirstOrDefault(transition => string.Equals(transition.From, memberName, StringComparison.OrdinalIgnoreCase))
					?.To ?? [];

	/// <summary>
	/// Number the member is written with in generated code: the value it declares, or else its
	/// position, so that C# and TypeScript count the same members the same way.
	/// </summary>
	public int ValueAt(int index) => Members[index].Value ?? index;

	/// <summary>
	/// The semantic type a property refers to this enum by. <see cref="Domain.ResolveType"/> returns
	/// it for a property whose type name matches the enum, so an enum is usable exactly like "money".
	/// </summary>
	public DataType AsType =>
			_asType ??= new DataType(Name, TypeKind.Enum, Name, Name, "int", Description: Description);

	public override string ToString() => $"{(IsState ? "state" : "enum")} {Name} ({Members.Count} members)";
}

/// <summary>One member of an enum: a name, an optional explicit number, and a comment.</summary>
public sealed record EnumMemberDescription(
		string Name,
		int? Value = null,
		string? Description = null);

/// <summary>
/// The moves one member of a state allows. An empty list makes the member final: nothing leads
/// out of it.
/// </summary>
public sealed record StateTransition(
		string From,
		IReadOnlyList<string> To,
		string? Description = null);

/// <summary>Whether a set of members is a plain enum or a state with rules for changing it.</summary>
public enum EnumKind
{
	Enum,
	State
}

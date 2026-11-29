using ModelMint.Core;

namespace ModelMint.Persistence.EfCore;

/// <summary>
/// Relation descriptor extracted from EF Core <c>INavigation</c>.
/// </summary>
public sealed class EfCoreRelationDescriptor : IRelationDescriptor
{
    public string Name { get; init; } = string.Empty;
    public string TargetTypeName { get; init; } = string.Empty;
    public bool IsCollection { get; init; }
    public bool IsRequired { get; init; }
    public bool IsInverse { get; init; }
    public string? ForeignKeyName { get; init; }
}

namespace ModelMint.Core.Generation;

/// <summary>How generated code is split into files.</summary>
public enum OutputLayout
{
	/// <summary>One file per class and unit: Entities/Customer.cs, Dtos/CustomerDto.cs.</summary>
	PerClass,

	/// <summary>One file per unit holding every class of the domain: Sales.Entities.cs.</summary>
	PerDomain
}

using RentCRL.Presentation.Addresses;

namespace RentCRL.Presentation.Contracts
{
    public record TenantContractModel
    (
        Guid ContractId,
        decimal Rent,
        decimal Charges,
        decimal Deposit,
        decimal FamilyAllowanceFundAmount,
        DateTimeOffset StartDate,
        DateTimeOffset? EndDate,
        string PropertyName,
        AddressModel PropertyAddress,
        string OwnerFirstName,
        string OwnerLastName,
        string OwnerEmail,
        string OwnerPhoneNumber,
        AddressModel OwnerAddress
    )
    { }
}

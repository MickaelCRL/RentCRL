using RentCRL.Domain;

namespace RentCRL.Application.Contracts
{
    public record TenantContract(
        Guid ContractId,
        decimal Rent,
        decimal Charges,
        decimal Deposit,
        decimal FamilyAllowanceFundAmount,
        DateTimeOffset StartDate,
        DateTimeOffset? EndDate,
        string PropertyName,
        Address PropertyAddress,
        string OwnerFirstName,
        string OwnerLastName,
        string OwnerEmail,
        string OwnerPhoneNumber,
        Address OwnerAddress
    );
}

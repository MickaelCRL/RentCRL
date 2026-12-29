using RentCRL.Presentation.Addresses;
using RentCRL.Presentation.PaymentAccounts;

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
        string OwnerFullName,
        string OwnerEmail,
        string OwnerPhoneNumber,
        AddressModel OwnerAddress,
        VirtualIbanModel VirtualIban,
        DateTimeOffset? ElectronicReceiptAcceptedAt
    )
    { }
}

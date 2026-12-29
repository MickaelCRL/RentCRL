using RentCRL.Domain;
using RentCRL.Domain.PaymentAccounts;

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
        string OwnerFullName,
        string OwnerEmail,
        string OwnerPhoneNumber,
        Address OwnerAddress,
        VirtualIban VirtualIban,
        DateTimeOffset? ElectronicReceiptAcceptedAt
    );
}

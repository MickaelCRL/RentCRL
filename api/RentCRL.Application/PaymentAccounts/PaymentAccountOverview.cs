using RentCRL.Domain.PaymentAccounts;

namespace RentCRL.Application.PaymentAccounts
{
    // IBANs are only issued once the account is active
    public record PaymentAccountOverview(
        PaymentAccountStatus Status,
        VirtualIban FamilyAllowanceFundIban,
        List<ContractIban> ContractIbans
    );

    public record ContractIban(
        Guid ContractId,
        string PropertyName,
        string TenantEmail,
        VirtualIban VirtualIban
    );
}

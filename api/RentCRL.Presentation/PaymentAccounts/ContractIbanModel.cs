namespace RentCRL.Presentation.PaymentAccounts
{
    public record ContractIbanModel
    (
        Guid ContractId,
        string PropertyName,
        string TenantEmail,
        VirtualIbanModel VirtualIban
    )
    { }
}

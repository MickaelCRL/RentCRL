namespace RentCRL.Presentation.PaymentAccounts
{
    public record PaymentAccountModel
    (
        string Status,
        VirtualIbanModel FamilyAllowanceFundIban,
        List<ContractIbanModel> ContractIbans
    )
    { }
}

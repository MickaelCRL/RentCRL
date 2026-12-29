using RentCRL.Application.PaymentAccounts;
using RentCRL.Domain.PaymentAccounts;

namespace RentCRL.Presentation.PaymentAccounts
{
    public static class PaymentAccountExtensions
    {
        public static VirtualIbanModel ToModel(this VirtualIban virtualIban)
        {
            return new VirtualIbanModel(virtualIban.Iban, virtualIban.Bic, virtualIban.AccountHolderName);
        }

        public static PaymentAccountModel ToModel(this PaymentAccountOverview overview)
        {
            return new PaymentAccountModel(
                overview.Status.ToString(),
                overview.FamilyAllowanceFundIban?.ToModel(),
                overview.ContractIbans
                    .Select(c => new ContractIbanModel(c.ContractId, c.PropertyName, c.TenantEmail, c.VirtualIban.ToModel()))
                    .ToList()
            );
        }
    }
}

using RentCRL.Application.Contracts;
using RentCRL.Application.Rents;
using RentCRL.Domain.Base;
using RentCRL.Domain.Contracts;
using RentCRL.Domain.RentPayments;
using RentCRL.Presentation.Addresses;
using RentCRL.Presentation.PaymentAccounts;

namespace RentCRL.Presentation.Contracts
{
    public static class ContractExtensions
    {
        public static TenantContractModel ToModel(this TenantContract tenantContract)
        {
            return new TenantContractModel(
                tenantContract.ContractId,
                tenantContract.Rent,
                tenantContract.Charges,
                tenantContract.Deposit,
                tenantContract.FamilyAllowanceFundAmount,
                tenantContract.StartDate,
                tenantContract.EndDate,
                tenantContract.PropertyName,
                tenantContract.PropertyAddress.ToModel(),
                tenantContract.OwnerFullName,
                tenantContract.OwnerEmail,
                tenantContract.OwnerPhoneNumber,
                tenantContract.OwnerAddress.ToModel(),
                tenantContract.VirtualIban?.ToModel(),
                tenantContract.ElectronicReceiptAcceptedAt
            );
        }

        public static ContractModel ToModel(this Contract contract, IDateTimeProvider dateTimeProvider)
        {
            var currentPeriod = RentPeriod.From(FrenchCalendar.Today(dateTimeProvider));
            var lastRent = contract.Rents[^1];

            return new ContractModel(
                contract.Id,
                contract.OwnerId,
                contract.PropertyId,
                contract.TenantId,
                contract.TenantEmail,
                lastRent.Amount,
                lastRent.Charges,
                contract.Deposit,
                lastRent.FamilyAllowanceFundAmount,
                contract.StartDate,
                contract.EndDate,
                contract.Note,
                RentHistory.GetLastChange(contract)?.ToString(),
                contract.Rents.Select(r => r.ToModel(RentHistory.GetValidityStatus(contract, r, currentPeriod))).ToList()
            );
        }

        private static RentModel ToModel(this Rent rent, RentValidityStatus status)
        {
            return new RentModel(
                rent.Id,
                rent.EffectiveFrom.ToString(),
                rent.Amount,
                rent.Charges,
                rent.FamilyAllowanceFundAmount,
                rent.Reason.ToString(),
                status.ToString()
            );
        }
    }
}
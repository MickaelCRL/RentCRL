using RentCRL.Application.Contracts;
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

        public static ContractModel ToModel(this Contract contract)
        {
            return new ContractModel(
                contract.Id,
                contract.OwnerId,
                contract.PropertyId,
                contract.TenantId,
                contract.TenantEmail,
                contract.Rent,
                contract.Charges,
                contract.Deposit,
                contract.FamilyAllowanceFundAmount,
                contract.StartDate,
                contract.EndDate,
                contract.Note,
                RentHistory.GetLastChange(contract)?.ToString()
            );
        }
    }
}
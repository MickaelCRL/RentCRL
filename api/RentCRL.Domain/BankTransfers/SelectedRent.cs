using RentCRL.Domain.RentPayments;

namespace RentCRL.Domain.BankTransfers
{
    // Rent chosen by the owner for a transfer that matched no expected amount
    public record SelectedRent(Guid ContractId, RentPeriod Period);
}

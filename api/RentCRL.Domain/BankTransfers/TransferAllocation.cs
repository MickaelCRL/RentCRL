using RentCRL.Domain.RentPayments;

namespace RentCRL.Domain.BankTransfers
{
    // Share of a transfer that pays the rent of one contract for one month
    public record TransferAllocation(Guid ContractId, RentPeriod Period, decimal Amount);
}

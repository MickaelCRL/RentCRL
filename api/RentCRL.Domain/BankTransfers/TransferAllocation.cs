namespace RentCRL.Domain.BankTransfers
{
    // Share of a transfer that pays the rent of one contract for one month
    public record TransferAllocation(Guid ContractId, string Period, decimal Amount);
}

using RentCRL.Domain.Base;

namespace RentCRL.Domain.BankTransfers
{
    public interface IBankTransferRepository : IEntityRepository<BankTransfer>
    {
        Task<List<BankTransfer>> GetByOwnerIdAsync(Guid ownerId);

        // The provider may report the same transfer several times: returns the stored one when it is already known
        Task<BankTransfer> AddIfNotExistsAsync(BankTransfer bankTransfer);
        Task<BankTransfer> AllocateAsync(Guid bankTransferId, List<TransferAllocation> allocations);
        Task<BankTransfer> MarkAsReviewedAsync(Guid bankTransferId);
    }
}

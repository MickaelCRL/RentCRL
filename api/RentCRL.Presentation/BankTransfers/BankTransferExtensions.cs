using RentCRL.Application.BankTransfers;

namespace RentCRL.Presentation.BankTransfers
{
    public static class BankTransferExtensions
    {
        public static BankTransferModel ToModel(this OwnerBankTransfer ownerTransfer)
        {
            var transfer = ownerTransfer.Transfer;

            return new BankTransferModel(
                transfer.Id,
                transfer.Source.ToString(),
                ownerTransfer.PropertyName,
                transfer.Amount,
                transfer.Reference,
                transfer.SenderName,
                transfer.ReceivedAt,
                transfer.Allocations.Select(a => a.Period).Distinct().ToList(),
                transfer.NeedsReview
            );
        }
    }
}

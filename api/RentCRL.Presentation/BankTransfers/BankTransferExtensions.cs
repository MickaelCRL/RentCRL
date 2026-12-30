using RentCRL.Application.BankTransfers;
using RentCRL.Domain.BankTransfers;
using RentCRL.Domain.RentPayments;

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
                transfer.ContractId,
                ownerTransfer.PropertyName,
                transfer.Amount,
                transfer.Reference,
                transfer.SenderName,
                transfer.ReceivedAt,
                transfer.Allocations.Select(a => a.Period.ToString()).Distinct().ToList(),
                transfer.UnallocatedAmount,
                transfer.NeedsReview
            );
        }

        public static SelectedRent ToSelectedRent(this SelectedRentModel model)
        {
            RentPeriod.TryParse(model.Period, out var period);
            return new SelectedRent(model.ContractId, period);
        }
    }
}

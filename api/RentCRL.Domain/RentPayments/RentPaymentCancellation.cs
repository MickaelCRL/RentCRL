using RentCRL.Domain.BankTransfers;
using RentCRL.Domain.Results;

namespace RentCRL.Domain.RentPayments
{
    // Cancelling only corrects an entry mistake of the owner. A payment is final once the money was seen on the virtual IBANs,
    // or once the tenant holds the receipt, which proves the payment (article 21 of French law no. 89-462).
    public static class RentPaymentCancellation
    {
        public static Result Check(RentPayment rentPayment, IReadOnlyCollection<BankTransfer> transfers)
        {
            if (IsPaidByTransfers(rentPayment, transfers))
                return Result.Failure(RentPaymentErrors.RentPaidByBankTransfer);

            if (rentPayment.ReceiptDeliveredAt.HasValue)
                return Result.Failure(RentPaymentErrors.ReceiptAlreadyDelivered);

            return Result.Success();
        }

        private static bool IsPaidByTransfers(RentPayment rentPayment, IReadOnlyCollection<BankTransfer> transfers)
        {
            var received = transfers
                .SelectMany(t => t.Allocations)
                .Where(a => a.ContractId == rentPayment.ContractId && a.Period == rentPayment.Period)
                .Sum(a => a.Amount);

            return received >= rentPayment.Total;
        }
    }
}

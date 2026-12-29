using RentCRL.Domain.Results;

namespace RentCRL.Domain.RentPayments
{
    public static class RentPaymentErrors
    {
        public static readonly Error CouldNotFoundRentPaymentById =
            new("CouldNotFoundRentPaymentById", "Could not find rent payment by id.");

        public static readonly Error RentPaymentDoesNotBelongToUser =
            new("RentPaymentDoesNotBelongToUser", "Rent payment does not belong to this user.");

        public static readonly Error RentAlreadyPaid =
            new("RentAlreadyPaid", "Rent is already recorded as paid for this period.");

        public static readonly Error ContractNotActiveForPeriod =
            new("ContractNotActiveForPeriod", "Contract is not active during this period.");

        public static readonly Error ContractHasNoTenant =
            new("ContractHasNoTenant", "Rent can only be recorded once the tenant has accepted the invitation.");

        public static readonly Error InvalidFamilyAllowanceFundAmount =
            new("InvalidFamilyAllowanceFundAmount", "Housing aid must be between zero and the total rent.");

        public static readonly Error PaidAtInFuture =
            new("PaidAtInFuture", "Payment date cannot be in the future.");

        public static readonly Error ReceiptAlreadyDelivered =
            new("ReceiptAlreadyDelivered", "The tenant already has the receipt of this payment.");

        public static readonly Error ElectronicReceiptNotAccepted =
            new("ElectronicReceiptNotAccepted", "The tenant has not agreed to receive receipts by email.");

        public static readonly Error RentPaidByBankTransfer =
            new("RentPaidByBankTransfer", "This rent was received by bank transfer.");
    }
}

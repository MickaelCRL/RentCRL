using RentCRL.Domain.Results;

namespace RentCRL.Domain.BankTransfers
{
    public static class BankTransferErrors
    {
        public static readonly Error CouldNotFindBankTransferById =
            new("CouldNotFindBankTransferById", "Could not find bank transfer by id.");

        public static readonly Error BankTransferDoesNotBelongToOwner =
            new("BankTransferDoesNotBelongToOwner", "Bank transfer does not belong to this owner.");

        public static readonly Error BankTransferAlreadyAllocated =
            new("BankTransferAlreadyAllocated", "Bank transfer already pays a rent.");

        public static readonly Error SelectedRentNotPayable =
            new("SelectedRentNotPayable", "This rent cannot be paid by this bank transfer.");
    }
}

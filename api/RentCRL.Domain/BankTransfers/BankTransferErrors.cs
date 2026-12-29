using RentCRL.Domain.Results;

namespace RentCRL.Domain.BankTransfers
{
    public static class BankTransferErrors
    {
        public static readonly Error CouldNotFindBankTransferById =
            new("CouldNotFindBankTransferById", "Could not find bank transfer by id.");

        public static readonly Error BankTransferDoesNotBelongToOwner =
            new("BankTransferDoesNotBelongToOwner", "Bank transfer does not belong to this owner.");
    }
}

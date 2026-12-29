namespace RentCRL.Domain.PaymentAccounts
{
    public enum PaymentAccountStatus
    {
        // The owner has not opened an account yet
        NotCreated,
        // The provider still expects information from the owner
        Incomplete,
        // Everything was sent, the provider is checking it
        InReview,
        // The owner can receive bank transfers
        Active
    }
}

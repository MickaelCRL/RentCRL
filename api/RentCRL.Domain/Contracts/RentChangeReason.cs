namespace RentCRL.Domain.Contracts
{
    public enum RentChangeReason
    {
        // Rent agreed when the lease was signed
        Initial,
        // New rent or charges
        Revision,
        // Only the housing aid changed
        HousingAidChange,
        // Amounts entered again for the same month
        Correction
    }
}

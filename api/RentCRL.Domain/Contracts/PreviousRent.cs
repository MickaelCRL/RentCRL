namespace RentCRL.Domain.Contracts
{
    // Amounts of a contract before a change: they apply up to and including the month UntilPeriod ("yyyy-MM")
    public record PreviousRent(string UntilPeriod, decimal Rent, decimal Charges, decimal FamilyAllowanceFundAmount);
}

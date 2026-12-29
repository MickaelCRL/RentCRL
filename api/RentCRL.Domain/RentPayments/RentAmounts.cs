namespace RentCRL.Domain.RentPayments
{
    // Monthly amounts agreed in the contract, before any prorata
    public record RentAmounts(decimal Rent, decimal Charges, decimal FamilyAllowanceFundAmount);
}

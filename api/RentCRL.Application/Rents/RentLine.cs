using RentCRL.Domain.RentPayments;

namespace RentCRL.Application.Rents
{
    // One row of the owner's monthly rent table: computed from the contract, or read from the payment once paid
    public record RentLine(
        Guid ContractId,
        Guid PropertyId,
        string PropertyName,
        Guid TenantId,
        string TenantFirstName,
        string TenantLastName,
        string Period,
        DateOnly OccupancyStart,
        DateOnly OccupancyEnd,
        decimal Rent,
        decimal Charges,
        decimal FamilyAllowanceFundAmount,
        RentStatus Status,
        Guid? RentPaymentId,
        DateTimeOffset? PaidAt
    )
    {
        public decimal Total => Rent + Charges;
        public decimal TenantAmount => Total - FamilyAllowanceFundAmount;
    }
}

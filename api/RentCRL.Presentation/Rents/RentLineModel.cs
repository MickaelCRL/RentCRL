namespace RentCRL.Presentation.Rents
{
    public record RentLineModel
    (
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
        decimal Total,
        decimal TenantAmount,
        string Status,
        Guid? RentPaymentId,
        DateTimeOffset? PaidAt,
        decimal ReceivedTenantAmount,
        decimal ReceivedHousingAid,
        DateTimeOffset? ReceiptDeliveredAt,
        DateTimeOffset? ReceiptEmailedAt,
        bool CanBeCancelled,
        bool IsElectronicReceiptAccepted
    )
    { }
}

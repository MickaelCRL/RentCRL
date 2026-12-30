using RentCRL.Application.Rents;
using RentCRL.Domain.RentPayments;

namespace RentCRL.Presentation.Rents
{
    public static class RentExtensions
    {
        public static RentLineModel ToModel(this RentLine line)
        {
            return new RentLineModel(
                line.ContractId,
                line.PropertyId,
                line.PropertyName,
                line.TenantId,
                line.TenantFirstName,
                line.TenantLastName,
                line.Period,
                line.OccupancyStart,
                line.OccupancyEnd,
                line.Rent,
                line.Charges,
                line.FamilyAllowanceFundAmount,
                line.Total,
                line.TenantAmount,
                line.Status.ToString(),
                line.RentPaymentId,
                line.PaidAt,
                line.ReceivedTenantAmount,
                line.ReceivedHousingAid,
                line.ReceiptDeliveredAt,
                line.ReceiptEmailedAt,
                line.CanBeCancelled,
                line.IsElectronicReceiptAccepted
            );
        }

        public static TenantRentPaymentModel ToModel(this TenantRentPayment payment)
        {
            return new TenantRentPaymentModel(
                payment.RentPaymentId,
                payment.Period,
                payment.PropertyName,
                payment.Rent,
                payment.Charges,
                payment.FamilyAllowanceFundAmount,
                payment.Total,
                payment.TenantAmount,
                payment.PaidAt
            );
        }

        public static RentPaymentModel ToModel(this RentPayment payment)
        {
            return new RentPaymentModel(
                payment.Id,
                payment.ContractId,
                payment.Period.ToString(),
                payment.Amount,
                payment.Charges,
                payment.FamilyAllowanceFundAmount,
                payment.Total,
                payment.TenantAmount,
                payment.PaidAt
            );
        }
    }
}

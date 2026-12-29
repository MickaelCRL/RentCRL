using Newtonsoft.Json;
using RentCRL.Domain.Base;
using System.Security.Cryptography;
using System.Text;

namespace RentCRL.Domain.RentPayments
{
    // A rent received by the owner. It only exists once the rent is fully paid and is what the receipt (quittance) is built from.
    // Amounts are copied from the contract when the payment is recorded so a receipt never changes afterwards.
    public class RentPayment : Entity
    {
        public Guid ContractId { get; private set; }
        public Guid OwnerId { get; private set; }
        public Guid TenantId { get; private set; }
        public Guid PropertyId { get; private set; }
        public string Period { get; private set; }
        // Stored as midnight UTC, like the contract dates
        public DateTimeOffset OccupancyStart { get; private set; }
        public DateTimeOffset OccupancyEnd { get; private set; }
        public decimal Rent { get; private set; }
        public decimal Charges { get; private set; }
        public decimal FamilyAllowanceFundAmount { get; private set; }
        public DateTimeOffset PaidAt { get; private set; }
        // First time the tenant got the receipt, by email or by downloading it
        public DateTimeOffset? ReceiptDeliveredAt { get; private set; }
        // Last time the receipt was emailed to the tenant
        public DateTimeOffset? ReceiptEmailedAt { get; private set; }

        [JsonIgnore]
        public decimal Total => Rent + Charges;

        [JsonIgnore]
        public decimal TenantAmount => Total - FamilyAllowanceFundAmount;

        public RentPayment(
            Guid contractId,
            Guid ownerId,
            Guid tenantId,
            Guid propertyId,
            string period,
            DateTimeOffset occupancyStart,
            DateTimeOffset occupancyEnd,
            decimal rent,
            decimal charges,
            decimal familyAllowanceFundAmount,
            DateTimeOffset paidAt
        ) : base(CreateId(contractId, period), nameof(RentPayment))
        {
            InitializeProperties(contractId, ownerId, tenantId, propertyId, period, occupancyStart, occupancyEnd, rent, charges, familyAllowanceFundAmount, paidAt);
        }

        [JsonConstructor]
        public RentPayment(
            Guid id,
            Guid contractId,
            Guid ownerId,
            Guid tenantId,
            Guid propertyId,
            string period,
            DateTimeOffset occupancyStart,
            DateTimeOffset occupancyEnd,
            decimal rent,
            decimal charges,
            decimal familyAllowanceFundAmount,
            DateTimeOffset paidAt,
            DateTimeOffset? created,
            DateTimeOffset? modified,
            DateTimeOffset? receiptDeliveredAt = null,
            DateTimeOffset? receiptEmailedAt = null
        ) : base(id, nameof(RentPayment), created, modified)
        {
            InitializeProperties(contractId, ownerId, tenantId, propertyId, period, occupancyStart, occupancyEnd, rent, charges, familyAllowanceFundAmount, paidAt);
            ReceiptDeliveredAt = receiptDeliveredAt;
            ReceiptEmailedAt = receiptEmailedAt;
        }

        // Derived from the contract and the month: the database itself refuses to record the same rent twice
        public static Guid CreateId(Guid contractId, string period)
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{contractId}/{period}"));
            return new Guid(hash.AsSpan(0, 16));
        }

        private void InitializeProperties(
            Guid contractId,
            Guid ownerId,
            Guid tenantId,
            Guid propertyId,
            string period,
            DateTimeOffset occupancyStart,
            DateTimeOffset occupancyEnd,
            decimal rent,
            decimal charges,
            decimal familyAllowanceFundAmount,
            DateTimeOffset paidAt
        )
        {
            if (contractId == Guid.Empty)
                throw new ArgumentException("ContractId cannot be empty.", nameof(contractId));

            if (ownerId == Guid.Empty)
                throw new ArgumentException("OwnerId cannot be empty.", nameof(ownerId));

            if (tenantId == Guid.Empty)
                throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));

            if (propertyId == Guid.Empty)
                throw new ArgumentException("PropertyId cannot be empty.", nameof(propertyId));

            if (!RentPeriod.TryParse(period, out var rentPeriod))
                throw new ArgumentException("Period must use the yyyy-MM format.", nameof(period));

            var startDay = DateOnly.FromDateTime(occupancyStart.Date);
            var endDay = DateOnly.FromDateTime(occupancyEnd.Date);
            if (startDay > endDay || startDay < rentPeriod.FirstDay || endDay > rentPeriod.LastDay)
                throw new ArgumentException("Occupancy dates must be within the period.", nameof(occupancyStart));

            if (rent <= 0)
                throw new ArgumentException("Rent must be greater than zero.", nameof(rent));

            if (charges < 0)
                throw new ArgumentException("Charges cannot be negative.", nameof(charges));

            if (familyAllowanceFundAmount < 0 || familyAllowanceFundAmount > rent + charges)
                throw new ArgumentException("FamilyAllowanceFundAmount must be between zero and the total rent.", nameof(familyAllowanceFundAmount));

            if (paidAt == default)
                throw new ArgumentException("PaidAt must be a valid date.", nameof(paidAt));

            ContractId = contractId;
            OwnerId = ownerId;
            TenantId = tenantId;
            PropertyId = propertyId;
            Period = rentPeriod.ToString();
            OccupancyStart = new DateTimeOffset(startDay.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            OccupancyEnd = new DateTimeOffset(endDay.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            Rent = rent;
            Charges = charges;
            FamilyAllowanceFundAmount = familyAllowanceFundAmount;
            PaidAt = paidAt;
        }
    }
}

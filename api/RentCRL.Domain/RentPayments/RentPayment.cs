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
        // Rent of the contract the amounts were copied from
        public Guid RentId { get; private set; }
        public RentPeriod Period { get; private set; }
        public DateOnly OccupancyStart { get; private set; }
        public DateOnly OccupancyEnd { get; private set; }
        public decimal Amount { get; private set; }
        public decimal Charges { get; private set; }
        public decimal FamilyAllowanceFundAmount { get; private set; }
        public DateTimeOffset PaidAt { get; private set; }
        // First time the tenant got the receipt, by email or by downloading it
        public DateTimeOffset? ReceiptDeliveredAt { get; private set; }
        // Last time the receipt was emailed to the tenant
        public DateTimeOffset? ReceiptEmailedAt { get; private set; }

        [JsonIgnore]
        public decimal Total => Amount + Charges;

        [JsonIgnore]
        public decimal TenantAmount => Total - FamilyAllowanceFundAmount;

        public RentPayment(
            Guid contractId,
            Guid ownerId,
            Guid tenantId,
            Guid propertyId,
            Guid rentId,
            RentPeriod period,
            DateOnly occupancyStart,
            DateOnly occupancyEnd,
            decimal amount,
            decimal charges,
            decimal familyAllowanceFundAmount,
            DateTimeOffset paidAt
        ) : base(CreateId(contractId, period), nameof(RentPayment))
        {
            InitializeProperties(contractId, ownerId, tenantId, propertyId, rentId, period, occupancyStart, occupancyEnd, amount, charges, familyAllowanceFundAmount, paidAt);
        }

        [JsonConstructor]
        public RentPayment(
            Guid id,
            Guid contractId,
            Guid ownerId,
            Guid tenantId,
            Guid propertyId,
            Guid rentId,
            RentPeriod period,
            DateOnly occupancyStart,
            DateOnly occupancyEnd,
            decimal amount,
            decimal charges,
            decimal familyAllowanceFundAmount,
            DateTimeOffset paidAt,
            DateTimeOffset? created,
            DateTimeOffset? modified,
            DateTimeOffset? receiptDeliveredAt = null,
            DateTimeOffset? receiptEmailedAt = null
        ) : base(id, nameof(RentPayment), created, modified)
        {
            InitializeProperties(contractId, ownerId, tenantId, propertyId, rentId, period, occupancyStart, occupancyEnd, amount, charges, familyAllowanceFundAmount, paidAt);
            ReceiptDeliveredAt = receiptDeliveredAt;
            ReceiptEmailedAt = receiptEmailedAt;
        }

        // Derived from the contract and the month: the database itself refuses to record the same rent twice
        public static Guid CreateId(Guid contractId, RentPeriod period)
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{contractId}/{period}"));
            return new Guid(hash.AsSpan(0, 16));
        }

        private void InitializeProperties(
            Guid contractId,
            Guid ownerId,
            Guid tenantId,
            Guid propertyId,
            Guid rentId,
            RentPeriod period,
            DateOnly occupancyStart,
            DateOnly occupancyEnd,
            decimal amount,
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

            if (rentId == Guid.Empty)
                throw new ArgumentException("RentId cannot be empty.", nameof(rentId));

            if (period == null)
                throw new ArgumentNullException(nameof(period));

            if (occupancyStart > occupancyEnd || occupancyStart < period.FirstDay || occupancyEnd > period.LastDay)
                throw new ArgumentException("Occupancy dates must be within the period.", nameof(occupancyStart));

            if (amount <= 0)
                throw new ArgumentException("Amount must be greater than zero.", nameof(amount));

            if (charges < 0)
                throw new ArgumentException("Charges cannot be negative.", nameof(charges));

            if (familyAllowanceFundAmount < 0 || familyAllowanceFundAmount > amount + charges)
                throw new ArgumentException("FamilyAllowanceFundAmount must be between zero and the total rent.", nameof(familyAllowanceFundAmount));

            if (paidAt == default)
                throw new ArgumentException("PaidAt must be a valid date.", nameof(paidAt));

            ContractId = contractId;
            OwnerId = ownerId;
            TenantId = tenantId;
            PropertyId = propertyId;
            RentId = rentId;
            Period = period;
            OccupancyStart = occupancyStart;
            OccupancyEnd = occupancyEnd;
            Amount = amount;
            Charges = charges;
            FamilyAllowanceFundAmount = familyAllowanceFundAmount;
            PaidAt = paidAt;
        }
    }
}

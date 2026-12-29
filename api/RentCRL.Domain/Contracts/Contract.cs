using Newtonsoft.Json;
using RentCRL.Domain.Base;
using RentCRL.Domain.PaymentAccounts;

namespace RentCRL.Domain.Contracts
{
    public class Contract : Entity
    {
        public Guid OwnerId { get; private set; }
        public Guid PropertyId { get; private set; }
        public Guid? TenantId { get; private set; }
        public string TenantEmail { get; private set; }
        // Monthly rent excluding charges
        public decimal Rent { get; private set; }
        // Monthly advance payment for service charges, adjusted yearly against actual costs
        public decimal Charges { get; private set; }
        public decimal Deposit { get; private set; }
        public decimal FamilyAllowanceFundAmount { get; private set; }
        // Rent, charges and housing aid that applied before each change, see RentHistory
        public List<PreviousRent> PreviousRents { get; private set; } = [];
        public DateTimeOffset StartDate { get; private set; }
        public DateTimeOffset? EndDate { get; private set; }
        public string Note { get; private set; }
        // Where the tenant pays the rent, once the owner has activated automatic collection
        public VirtualIban VirtualIban { get; private set; }
        // Date the tenant accepted the terms of use, which include electronic receipts: French law requires this express
        // agreement (article 21 of law no. 89-462). Null until the tenant accepts.
        public DateTimeOffset? ElectronicReceiptAcceptedAt { get; private set; }

        public Contract(
            Guid id,
            Guid ownerId,
            Guid propertyId,
            Guid? tenantId,
            string tenantEmail,
            decimal rent,
            decimal charges,
            decimal deposit,
            decimal familyAllowanceFundAmount,
            DateTimeOffset startDate,
            DateTimeOffset? endDate,
            string note
        ) : base(id, nameof(Contract))
        {
            InitializeProperties(ownerId, propertyId, tenantId, tenantEmail, rent, charges, deposit, familyAllowanceFundAmount, startDate, endDate, note);
        }

        [JsonConstructor]
        public Contract(
            Guid id,
            Guid ownerId,
            Guid propertyId,
            Guid? tenantId,
            string tenantEmail,
            decimal rent,
            decimal charges,
            decimal deposit,
            decimal familyAllowanceFundAmount,
            DateTimeOffset startDate,
            DateTimeOffset? endDate,
            string? note,
            DateTimeOffset? created,
            DateTimeOffset? modified,
            VirtualIban virtualIban = null,
            DateTimeOffset? electronicReceiptAcceptedAt = null,
            List<PreviousRent> previousRents = null
        ) : base(id, nameof(Contract), created, modified)
        {
            InitializeProperties(ownerId, propertyId, tenantId, tenantEmail, rent, charges, deposit, familyAllowanceFundAmount, startDate, endDate, note);
            VirtualIban = virtualIban;
            ElectronicReceiptAcceptedAt = electronicReceiptAcceptedAt;
            PreviousRents = previousRents ?? [];
        }

        private void InitializeProperties(
            Guid ownerId,
            Guid propertyId,
            Guid? tenantId,
            string tenantEmail,
            decimal rent,
            decimal charges,
            decimal deposit,
            decimal familyAllowanceFundAmount,
            DateTimeOffset startDate,
            DateTimeOffset? endDate,
            string note
        )
        {
            if (ownerId == Guid.Empty)
                throw new ArgumentException("OwnerId cannot be empty.", nameof(ownerId));

            if (propertyId == Guid.Empty)
                throw new ArgumentException("PropertyId cannot be empty.", nameof(propertyId));

            if (string.IsNullOrWhiteSpace(tenantEmail))
                throw new ArgumentException("TenantEmail cannot be null or empty.", nameof(tenantEmail));

            if (rent <= 0)
                throw new ArgumentException("Rent must be greater than zero.", nameof(rent));

            if (charges < 0)
                throw new ArgumentException("Charges cannot be negative.", nameof(charges));

            if (deposit < 0)
                throw new ArgumentException("Deposit cannot be negative.", nameof(deposit));

            if (familyAllowanceFundAmount < 0)
                throw new ArgumentException("FamilyAllowanceFundAmount cannot be negative.", nameof(familyAllowanceFundAmount));

            if (startDate == default)
                throw new ArgumentException("StartDate must be a valid date.", nameof(startDate));

            if (endDate.HasValue && endDate.Value < startDate)
                throw new ArgumentException("EndDate cannot be before StartDate.", nameof(endDate));

            OwnerId = ownerId;
            PropertyId = propertyId;
            TenantId = tenantId;
            TenantEmail = tenantEmail;
            Rent = rent;
            Charges = charges;
            Deposit = deposit;
            FamilyAllowanceFundAmount = familyAllowanceFundAmount;
            StartDate = startDate;
            EndDate = endDate;
            Note = note;
        }
    }
}
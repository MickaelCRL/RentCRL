using Newtonsoft.Json;
using RentCRL.Domain.Base;
using RentCRL.Domain.PaymentAccounts;
using RentCRL.Domain.RentPayments;

namespace RentCRL.Domain.Contracts
{
    public class Contract : Entity
    {
        public Guid OwnerId { get; private set; }
        public Guid PropertyId { get; private set; }
        public Guid? TenantId { get; private set; }
        public string TenantEmail { get; private set; }
        // Successive rents of the lease, oldest first: never empty, see RentHistory
        public IReadOnlyList<Rent> Rents { get; private set; }
        public decimal Deposit { get; private set; }
        public DateOnly StartDate { get; private set; }
        public DateOnly? EndDate { get; private set; }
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
            List<Rent> rents,
            decimal deposit,
            DateOnly startDate,
            DateOnly? endDate,
            string note
        ) : base(id, nameof(Contract))
        {
            InitializeProperties(ownerId, propertyId, tenantId, tenantEmail, rents, deposit, startDate, endDate, note);
        }

        [JsonConstructor]
        public Contract(
            Guid id,
            Guid ownerId,
            Guid propertyId,
            Guid? tenantId,
            string tenantEmail,
            List<Rent> rents,
            decimal deposit,
            DateOnly startDate,
            DateOnly? endDate,
            string? note,
            DateTimeOffset? created,
            DateTimeOffset? modified,
            VirtualIban virtualIban = null,
            DateTimeOffset? electronicReceiptAcceptedAt = null
        ) : base(id, nameof(Contract), created, modified)
        {
            InitializeProperties(ownerId, propertyId, tenantId, tenantEmail, rents, deposit, startDate, endDate, note);
            VirtualIban = virtualIban;
            ElectronicReceiptAcceptedAt = electronicReceiptAcceptedAt;
        }

        private void InitializeProperties(
            Guid ownerId,
            Guid propertyId,
            Guid? tenantId,
            string tenantEmail,
            List<Rent> rents,
            decimal deposit,
            DateOnly startDate,
            DateOnly? endDate,
            string note
        )
        {
            if (ownerId == Guid.Empty)
                throw new ArgumentException("OwnerId cannot be empty.", nameof(ownerId));

            if (propertyId == Guid.Empty)
                throw new ArgumentException("PropertyId cannot be empty.", nameof(propertyId));

            if (tenantId == ownerId)
                throw new ArgumentException("The owner cannot be their own tenant.", nameof(tenantId));

            if (string.IsNullOrWhiteSpace(tenantEmail))
                throw new ArgumentException("TenantEmail cannot be null or empty.", nameof(tenantEmail));

            if (deposit < 0)
                throw new ArgumentException("Deposit cannot be negative.", nameof(deposit));

            if (startDate == default)
                throw new ArgumentException("StartDate must be a valid date.", nameof(startDate));

            if (endDate.HasValue && endDate.Value < startDate)
                throw new ArgumentException("EndDate cannot be before StartDate.", nameof(endDate));

            var orderedRents = (rents ?? []).OrderBy(r => r.EffectiveFrom).ToList();
            if (orderedRents.Count == 0 || orderedRents[0].EffectiveFrom != RentPeriod.From(startDate))
                throw new ArgumentException("The first rent must apply from the first month of the lease.", nameof(rents));

            if (orderedRents.DistinctBy(r => r.EffectiveFrom).Count() != orderedRents.Count)
                throw new ArgumentException("Only one rent can apply from a given month.", nameof(rents));

            OwnerId = ownerId;
            PropertyId = propertyId;
            TenantId = tenantId;
            TenantEmail = tenantEmail;
            Rents = orderedRents;
            Deposit = deposit;
            StartDate = startDate;
            EndDate = endDate;
            Note = note;
        }
    }
}
using Newtonsoft.Json;
using RentCRL.Domain.Base;
using System.Security.Cryptography;
using System.Text;

namespace RentCRL.Domain.BankTransfers
{
    // Money received by an owner on one of their virtual IBANs
    public class BankTransfer : Entity
    {
        public Guid OwnerId { get; private set; }
        // Contract the IBAN was issued for, null for the family allowance fund
        public Guid? ContractId { get; private set; }
        public BankTransferSource Source { get; private set; }
        public string TransactionId { get; private set; }
        public decimal Amount { get; private set; }
        public string Reference { get; private set; }
        public string SenderName { get; private set; }
        public string SenderIbanLast4 { get; private set; }
        public DateTimeOffset ReceivedAt { get; private set; }
        // Empty when the amount matches no expected rent: the owner has to look at it
        public List<TransferAllocation> Allocations { get; private set; }
        public bool IsReviewed { get; private set; }

        [JsonIgnore]
        public bool NeedsReview => Allocations.Count == 0 && !IsReviewed;

        // Money above the rents it pays
        [JsonIgnore]
        public decimal UnallocatedAmount => Allocations.Count == 0 ? 0 : Amount - Allocations.Sum(a => a.Amount);

        public BankTransfer(
            Guid ownerId,
            Guid? contractId,
            BankTransferSource source,
            string transactionId,
            decimal amount,
            string reference,
            string senderName,
            string senderIbanLast4,
            DateTimeOffset receivedAt,
            List<TransferAllocation> allocations
        ) : base(CreateId(transactionId), nameof(BankTransfer))
        {
            InitializeProperties(ownerId, contractId, source, transactionId, amount, reference, senderName, senderIbanLast4, receivedAt, allocations);
        }

        [JsonConstructor]
        public BankTransfer(
            Guid id,
            Guid ownerId,
            Guid? contractId,
            BankTransferSource source,
            string transactionId,
            decimal amount,
            string reference,
            string senderName,
            string senderIbanLast4,
            DateTimeOffset receivedAt,
            List<TransferAllocation> allocations,
            bool isReviewed,
            DateTimeOffset? created,
            DateTimeOffset? modified
        ) : base(id, nameof(BankTransfer), created, modified)
        {
            InitializeProperties(ownerId, contractId, source, transactionId, amount, reference, senderName, senderIbanLast4, receivedAt, allocations);
            IsReviewed = isReviewed;
        }

        // Derived from the provider's transaction: the database itself refuses to store the same transfer twice
        public static Guid CreateId(string transactionId)
        {
            if (string.IsNullOrWhiteSpace(transactionId))
                throw new ArgumentException("TransactionId cannot be null or empty.", nameof(transactionId));

            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(transactionId));
            return new Guid(hash.AsSpan(0, 16));
        }

        private void InitializeProperties(
            Guid ownerId,
            Guid? contractId,
            BankTransferSource source,
            string transactionId,
            decimal amount,
            string reference,
            string senderName,
            string senderIbanLast4,
            DateTimeOffset receivedAt,
            List<TransferAllocation> allocations
        )
        {
            if (ownerId == Guid.Empty)
                throw new ArgumentException("OwnerId cannot be empty.", nameof(ownerId));

            if (amount <= 0)
                throw new ArgumentException("Amount must be greater than zero.", nameof(amount));

            if (receivedAt == default)
                throw new ArgumentException("ReceivedAt must be a valid date.", nameof(receivedAt));

            OwnerId = ownerId;
            ContractId = contractId;
            Source = source;
            TransactionId = transactionId;
            Amount = amount;
            Reference = reference;
            SenderName = senderName;
            SenderIbanLast4 = senderIbanLast4;
            ReceivedAt = receivedAt;
            Allocations = allocations ?? [];
        }
    }
}

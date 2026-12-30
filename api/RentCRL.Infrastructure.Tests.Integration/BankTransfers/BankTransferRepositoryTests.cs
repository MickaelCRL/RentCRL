using Microsoft.Azure.Cosmos;
using Newtonsoft.Json.Linq;
using RentCRL.Domain.BankTransfers;
using RentCRL.Domain.RentPayments;
using RentCRL.Infrastructure.BankTransfers;
using Serilog;
using Shouldly;

namespace RentCRL.Infrastructure.Tests.Integration.BankTransfers
{
    public class BankTransferRepositoryTests : BaseTests
    {
        private BankTransferRepository _bankTransferRepository;

        [SetUp]
        public async Task SetUp()
        {
            await BaseSetUp();
            var silentLogger = new LoggerConfiguration().CreateLogger();
            _bankTransferRepository = new BankTransferRepository(_cosmosDbTestEnvironment.Settings, _cosmosDbTestEnvironment.Client, silentLogger);
        }

        private static BankTransfer CreateTransfer(Guid ownerId, string transactionId)
        {
            var contractId = Guid.NewGuid();
            return new BankTransfer(
                ownerId, contractId, BankTransferSource.FamilyAllowanceFund, transactionId, 650.5m, "LOYER", "Paul Durand", "1234",
                new DateTimeOffset(2026, 2, 3, 9, 0, 0, TimeSpan.Zero), [new TransferAllocation(contractId, new RentPeriod(2026, 2), 650.5m)]);
        }

        [Test]
        public async Task AddIfNotExistsAsync_SameTransactionTwice_KeepsTheFirstOne()
        {
            var ownerId = Guid.NewGuid();
            var first = CreateTransfer(ownerId, "ccsbtxn_1");

            await _bankTransferRepository.AddIfNotExistsAsync(first);
            var result = await _bankTransferRepository.AddIfNotExistsAsync(CreateTransfer(ownerId, "ccsbtxn_1"));

            result.ShouldBeEquivalentTo(first);
            (await _bankTransferRepository.GetByOwnerIdAsync(ownerId)).ShouldHaveSingleItem();
        }

        [Test]
        public async Task AllocateAsync_TransferExists_StoresAllocations()
        {
            var transfer = await _bankTransferRepository.AddIfNotExistsAsync(CreateTransfer(Guid.NewGuid(), "ccsbtxn_3"));
            var allocation = new TransferAllocation(Guid.NewGuid(), new RentPeriod(2026, 4), 600m);

            await _bankTransferRepository.AllocateAsync(transfer.Id, [allocation]);

            (await _bankTransferRepository.GetByIdAsync(transfer.Id)).Allocations.ShouldBe([allocation]);
        }

        [Test]
        public async Task AddIfNotExistsAsync_StoresSourceAndPeriodAsText()
        {
            var transfer = await _bankTransferRepository.AddIfNotExistsAsync(CreateTransfer(Guid.NewGuid(), "ccsbtxn_4"));

            var id = transfer.Id.ToString();
            var document = (await _cosmosDbTestEnvironment.GetEntitiesContainer().ReadItemAsync<JObject>(id, new PartitionKey(id))).Resource;
            document["source"].Value<string>().ShouldBe("FamilyAllowanceFund");
            document["allocations"][0]["period"].Value<string>().ShouldBe("2026-02");
        }

        [Test]
        public async Task MarkAsReviewedAsync_TransferExists_IsReviewed()
        {
            var transfer = await _bankTransferRepository.AddIfNotExistsAsync(CreateTransfer(Guid.NewGuid(), "ccsbtxn_2"));

            await _bankTransferRepository.MarkAsReviewedAsync(transfer.Id);

            (await _bankTransferRepository.GetByIdAsync(transfer.Id)).IsReviewed.ShouldBeTrue();
        }
    }
}

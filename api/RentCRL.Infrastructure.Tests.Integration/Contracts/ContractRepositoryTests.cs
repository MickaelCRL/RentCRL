using Microsoft.Azure.Cosmos;
using Newtonsoft.Json.Linq;
using AutoFixture.NUnit3;
using RentCRL.Domain.Contracts;
using RentCRL.Domain.RentPayments;
using RentCRL.Infrastructure.Contracts;
using RentCRL.Tests.Utils;
using Serilog;
using Shouldly;

namespace RentCRL.Infrastructure.Tests.Integration.Contracts
{
    public class ContractRepositoryTests : BaseTests
    {
        private ContractRepository _contractRepository;

        [SetUp]
        public async Task Setup()
        {
            await BaseSetUp();
            var silentLogger = new LoggerConfiguration().CreateLogger();
            _contractRepository = new ContractRepository(_cosmosDbTestEnvironment.Settings, _cosmosDbTestEnvironment.Client, silentLogger);
        }

        [Test, AutoData]
        public async Task GetContractsByOwnerIdAsync_ContractExists_ReturnsContracts(Guid ownerId)
        {
            var unrelatedContract1 = ContractBuilder.Build().Create();
            var unrelatedContract2 = ContractBuilder.Build().Create();

            var expectedContract1 = ContractBuilder.Build()
                .WithOwnerId(ownerId)
                .Create();

            var expectedContract2 = ContractBuilder.Build()
                .WithOwnerId(ownerId)
                .Create();

            var expectedResult = new List<Contract> { expectedContract1, expectedContract2 };

            var container = _cosmosDbTestEnvironment.GetEntitiesContainer();

            await container.CreateItemAsync(unrelatedContract1);
            await container.CreateItemAsync(unrelatedContract2);
            await container.CreateItemAsync(expectedContract1);
            await container.CreateItemAsync(expectedContract2);

            var result = await _contractRepository.GetContractsByOwnerIdAsync(ownerId);

            result.ShouldBeEquivalentTo(expectedResult);
        }

        [Test, AutoData]
        public async Task GetContractsByOwnerIdAsync_ContractNotExist_ReturnsListEmpty(Guid ownerId)
        {
            var result = await _contractRepository.GetContractsByOwnerIdAsync(ownerId);

            result.ShouldBeEmpty();
        }

        [Test, AutoData]
        public async Task GetContractsByPropertyIdAsync_ContractExists_ReturnsContracts(Guid propertyId)
        {
            var unrelatedContract = ContractBuilder.Build().Create();
            var expectedContract = ContractBuilder.Build()
                .WithPropertyId(propertyId)
                .Create();

            var container = _cosmosDbTestEnvironment.GetEntitiesContainer();

            await container.CreateItemAsync(unrelatedContract);
            await container.CreateItemAsync(expectedContract);

            var result = await _contractRepository.GetContractsByPropertyIdAsync(propertyId);

            result.ShouldBeEquivalentTo(new List<Contract> { expectedContract });
        }

        [Test]
        public async Task GetPendingContractsByTenantEmailAsync_IgnoresCaseAndAcceptedContracts()
        {
            var pending = ContractBuilder.Build().WithTenantId(null).WithTenantEmail("Tenant.Pending@Example.com").Create();
            var accepted = ContractBuilder.Build().WithTenantId(Guid.NewGuid()).WithTenantEmail("tenant.pending@example.com").Create();
            var unrelated = ContractBuilder.Build().WithTenantId(null).Create();
            var container = _cosmosDbTestEnvironment.GetEntitiesContainer();
            await container.CreateItemAsync(pending);
            await container.CreateItemAsync(accepted);
            await container.CreateItemAsync(unrelated);

            var result = await _contractRepository.GetPendingContractsByTenantEmailAsync("tenant.pending@example.com");

            result.ShouldHaveSingleItem().Id.ShouldBe(pending.Id);
        }

        // The database must be readable without the code: camelCase names, enums and months as text, days without time
        [Test]
        public async Task UpdateContractAsync_ContractExists_StoresReadableValues()
        {
            var contract = ContractBuilder.Build().WithDates(new DateOnly(2026, 1, 15), null).Create();
            await _cosmosDbTestEnvironment.GetEntitiesContainer().CreateItemAsync(contract);
            var newRent = new Rent(Guid.NewGuid(), new RentPeriod(2026, 7), 900.5m, 60m, 0m, RentChangeReason.Revision);

            await _contractRepository.UpdateContractAsync(contract.Id, "new@example.com", [contract.Rents[0], newRent], 800m, new DateOnly(2027, 6, 30), "note");

            var stringId = contract.Id.ToString();
            var document = (await _cosmosDbTestEnvironment.GetEntitiesContainer().ReadItemAsync<JObject>(stringId, new PartitionKey(stringId))).Resource;
            document.Descendants().OfType<JProperty>().ShouldAllBe(p => !char.IsUpper(p.Name[0]));
            document["startDate"].Value<string>().ShouldBe("2026-01-15");
            document["endDate"].Value<string>().ShouldBe("2027-06-30");
            document["rents"].Select(r => $"{r["effectiveFrom"]} {r["reason"]}").ShouldBe(["2026-01 Initial", "2026-07 Revision"]);
            document["rents"][1]["amount"].Value<decimal>().ShouldBe(900.5m);
        }

        [Test]
        public async Task UpdateContractAsync_ContractExists_UpdatesOnlyEditableFields()
        {
            var contract = ContractBuilder.Build().WithDates(new DateOnly(2026, 1, 15), null).Create();
            var endDate = new DateOnly(2027, 6, 30);
            List<Rent> rents = [contract.Rents[0], new Rent(Guid.NewGuid(), new RentPeriod(2026, 7), 900.5m, 60m, 100m, RentChangeReason.Revision)];
            await _cosmosDbTestEnvironment.GetEntitiesContainer().CreateItemAsync(contract);

            await _contractRepository.UpdateContractAsync(contract.Id, "new@example.com", rents, 800m, endDate, "note");

            var result = await _contractRepository.GetByIdAsync(contract.Id);
            result.TenantEmail.ShouldBe("new@example.com");
            result.Rents.ShouldBe(rents);
            result.Deposit.ShouldBe(800m);
            result.EndDate.ShouldBe(endDate);
            result.Note.ShouldBe("note");
            result.OwnerId.ShouldBe(contract.OwnerId);
            result.PropertyId.ShouldBe(contract.PropertyId);
            result.TenantId.ShouldBe(contract.TenantId);
            result.StartDate.ShouldBe(contract.StartDate);
        }

        [Test]
        public async Task AcceptElectronicReceiptAsync_ContractExists_StoresDate()
        {
            var contract = ContractBuilder.Build().Create();
            var acceptedAt = new DateTimeOffset(2026, 3, 10, 9, 0, 0, TimeSpan.Zero);
            await _cosmosDbTestEnvironment.GetEntitiesContainer().CreateItemAsync(contract);

            await _contractRepository.AcceptElectronicReceiptAsync(contract.Id, acceptedAt);
            (await _contractRepository.GetByIdAsync(contract.Id)).ElectronicReceiptAcceptedAt.ShouldBe(acceptedAt);
        }

        [Test]
        public async Task UpdateContractAsync_EndDateIsNull_RemovesEndDate()
        {
            var contract = ContractBuilder.Build().Create();
            await _cosmosDbTestEnvironment.GetEntitiesContainer().CreateItemAsync(contract);

            await _contractRepository.UpdateContractAsync(contract.Id, contract.TenantEmail, contract.Rents.ToList(), 800m, null, string.Empty);

            var result = await _contractRepository.GetByIdAsync(contract.Id);
            result.EndDate.ShouldBeNull();
        }
    }
}

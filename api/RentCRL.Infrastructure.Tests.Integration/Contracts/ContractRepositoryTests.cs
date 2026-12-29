using AutoFixture.NUnit3;
using RentCRL.Domain.Contracts;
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
        public async Task UpdateContractAsync_ContractExists_UpdatesOnlyEditableFields()
        {
            var contract = ContractBuilder.Build().Create();
            var endDate = new DateTimeOffset(2027, 6, 30, 0, 0, 0, TimeSpan.Zero);
            var previousRent = new PreviousRent("2026-12", 800.5m, 50m, 0m);
            await _cosmosDbTestEnvironment.GetEntitiesContainer().CreateItemAsync(contract);

            await _contractRepository.UpdateContractAsync(contract.Id, "new@example.com", 900.5m, 60m, 800m, 100m, [previousRent], endDate, "note");

            var result = await _contractRepository.GetByIdAsync(contract.Id);
            result.TenantEmail.ShouldBe("new@example.com");
            result.Rent.ShouldBe(900.5m);
            result.Charges.ShouldBe(60m);
            result.Deposit.ShouldBe(800m);
            result.FamilyAllowanceFundAmount.ShouldBe(100m);
            result.PreviousRents.ShouldBe([previousRent]);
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

            await _contractRepository.UpdateContractAsync(contract.Id, contract.TenantEmail, 900m, 60m, 800m, 0m, [], null, string.Empty);

            var result = await _contractRepository.GetByIdAsync(contract.Id);
            result.EndDate.ShouldBeNull();
        }
    }
}

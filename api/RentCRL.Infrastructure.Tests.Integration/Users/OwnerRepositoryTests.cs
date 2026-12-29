using RentCRL.Domain;
using RentCRL.Domain.PaymentAccounts;
using AutoFixture;
using RentCRL.Domain.Users;
using RentCRL.Infrastructure.Users;
using RentCRL.Tests.Utils;
using Serilog;
using Shouldly;

namespace RentCRL.Infrastructure.Tests.Integration.Users
{
    public class OwnerRepositoryTests : BaseTests
    {
        private Fixture _fixture;
        private OwnerRepository _ownerRepository;

        [SetUp]
        public async Task SetUp()
        {
            await BaseSetUp();
            _fixture = new Fixture();
            var silentLogger = new LoggerConfiguration().CreateLogger();
            _ownerRepository = new OwnerRepository(_cosmosDbTestEnvironment.Settings, _cosmosDbTestEnvironment.Client, silentLogger);
        }

        [Test]
        public async Task GetByEmailAsync_OwnerExists_ReturnsOwner()
        {
            var email = _fixture.CreateEmail();

            var unrelatedOwner1 = OwnerBuilder.Build().Create();
            var unrelatedOwner2 = OwnerBuilder.Build().Create();
            var expectedOwner = OwnerBuilder.Build()
                .WithEmail(email)
                .Create();

            var container = _cosmosDbTestEnvironment.GetEntitiesContainer();

            await container.CreateItemAsync(unrelatedOwner1);
            await container.CreateItemAsync(unrelatedOwner2);
            await container.CreateItemAsync(expectedOwner);

            var result = await _ownerRepository.GetByEmailAsync(email);

            result.ShouldBeEquivalentTo(expectedOwner);
        }

        [Test]
        public async Task GetByEmailAsync_EntityTypeIsNotOwner_ReturnsNull()
        {
            var email = _fixture.CreateEmail();

            var unrelatedOwner1 = OwnerBuilder.Build().Create();
            var unrelatedOwner2 = OwnerBuilder.Build().Create();
            var expectedOwner = UserBuilder.Build()
                .WithEmail(email)
                .WithUsertype(nameof(Tenant))
                .Create();

            var container = _cosmosDbTestEnvironment.GetEntitiesContainer();

            await container.CreateItemAsync(unrelatedOwner1);
            await container.CreateItemAsync(unrelatedOwner2);
            await container.CreateItemAsync(expectedOwner);

            var result = await _ownerRepository.GetByEmailAsync(email);

            result.ShouldBeNull();
        }

        [Test]
        public async Task GetByEmailAsync_OwnerNotExist_ReturnsNull()
        {
            var email = _fixture.CreateEmail();

            var result = await _ownerRepository.GetByEmailAsync(email);

            result.ShouldBeNull();
        }

        [Test]
        public async Task UpdateOwnerAsync_OwnerExists_UpdatesProfile()
        {
            var owner = OwnerBuilder.Build().Create();
            var address = new Address("12 rue", null, "69000", "Lyon", "France");
            await _cosmosDbTestEnvironment.GetEntitiesContainer().CreateItemAsync(owner);

            await _ownerRepository.UpdateOwnerAsync(owner.Id, "Jeanne", "Martin", "+33612345678", address, "SCI Les Lilas", "123456789", "Lyon");

            var result = await _ownerRepository.GetByIdAsync(owner.Id);
            result.FirstName.ShouldBe("Jeanne");
            result.LastName.ShouldBe("Martin");
            result.PhoneNumber.ShouldBe("+33612345678");
            result.Address.ShouldBe(address);
            result.CompanyName.ShouldBe("SCI Les Lilas");
            result.Siren.ShouldBe("123456789");
            result.TradeRegisterCity.ShouldBe("Lyon");
            result.Email.ShouldBe(owner.Email);
            result.Auth0Id.ShouldBe(owner.Auth0Id);
        }

        [Test]
        public async Task AssignPaymentAccountAsync_OwnerExists_KeptWhenProfileIsUpdated()
        {
            var owner = OwnerBuilder.Build().Create();
            await _cosmosDbTestEnvironment.GetEntitiesContainer().CreateItemAsync(owner);

            await _ownerRepository.AssignPaymentAccountAsync(owner.Id, "acct_123");
            await _ownerRepository.UpdateOwnerAsync(owner.Id, "Jeanne", "Martin", "+33612345678", owner.Address, null, null, null);

            var result = await _ownerRepository.GetByIdAsync(owner.Id);
            result.PaymentAccountId.ShouldBe("acct_123");

            await _ownerRepository.AssignPaymentAccountAsync(owner.Id, null);
            (await _ownerRepository.GetByIdAsync(owner.Id)).PaymentAccountId.ShouldBeNull();
        }

        [Test]
        public async Task AssignFamilyAllowanceFundIbanAsync_OwnerFoundByPaymentAccount_ReturnsIban()
        {
            var owner = OwnerBuilder.Build().Create();
            var iban = new VirtualIban("cus_1", "FR7630001007941234567890185", "TESTFRPP", "SCI Les Lilas", new DateTimeOffset(2026, 1, 10, 0, 0, 0, TimeSpan.Zero));
            await _cosmosDbTestEnvironment.GetEntitiesContainer().CreateItemAsync(owner);

            await _ownerRepository.AssignPaymentAccountAsync(owner.Id, "acct_456");
            await _ownerRepository.AssignFamilyAllowanceFundIbanAsync(owner.Id, iban);

            var result = await _ownerRepository.GetByPaymentAccountIdAsync("acct_456");
            result.Id.ShouldBe(owner.Id);
            result.FamilyAllowanceFundIban.ShouldBe(iban);
            (await _ownerRepository.GetByPaymentAccountIdAsync("acct_unknown")).ShouldBeNull();
        }
    }
}

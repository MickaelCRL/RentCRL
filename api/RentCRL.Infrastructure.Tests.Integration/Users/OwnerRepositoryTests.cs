using RentCRL.Domain;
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

            await _ownerRepository.UpdateOwnerAsync(owner.Id, "Jeanne", "Martin", "+33612345678", address);

            var result = await _ownerRepository.GetByIdAsync(owner.Id);
            result.FirstName.ShouldBe("Jeanne");
            result.LastName.ShouldBe("Martin");
            result.PhoneNumber.ShouldBe("+33612345678");
            result.Address.ShouldBe(address);
            result.Email.ShouldBe(owner.Email);
            result.Auth0Id.ShouldBe(owner.Auth0Id);
        }
    }
}

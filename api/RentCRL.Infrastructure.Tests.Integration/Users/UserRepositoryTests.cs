using AutoFixture;
using Microsoft.Azure.Cosmos;
using Newtonsoft.Json.Linq;
using RentCRL.Domain;
using RentCRL.Domain.PaymentAccounts;
using RentCRL.Domain.Users;
using RentCRL.Infrastructure.Users;
using RentCRL.Tests.Utils;
using Serilog;
using Shouldly;
using User = RentCRL.Domain.Users.User;

namespace RentCRL.Infrastructure.Tests.Integration.Users
{
    public class UserRepositoryTests : BaseTests
    {
        private Fixture _fixture;
        private UserRepository _userRepository;

        [SetUp]
        public async Task Setup()
        {
            await BaseSetUp();

            _fixture = new Fixture();
            var silentLogger = new LoggerConfiguration().CreateLogger();
            _userRepository = new UserRepository(_cosmosDbTestEnvironment.Settings, _cosmosDbTestEnvironment.Client, silentLogger);
        }

        private async Task<User> StoreAsync(User user)
        {
            await _cosmosDbTestEnvironment.GetEntitiesContainer().CreateItemAsync(user);
            return user;
        }

        private async Task<JObject> ReadDocumentAsync(Guid id)
        {
            var response = await _cosmosDbTestEnvironment.GetEntitiesContainer().ReadItemAsync<JObject>(id.ToString(), new PartitionKey(id.ToString()));
            return response.Resource;
        }

        [Test]
        public async Task GetByEmailAsync_UserExists_ReturnsUserWithRolesAndProfile()
        {
            await StoreAsync(TenantBuilder.Build().Create());
            var tenant = await StoreAsync(TenantBuilder.Build().Create());
            var owner = await StoreAsync(OwnerBuilder.Build().WithCompany("SCI Les Lilas", "123456789").WithTenantRole().Create());
            var newUser = await StoreAsync(UserBuilder.Build().Create());

            (await _userRepository.GetByEmailAsync(tenant.Email)).ShouldBeEquivalentTo(tenant);
            (await _userRepository.GetByEmailAsync(owner.Email)).ShouldBeEquivalentTo(owner);
            (await _userRepository.GetByEmailAsync(newUser.Email)).ShouldBeEquivalentTo(newUser);
        }

        [Test]
        public async Task GetByEmailAsync_UserDoesNotExist_ReturnsNull()
        {
            var result = await _userRepository.GetByEmailAsync(_fixture.CreateEmail());

            result.ShouldBeNull();
        }

        [Test]
        public async Task GetByIdsAsync_UsersExist_ReturnsRequestedUsers()
        {
            await StoreAsync(TenantBuilder.Build().Create());
            var expectedTenant = await StoreAsync(TenantBuilder.Build().Create());

            var result = await _userRepository.GetByIdsAsync([expectedTenant.Id]);

            result.ShouldBeEquivalentTo(new List<User> { expectedTenant });
        }

        [Test]
        public async Task UpdateUserAsync_UserExists_UpdatesProfileAndModified()
        {
            var tenant = await StoreAsync(TenantBuilder.Build().Create());

            await _userRepository.UpdateUserAsync(tenant.Id, "Paul", "Durand", "+33612345678");

            var result = await _userRepository.GetByIdAsync(tenant.Id);
            result.FirstName.ShouldBe("Paul");
            result.LastName.ShouldBe("Durand");
            result.PhoneNumber.ShouldBe("+33612345678");
            result.Email.ShouldBe(tenant.Email);
            result.Created.ShouldBe(tenant.Created);
            result.Modified.ShouldNotBeNull();
        }

        [Test]
        public async Task AddTenantRoleAsync_UserIsOwner_KeepsOwnerProfile()
        {
            var owner = await StoreAsync(OwnerBuilder.Build().Create());

            await _userRepository.AddTenantRoleAsync(owner.Id);

            var result = await _userRepository.GetByIdAsync(owner.Id);
            result.Roles.ShouldBe([Role.Owner, Role.Tenant]);
            result.OwnerProfile.ShouldBe(owner.OwnerProfile);
        }

        [Test]
        public async Task AddOwnerProfileAsync_UserIsTenant_StoresReadableRolesAndProfile()
        {
            var tenant = await StoreAsync(TenantBuilder.Build().Create());
            var ownerProfile = new OwnerProfile(_fixture.CreateAddress(), new Company("SCI Les Lilas", "123456789", "Lyon"));

            await _userRepository.AddOwnerProfileAsync(tenant.Id, "Jeanne", "Martin", "+33612345678", ownerProfile);

            var result = await _userRepository.GetByIdAsync(tenant.Id);
            result.FirstName.ShouldBe("Jeanne");
            result.OwnerProfile.ShouldBe(ownerProfile);

            var document = await ReadDocumentAsync(tenant.Id);
            document["roles"].Values<string>().ShouldBe(["Tenant", "Owner"]);
            document["entityType"].Value<string>().ShouldBe("User");
            document["ownerProfile"]["company"]["name"].Value<string>().ShouldBe("SCI Les Lilas");
            document.Descendants().OfType<JProperty>().ShouldAllBe(p => !char.IsUpper(p.Name[0]));
        }

        [Test]
        public async Task UpdateOwnerAsync_OwnerExists_UpdatesProfile()
        {
            var owner = await StoreAsync(OwnerBuilder.Build().Create());
            var address = new Address("12 rue", null, "69000", "Lyon", "France");
            var company = new Company("SCI Les Lilas", "123456789", "Lyon");

            await _userRepository.UpdateOwnerAsync(owner.Id, "Jeanne", "Martin", "+33612345678", address, company);

            var result = await _userRepository.GetByIdAsync(owner.Id);
            result.FirstName.ShouldBe("Jeanne");
            result.LastName.ShouldBe("Martin");
            result.PhoneNumber.ShouldBe("+33612345678");
            result.OwnerProfile.Address.ShouldBe(address);
            result.OwnerProfile.Company.ShouldBe(company);
            result.Email.ShouldBe(owner.Email);
            result.Auth0Id.ShouldBe(owner.Auth0Id);
        }

        [Test]
        public async Task AssignPaymentAccountAsync_OwnerExists_KeptWhenProfileIsUpdated()
        {
            var owner = await StoreAsync(OwnerBuilder.Build().Create());

            await _userRepository.AssignPaymentAccountAsync(owner.Id, "acct_123");
            await _userRepository.UpdateOwnerAsync(owner.Id, "Jeanne", "Martin", "+33612345678", owner.OwnerProfile.Address, null);

            var result = await _userRepository.GetByIdAsync(owner.Id);
            result.OwnerProfile.PaymentAccountId.ShouldBe("acct_123");

            await _userRepository.AssignPaymentAccountAsync(owner.Id, null);
            (await _userRepository.GetByIdAsync(owner.Id)).OwnerProfile.PaymentAccountId.ShouldBeNull();
        }

        [Test]
        public async Task AssignFamilyAllowanceFundIbanAsync_OwnerFoundByPaymentAccount_ReturnsIban()
        {
            var owner = await StoreAsync(OwnerBuilder.Build().Create());
            await StoreAsync(TenantBuilder.Build().Create());
            var iban = new VirtualIban("cus_1", "FR7630001007941234567890185", "TESTFRPP", "SCI Les Lilas", new DateTimeOffset(2026, 1, 10, 0, 0, 0, TimeSpan.Zero));

            await _userRepository.AssignPaymentAccountAsync(owner.Id, "acct_456");
            await _userRepository.AssignFamilyAllowanceFundIbanAsync(owner.Id, iban);

            var result = await _userRepository.GetByPaymentAccountIdAsync("acct_456");
            result.Id.ShouldBe(owner.Id);
            result.OwnerProfile.FamilyAllowanceFundIban.ShouldBe(iban);
            (await _userRepository.GetByPaymentAccountIdAsync("acct_unknown")).ShouldBeNull();
        }
    }
}

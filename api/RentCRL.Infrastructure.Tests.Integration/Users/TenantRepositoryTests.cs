using RentCRL.Domain.Users;
using RentCRL.Infrastructure.Users;
using RentCRL.Tests.Utils;
using Serilog;
using Shouldly;

namespace RentCRL.Infrastructure.Tests.Integration.Users
{
    public class TenantRepositoryTests : BaseTests
    {
        private TenantRepository _tenantRepository;

        [SetUp]
        public async Task SetUp()
        {
            await BaseSetUp();
            var silentLogger = new LoggerConfiguration().CreateLogger();
            _tenantRepository = new TenantRepository(_cosmosDbTestEnvironment.Settings, _cosmosDbTestEnvironment.Client, silentLogger);
        }

        [Test]
        public async Task GetByIdsAsync_TenantsExist_ReturnsRequestedTenants()
        {
            var unrelatedTenant = TenantBuilder.Build().Create();
            var expectedTenant = TenantBuilder.Build().Create();
            var container = _cosmosDbTestEnvironment.GetEntitiesContainer();

            await container.CreateItemAsync(unrelatedTenant);
            await container.CreateItemAsync(expectedTenant);

            var result = await _tenantRepository.GetByIdsAsync([expectedTenant.Id]);

            result.ShouldBeEquivalentTo(new List<Tenant> { expectedTenant });
        }

        [Test]
        public async Task UpdateTenantAsync_TenantExists_UpdatesProfile()
        {
            var tenant = TenantBuilder.Build().Create();
            await _cosmosDbTestEnvironment.GetEntitiesContainer().CreateItemAsync(tenant);

            await _tenantRepository.UpdateTenantAsync(tenant.Id, "Paul", "Durand", "+33612345678");

            var result = await _tenantRepository.GetByIdAsync(tenant.Id);
            result.FirstName.ShouldBe("Paul");
            result.LastName.ShouldBe("Durand");
            result.PhoneNumber.ShouldBe("+33612345678");
            result.Email.ShouldBe(tenant.Email);
        }
    }
}

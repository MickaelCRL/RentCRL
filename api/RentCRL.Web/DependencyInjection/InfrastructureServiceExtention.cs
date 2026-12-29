using RentCRL.Domain.RentPayments;
using RentCRL.Infrastructure.RentPayments;
using Microsoft.Azure.Cosmos;
using RentCRL.Domain.BankTransfers;
using RentCRL.Domain.Emails;
using RentCRL.Domain.Base;
using RentCRL.Domain.Contracts;
using RentCRL.Domain.Properties;
using RentCRL.Domain.Users;
using RentCRL.Infrastructure.BankTransfers;
using RentCRL.Infrastructure.Base;
using RentCRL.Infrastructure.Contracts;
using RentCRL.Infrastructure.Database;
using RentCRL.Domain.PaymentAccounts;
using RentCRL.Infrastructure.Emails;
using RentCRL.Infrastructure.PaymentAccounts;
using RentCRL.Infrastructure.Properties;
using RentCRL.Infrastructure.Users;

namespace RentCRL.Web.DependencyInjection
{
    public static class InfrastructureServiceExtention 
    {
        public static void RegisterInfrastructureServices(this WebApplicationBuilder builder)
        {
            var services = builder.Services;

            AddDatabaseConnection(builder);

            services.AddTransient<CosmosDbCreator>();
            services.AddScoped<IGuidProvider, GuidProvider>();
            services.AddSingleton<IDateTimeProvider, DateTimeProvider>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IOwnerRepository, OwnerRepository>();
            services.AddScoped<IPropertyRepository, PropertyRepository>();
            services.AddScoped<IContractRepository, ContractRepository>();
            services.AddScoped<ITenantRepository, TenantRepository>();
            services.AddScoped<IRentPaymentRepository, RentPaymentRepository>();
            services.AddScoped<IBankTransferRepository, BankTransferRepository>();
            services.AddSingleton<IReceiptGenerator, QuestPdfReceiptGenerator>();

            AddEmailService(builder);
            AddPaymentAccountProvider(builder);
        }

        private static void AddPaymentAccountProvider(WebApplicationBuilder builder)
        {
            var stripeSettings = builder.Configuration.GetSection(nameof(StripeSettings)).Get<StripeSettings>() ?? new StripeSettings();

            builder.Services.AddSingleton(stripeSettings);
            builder.Services.AddSingleton<IPaymentAccountProvider, StripePaymentAccountProvider>();
        }

        private static void AddEmailService(WebApplicationBuilder builder)
        {
            var brevoSettings = builder.Configuration.GetSection(nameof(BrevoSettings)).Get<BrevoSettings>() ?? new BrevoSettings();

            builder.Services.AddSingleton(brevoSettings);
            builder.Services.AddHttpClient<IEmailService, BrevoEmailService>();
        }

        private static void AddDatabaseConnection(WebApplicationBuilder builder)
        {
            var cosmosDbSettingsSection = builder.Configuration.GetSection(nameof(CosmosDbSettings));
            var cosmosDbSettings = cosmosDbSettingsSection.Get<CosmosDbSettings>();

            builder.Services.AddSingleton(cosmosDbSettings);

            builder.Services.AddSingleton(new CosmosClient(cosmosDbSettings.EndpointUri, cosmosDbSettings.PrimaryKey));
        }
    }
}

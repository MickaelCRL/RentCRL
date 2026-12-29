using RentCRL.Application.Rents;
using RentCRL.Application.BankTransfers;
using RentCRL.Application.Contracts;
using RentCRL.Application.Invitations;
using RentCRL.Application.PaymentAccounts;
using RentCRL.Application.Properties;
using RentCRL.Application.Users;

namespace RentCRL.Web.DependencyInjection
{
    public static class ApplicationServiceExtension
    {
        public static void RegisterApplicationServices(this WebApplicationBuilder builder)
        {
            var services = builder.Services;

            services.AddSingleton(new InvitationSettings
            {
                AppBaseUrl = builder.Configuration["AppBaseUrl"]
            });

            services.AddSingleton(new PaymentAccountSettings
            {
                AppBaseUrl = builder.Configuration["AppBaseUrl"]
            });

            services.AddTransient<IUserService, UserService>();
            services.AddTransient<IOwnerService, OwnerService>();
            services.AddTransient<ITenantService, TenantService>();
            services.AddTransient<IPropertyService, PropertyService>();
            services.AddTransient<IContractService, ContractService>();
            services.AddTransient<IInvitationService, InvitationService>();
            services.AddTransient<IRentService, RentService>();
            services.AddTransient<IReceiptService, ReceiptService>();
            services.AddTransient<IPaymentAccountService, PaymentAccountService>();
            services.AddTransient<IBankTransferService, BankTransferService>();
        }
    }
}

using RentCRL.Domain.Users;

namespace RentCRL.Presentation.Users
{
    public static class TenantExtensions
    {
        public static TenantModel ToTenantModel(this Tenant tenant)
        {
            return new TenantModel(
                tenant.Id,
                tenant.FirstName,
                tenant.LastName,
                tenant.Email,
                tenant.PhoneNumber
            );
        }
    }
}

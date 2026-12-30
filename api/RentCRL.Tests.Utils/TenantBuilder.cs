using RentCRL.Domain.Users;

namespace RentCRL.Tests.Utils
{
    public class TenantBuilder : UserBuilderGeneric<TenantBuilder>
    {
        protected override TenantBuilder GetBuilder() => this;

        public static TenantBuilder Build()
        {
            return new TenantBuilder();
        }

        public override User Create()
        {
            return new User(_id, _auth0Id, _firstName, _lastName, _email, _phoneNumber, [Role.Tenant]);
        }
    }
}

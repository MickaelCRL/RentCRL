using RentCRL.Domain.Results;

namespace RentCRL.Domain.Users
{
    public class UserErrors
    {
        public static readonly Error EmailAlreadyExists = new("UserWithEmailAlreadyExists", "User with email already exists.");
        public static readonly Error CouldNotFindUserWithEmail = new("CouldNotFindUserWithEmail", "Could not find user by email.");
        public static readonly Error CouldNotFindUserWithId = new("CouldNotFindUserWithId", "Could not find user by id.");
        public static readonly Error EmailAlreadyUsedByOwner = new("EmailAlreadyUsedByOwner", "Email is already used by an owner account.");
        public static readonly Error LegalIdentityLocked = new("LegalIdentityLocked", "The company cannot change once the bank account numbers are issued in its name.");
        public static readonly Error TenantProfileRequired = new("TenantProfileRequired", "First name, last name and phone number are required to create a tenant.");
    }
}

using RentCRL.Domain.Results;

namespace RentCRL.Domain.Contracts
{
    public class ContractErrors
    {

        public static readonly Error CouldNotFoundContractById =
            new("CouldNotFoundContractById", "Could not find contract by id");

        public static readonly Error ContractDoesNotBelongToOwner =
            new("ContractDoesNotBelongToOwner", "Contract does not belong to owner");

        public static readonly Error TenantAlreadyAssigned =
            new("TenantAlreadyAssigned", "A tenant is already assigned to this contract");

        public static readonly Error InvitationEmailMismatch =
            new("InvitationEmailMismatch", "Invitation is not addressed to this email");

        public static readonly Error ContractHasRentPayments =
            new("ContractHasRentPayments", "Contract has recorded rent payments and cannot be deleted");

        public static readonly Error EndDateBeforeStartDate =
            new("EndDateBeforeStartDate", "End date must be after the start date");

        public static readonly Error ContractHasRentPaymentsAfterEndDate =
            new("ContractHasRentPaymentsAfterEndDate", "Contract has recorded rent payments covering days after the end date");
    }
}

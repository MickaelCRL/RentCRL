using System;

namespace RentCRL.Presentation.Contracts
{
    public record ContractModel
    (
        Guid Id,
        Guid OwnerId,
        Guid PropertyId,
        Guid? TenantId,
        string TenantEmail,
        // Last agreed amounts, which may apply from a later month
        decimal Rent,
        decimal Charges,
        decimal Deposit,
        decimal FamilyAllowanceFundAmount,
        DateOnly StartDate,
        DateOnly? EndDate,
        string Note,
        // Month from which the amounts apply, null when they never changed
        string AmountsApplyFrom = null,
        // Read only: successive rents of the lease, oldest first
        List<RentModel> Rents = null
    )
    { }
}
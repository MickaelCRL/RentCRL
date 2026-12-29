using RentCRL.Domain.BankTransfers;

namespace RentCRL.Application.BankTransfers
{
    // PropertyName is null for the family allowance fund, which may pay for several properties
    public record OwnerBankTransfer(BankTransfer Transfer, string PropertyName);
}

namespace RentCRL.Domain.RentPayments
{
    public interface IReceiptGenerator
    {
        byte[] GenerateReceipt(RentReceipt receipt);
    }
}

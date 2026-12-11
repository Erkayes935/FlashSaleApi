namespace FlashSale.Domain.Enums;

public enum OrderStatus
{
    PendingPayment = 1,
    Paid = 2,
    Fulfilled = 3,
    Expired = 4,
    Cancelled = 5
}

using System.Diagnostics.CodeAnalysis;
using E_CommerceApplication.Domain.Enumerations;

namespace E_CommerceApplication.Domain.Entities;

[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Local")]
public class Payment : BaseEntity
{
    public Guid Id { get; private set; }
    
    public Guid UserId { get; private set; }
    
    public User? User { get; private set; }
    
    public Guid OrderId { get; private set; }
    
    public Order? Order { get; private set; }
    
    public string CustomerEmail { get; private set; } = string.Empty;
    
    public string PaystackReference { get; private set; } = string.Empty;
    
    public PaymentStatus PaymentStatus { get; private set; }
    
    public decimal Amount { get; private set; }

    public static Payment CreateNewPayment(Guid userId, Guid orderId, string customerEmail, decimal amount)
    {
        return new Payment
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            OrderId = orderId,
            CustomerEmail = customerEmail,
            Amount = amount,
            PaymentStatus = PaymentStatus.Processing,
            CreatedOn = DateTime.UtcNow.AddHours(1)
        };
    }

    public void SetPaymentStatus(PaymentStatus paymentStatus)
    {
        PaymentStatus = paymentStatus;
    }

    public void SetPaystackReference(string paystackReference)
    {
        PaystackReference = paystackReference;
    }

    public void SetModifiedOn(DateTime dateTime)
    {
        ModifiedOn = dateTime;
    }
}
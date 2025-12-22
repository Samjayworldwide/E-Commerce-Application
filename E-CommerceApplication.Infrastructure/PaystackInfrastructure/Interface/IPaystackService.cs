using E_CommerceApplication.Infrastructure.Models;
using E_CommerceApplication.Infrastructure.Responses;

namespace E_CommerceApplication.Infrastructure.PaystackInfrastructure.Interface;

public interface IPaystackService
{
    Task ProcessPayment(PaymentDetails paymentDetails);

    Task<OperationResult<string>> PaymentVerification(Guid id);
}
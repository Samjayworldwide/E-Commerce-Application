using E_CommerceApplication.Domain.Entities;

namespace E_CommerceApplication.Infrastructure.Repositories.Interface;

public interface IPaymentRepository
{
    Task InsertPaymentAsync(Payment payment);
    
    Task<IEnumerable<Payment>> GetAllUserPaymentsAsync(Guid userId, int pageNumber, int pageSize);
    
    Task<Payment?> GetPaymentByIdAsync(Guid paymentId);
}
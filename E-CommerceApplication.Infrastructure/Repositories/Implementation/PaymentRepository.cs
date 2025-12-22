using System.Diagnostics.CodeAnalysis;
using E_CommerceApplication.Domain.Entities;
using E_CommerceApplication.Infrastructure.Data;
using E_CommerceApplication.Infrastructure.Repositories.Interface;
using Microsoft.EntityFrameworkCore;

namespace E_CommerceApplication.Infrastructure.Repositories.Implementation;

[SuppressMessage("ReSharper", "NullableWarningSuppressionIsUsed")]
public class PaymentRepository(ApplicationDbContext applicationDbContext) : IPaymentRepository
{
    public async Task InsertPaymentAsync(Payment payment)
    {
        await applicationDbContext.Payments.AddAsync(payment);
    }

    public async Task<IEnumerable<Payment>> GetAllUserPaymentsAsync(Guid userId, int pageNumber, int pageSize)
    {
        var payments = applicationDbContext.Payments
            .AsNoTracking()
            .Where(x => x.UserId == userId);

        var paginatedPayments = await payments
            .OrderBy(x => x.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return paginatedPayments;
    }

    public async Task<Payment?> GetPaymentByIdAsync(Guid paymentId)
    {
        var payment = await applicationDbContext.Payments
            .Include(x => x.User)
            .Include(x => x.Order)
            .ThenInclude(x => x!.CartItems)
            .ThenInclude(ci => ci.Product)
            .FirstOrDefaultAsync(x => x.Id == paymentId);

        return payment;
    }
}
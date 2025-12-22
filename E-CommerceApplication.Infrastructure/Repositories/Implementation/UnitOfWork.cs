using E_CommerceApplication.Infrastructure.Data;
using E_CommerceApplication.Infrastructure.Repositories.Interface;
using Microsoft.EntityFrameworkCore.Storage;

namespace E_CommerceApplication.Infrastructure.Repositories.Implementation;

public class UnitOfWork(ApplicationDbContext applicationDbContext) : IUnitOfWork
{
    public async Task<IDbContextTransaction> BeginTransaction()
    {
        var transaction = await applicationDbContext.Database.BeginTransactionAsync();

        return transaction;
    }

    public async Task<bool> SaveChangesAsync()
    {
        var result = await applicationDbContext.SaveChangesAsync();
        
        return result > 0;
    }
}
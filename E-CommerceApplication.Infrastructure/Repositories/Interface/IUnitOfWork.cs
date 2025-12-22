using Microsoft.EntityFrameworkCore.Storage;

namespace E_CommerceApplication.Infrastructure.Repositories.Interface;

public interface IUnitOfWork
{
  Task<IDbContextTransaction> BeginTransaction(); 
  
  Task<bool> SaveChangesAsync();
}
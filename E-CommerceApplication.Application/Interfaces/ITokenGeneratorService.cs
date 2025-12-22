using E_CommerceApplication.Domain.Entities;

namespace E_CommerceApplication.Application.Interfaces;

public interface ITokenGeneratorService
{
    string GenerateJwtToken(User user);
    
    string GenerateRefreshToken();
}
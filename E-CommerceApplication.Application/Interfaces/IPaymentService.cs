using System.Security.Claims;
using E_CommerceApplication.Application.Common;
using E_CommerceApplication.Application.Dtos.Response;

namespace E_CommerceApplication.Application.Interfaces;

public interface IPaymentService
{
    Task<Result<List<AllPaymentResponse>>> GetAllUserPaymentHistory(ClaimsPrincipal claimsPrincipal, int pageNumber = 1,
        int pageSize = 10);
}
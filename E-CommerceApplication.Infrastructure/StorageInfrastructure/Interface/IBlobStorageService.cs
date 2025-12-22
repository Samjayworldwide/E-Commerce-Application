using Microsoft.AspNetCore.Http;

namespace E_CommerceApplication.Infrastructure.StorageInfrastructure.Interface;

public interface IBlobStorageService
{
    Task<string> UploadAsync(IFormFile file, CancellationToken cancellationToken = default);
}
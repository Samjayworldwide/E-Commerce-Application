using System.Diagnostics.CodeAnalysis;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using E_CommerceApplication.Infrastructure.Options;
using E_CommerceApplication.Infrastructure.StorageInfrastructure.Interface;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace E_CommerceApplication.Infrastructure.StorageInfrastructure.Implementation;

[SuppressMessage("Performance", "CA1873:Avoid potentially expensive logging")]
public class BlobStorageService(
    IOptions<BlobStorageSettings> options,
    BlobServiceClient blobServiceClient,
    ILogger<BlobStorageService> logger)
    : IBlobStorageService
{
    private readonly BlobContainerClient _containerClient =
        blobServiceClient.GetBlobContainerClient(options.Value.ContainerName);

    public async Task<string> UploadAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        try
        {
            await _containerClient.CreateIfNotExistsAsync(PublicAccessType.Blob, cancellationToken: cancellationToken);

            var blobName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";

            var blobClient = _containerClient.GetBlobClient(blobName);

            await using var stream = file.OpenReadStream();

            await blobClient.UploadAsync(stream, new BlobHttpHeaders { ContentType = file.ContentType },
                cancellationToken: cancellationToken);

            //return blobClient.Uri.ToString();

            return GenerateReadSasUrl(blobClient);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occured while uploading file {}", ex.Message);

            return string.Empty;
        }
    }

    private static string GenerateReadSasUrl(BlobClient blobClient)
    {
        /*
         * this is used to generate a public url that can be viewed on the browser,
         * but it expires, in this case after an hour
         */

        var sasBuilder = new BlobSasBuilder
        {
            BlobContainerName = blobClient.BlobContainerName,
            BlobName = blobClient.Name,
            Resource = "b",
            ExpiresOn = DateTimeOffset.UtcNow.AddHours(1)
        };

        sasBuilder.SetPermissions(BlobSasPermissions.Read);

        return blobClient.GenerateSasUri(sasBuilder).ToString();
    }
}
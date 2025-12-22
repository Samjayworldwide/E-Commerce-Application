using System.Diagnostics.CodeAnalysis;

namespace E_CommerceApplication.Infrastructure.Options;

[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Global")]
public class BlobStorageSettings
{
    public required string ConnectionString { get; set; }
    
    public required string ContainerName { get; set; }
}
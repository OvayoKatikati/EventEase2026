using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using Microsoft.AspNetCore.Http;

namespace EventBookingPOE.Services
{
    public interface IBlobStorageService
    {
        Task<string> UploadImageAsync(IFormFile file, string containerName);
        Task DeleteImageAsync(string imageUrl, string containerName);
    }

    public class BlobStorageService : IBlobStorageService
    {
        private readonly string _connectionString;
        private readonly ILogger<BlobStorageService> _logger;

        public BlobStorageService(IConfiguration configuration, ILogger<BlobStorageService> logger)
        {
            _connectionString = configuration["AzureStorage:ConnectionString"]
                ?? throw new InvalidOperationException("Azure Storage connection string is not configured.");
            _logger = logger;
        }

        public async Task<string> UploadImageAsync(IFormFile file, string containerName)
        {
            var blobName = $"{Guid.NewGuid()}_{Path.GetFileName(file.FileName)}";
            var blobServiceClient = new BlobServiceClient(_connectionString);
            var containerClient = blobServiceClient.GetBlobContainerClient(containerName);
            
            // Use Private access (PublicAccessType.None)
            await containerClient.CreateIfNotExistsAsync(PublicAccessType.None);

            var blobClient = containerClient.GetBlobClient(blobName);
            var uploadOptions = new BlobUploadOptions
            {
                HttpHeaders = new BlobHttpHeaders { ContentType = file.ContentType }
            };

            using var stream = file.OpenReadStream();
            await blobClient.UploadAsync(stream, uploadOptions);

            _logger.LogInformation("Image uploaded: {BlobName}", blobName);
            
            // Generate SAS token for secure access
            return GenerateSasUrl(blobClient);
        }

        private string GenerateSasUrl(BlobClient blobClient)
        {
            // Create a SAS token that expires in 1 year
            BlobSasBuilder sasBuilder = new BlobSasBuilder()
            {
                BlobContainerName = blobClient.BlobContainerName,
                BlobName = blobClient.Name,
                Resource = "b", // b = blob
                ExpiresOn = DateTimeOffset.UtcNow.AddYears(1)
            };
            
            sasBuilder.SetPermissions(BlobSasPermissions.Read);
            
            // Generate the SAS URI
            Uri sasUri = blobClient.GenerateSasUri(sasBuilder);
            return sasUri.ToString();
        }

        public async Task DeleteImageAsync(string imageUrl, string containerName)
        {
            if (string.IsNullOrWhiteSpace(imageUrl)) return;

            try
            {
                var blobServiceClient = new BlobServiceClient(_connectionString);
                var containerClient = blobServiceClient.GetBlobContainerClient(containerName);
                
                // Extract blob name from URL (remove SAS token part)
                Uri uri = new Uri(imageUrl);
                string blobName = Path.GetFileName(uri.LocalPath);
                
                await containerClient.GetBlobClient(blobName).DeleteIfExistsAsync();
                _logger.LogInformation("Blob deleted: {BlobName}", blobName);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to delete blob: {ImageUrl}", imageUrl);
            }
        }
    }
}
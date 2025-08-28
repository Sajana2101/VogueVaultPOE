using Azure.Storage.Blobs;
using System.IO;
using System.Threading.Tasks;

public class BlobService
{
    public string ConnectionString { get; }
    public string ContainerName { get; }

    private readonly BlobContainerClient _containerClient;
   

    public BlobService(string connectionString, string containerName)
    {
        _containerClient = new BlobContainerClient(connectionString, containerName);
        _containerClient.CreateIfNotExists();
    }

    // Uploads method
    public async Task<string> UploadAsync(string fileName, Stream fileStream)
    {
        var blobClient = _containerClient.GetBlobClient(fileName);
        await blobClient.UploadAsync(fileStream, overwrite: true);

        return blobClient.Uri.ToString();
    }


    // Deletes method
    public async Task DeleteAsync(string blobUrl)
    {
        if (string.IsNullOrEmpty(blobUrl)) return;

        // Extract the blob name from the URL
        var blobName = Path.GetFileName(new Uri(blobUrl).LocalPath);

        var blobClient = _containerClient.GetBlobClient(blobName);
        await blobClient.DeleteIfExistsAsync();
    }
}

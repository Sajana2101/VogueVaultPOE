using Azure.Storage.Files.Shares;
using Azure.Storage.Files.Shares.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

public class FileShareService
{
    private readonly ShareClient _shareClient;

    public FileShareService(string connectionString, string shareName)
    {
        _shareClient = new ShareClient(connectionString, shareName);
        _shareClient.CreateIfNotExists();
    }

    //List stored files
    public async Task<List<string>> ListFilesAsync()
    {
        var directoryClient = _shareClient.GetRootDirectoryClient();
        var items = new List<string>();

        await foreach (ShareFileItem item in directoryClient.GetFilesAndDirectoriesAsync())
        {
            if (!item.IsDirectory)
                items.Add(item.Name);
        }

        return items;
    }

    //Upload Files
    public async Task<string> UploadAsync(string fileName, Stream fileStream)
    {
        fileStream.Position = 0;
        var fileClient = _shareClient.GetRootDirectoryClient().GetFileClient(fileName);
        await fileClient.CreateAsync(fileStream.Length);
        await fileClient.UploadAsync(fileStream);
        return fileClient.Uri.ToString();
    }
    //Download Files
    public async Task<Stream> DownloadAsync(string fileName)
    {
        var fileClient = _shareClient.GetRootDirectoryClient().GetFileClient(fileName);
        return await fileClient.OpenReadAsync();
    }

    //Delete Files not required
    public async Task DeleteAsync(string fileName)
    {
        var fileClient = _shareClient.GetRootDirectoryClient().GetFileClient(fileName);
        await fileClient.DeleteIfExistsAsync();
    }
}

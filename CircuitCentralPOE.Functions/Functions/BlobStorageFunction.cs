using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using System.IO;
using System.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CircuitCentralPOE.Functions
{
    public class BlobStorageFunction
    {
        private readonly ILogger<BlobStorageFunction> _logger;
        private readonly BlobContainerClient _containerClient;

        public BlobStorageFunction(ILogger<BlobStorageFunction> logger)
        {
            _logger = logger;

            var conn = Environment.GetEnvironmentVariable("AzureStorageConnectionString");
            if (string.IsNullOrWhiteSpace(conn))
                throw new InvalidOperationException("AzureStorageConnectionString environment variable is missing.");

            var containerName = Environment.GetEnvironmentVariable("BlobContainerName") ?? "product-images";

            _containerClient = new BlobContainerClient(conn, containerName);
            _containerClient.CreateIfNotExists();
        }

        // CREATE / UPLOAD
        [Function("UploadBlob")]
        public async Task<HttpResponseData> UploadBlob([HttpTrigger(AuthorizationLevel.Function, "post", Route = "blobs/upload")] HttpRequestData req)
        {
            // Get content-type header
            if (!req.Headers.TryGetValues("Content-Type", out var contentTypes))
                return req.CreateResponse(System.Net.HttpStatusCode.BadRequest);

            var contentTypeHeader = contentTypes.FirstOrDefault();
            if (string.IsNullOrWhiteSpace(contentTypeHeader))
                return req.CreateResponse(System.Net.HttpStatusCode.BadRequest);

            var mediaType = MediaTypeHeaderValue.Parse(contentTypeHeader);
            var boundary = HeaderUtilities.RemoveQuotes(mediaType.Boundary).Value;
            if (string.IsNullOrEmpty(boundary))
                return req.CreateResponse(System.Net.HttpStatusCode.BadRequest);

            var reader = new MultipartReader(boundary, req.Body);
            MultipartSection section;
            while ((section = await reader.ReadNextSectionAsync()) != null)
            {
                if (!ContentDispositionHeaderValue.TryParse(section.ContentDisposition, out var contentDisposition))
                    continue;

                if (contentDisposition != null &&
                    contentDisposition.DispositionType.Equals("form-data", StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrEmpty(contentDisposition.FileName.Value))
                {
                    var fileName = contentDisposition.FileName.Value.Trim('"');
                    var uniqueName = $"{Guid.NewGuid()}_{fileName}";
                    var blobClient = _containerClient.GetBlobClient(uniqueName);

                    // detect part content-type
                    string partContentType = "application/octet-stream";
                    if (section.Headers.TryGetValue("Content-Type", out var partCTypeValues))
                        partContentType = partCTypeValues.FirstOrDefault() ?? partContentType;

                    var uploadOptions = new BlobUploadOptions
                    {
                        HttpHeaders = new BlobHttpHeaders { ContentType = partContentType }
                    };

                    await blobClient.UploadAsync(section.Body, uploadOptions);

                    var resp = req.CreateResponse(System.Net.HttpStatusCode.OK);
                    await resp.WriteAsJsonAsync(new { url = blobClient.Uri.ToString(), name = uniqueName });
                    return resp;
                }
            }

            return req.CreateResponse(System.Net.HttpStatusCode.BadRequest);
        }

        // READ / LIST
        [Function("ListBlobs")]
        public async Task<HttpResponseData> ListBlobs([HttpTrigger(AuthorizationLevel.Function, "get", Route = "blobs")] HttpRequestData req)
        {
            var blobs = new List<string>();
            await foreach (var blobItem in _containerClient.GetBlobsAsync())
                blobs.Add(blobItem.Name);

            var resp = req.CreateResponse(System.Net.HttpStatusCode.OK);
            await resp.WriteAsJsonAsync(blobs);
            return resp;
        }

        // DELETE
        [Function("DeleteBlob")]
        public async Task<HttpResponseData> DeleteBlob([HttpTrigger(AuthorizationLevel.Function, "delete", Route = "blobs/delete/{name}")] HttpRequestData req, string name)
        {
            var blobClient = _containerClient.GetBlobClient(name);
            await blobClient.DeleteIfExistsAsync();

            var resp = req.CreateResponse(System.Net.HttpStatusCode.OK);
            await resp.WriteStringAsync($"Deleted blob: {name}");
            return resp;
        }

        // GET / DOWNLOAD (streams and sets Content-Type so browser displays image inline)
        [Function("GetBlob")]
        public async Task<HttpResponseData> GetBlob([HttpTrigger(AuthorizationLevel.Function, "get", Route = "blobs/{name}")] HttpRequestData req, string name)
        {
            var blobClient = _containerClient.GetBlobClient(name);
            if (!await blobClient.ExistsAsync())
                return req.CreateResponse(System.Net.HttpStatusCode.NotFound);

            var props = await blobClient.GetPropertiesAsync();
            var contentType = props.Value.ContentType ?? "application/octet-stream";

            var resp = req.CreateResponse(System.Net.HttpStatusCode.OK);
            resp.Headers.Add("Content-Type", contentType);
            resp.Headers.Add("Content-Disposition", $"inline; filename=\"{name}\"");

            using var stream = await blobClient.OpenReadAsync();
            await stream.CopyToAsync(resp.Body);
            return resp;
        }
    }
}

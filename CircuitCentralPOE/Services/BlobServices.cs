using Microsoft.AspNetCore.Http;
using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using System.IO;

namespace CircuitCentralPOE.Services
{
    public class BlobService
    {
        private readonly HttpClient _httpClient;
        private readonly string _baseFunctionUrl;

        public BlobService(HttpClient httpClient, IConfiguration config)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            _baseFunctionUrl = config["Functions:BaseUrl"] ?? throw new ArgumentNullException("Functions:BaseUrl");
        }

        // Upload: returns function URL to download the blob (so image displays correctly via function streaming)
        public async Task<string> UploadAsync(IFormFile file)
        {
            if (file is null) throw new ArgumentNullException(nameof(file));
            using var content = new MultipartFormDataContent();
            using var fileStream = file.OpenReadStream();
            var streamContent = new StreamContent(fileStream);

            if (!string.IsNullOrWhiteSpace(file.ContentType))
                streamContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);

            content.Add(streamContent, "file", file.FileName);

            var response = await _httpClient.PostAsync($"{_baseFunctionUrl}/blobs/upload", content);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            var data = JsonSerializer.Deserialize<Dictionary<string, string>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (data != null && data.TryGetValue("name", out var name) && !string.IsNullOrEmpty(name))
            {
                // return function download URL so the browser gets the content-type via function
                return $"{_baseFunctionUrl}/blobs/{Uri.EscapeDataString(name)}";
            }

            if (data != null && data.TryGetValue("url", out var url) && !string.IsNullOrEmpty(url))
            {
                return url;
            }

            // If function returned raw string or unexpected payload, fallback:
            if (!string.IsNullOrWhiteSpace(json))
            {
                // try treat response as single plain string (name)
                try
                {
                    var maybe = JsonSerializer.Deserialize<string>(json);
                    if (!string.IsNullOrWhiteSpace(maybe))
                        return $"{_baseFunctionUrl}/blobs/{Uri.EscapeDataString(maybe)}";
                }
                catch { /* ignore */ }
            }

            throw new InvalidOperationException("Blob upload response did not contain expected 'name' or 'url' fields.");
        }

        public async Task<List<string>> ListBlobsAsync()
        {
            var response = await _httpClient.GetAsync($"{_baseFunctionUrl}/blobs");
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<List<string>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new List<string>();
        }

        public async Task DeleteAsync(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            var response = await _httpClient.DeleteAsync($"{_baseFunctionUrl}/blobs/delete/{Uri.EscapeDataString(name)}");
            response.EnsureSuccessStatusCode();
        }

        public string GetFunctionBlobUrl(string name) => $"{_baseFunctionUrl}/blobs/{Uri.EscapeDataString(name)}";
    }
}

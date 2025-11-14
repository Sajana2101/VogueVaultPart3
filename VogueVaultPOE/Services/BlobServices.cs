using Microsoft.AspNetCore.Http;
using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using System.IO;

namespace VogueVaultPOE.Services
{
    public class BlobService
    {
        private readonly HttpClient _httpClient;
        private readonly string _baseFunctionUrl;
        private readonly string _functionKey;

        public BlobService(HttpClient httpClient, IConfiguration config)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));

            _baseFunctionUrl = config["Functions:BaseUrl"]
                ?? "https://_FUNCTION_APP.azurewebsites.net/api/";

            _functionKey = config["Functions:Key"]
                ?? "YOUR_FUNCTION_KEY_HERE"; 
        }

        public async Task<string> UploadAsync(IFormFile file)
        {
            using var content = new MultipartFormDataContent();
            using var stream = file.OpenReadStream();
            content.Add(new StreamContent(stream), "file", file.FileName);

            var url = $"{_baseFunctionUrl.TrimEnd('/')}/blobs/upload?code={_functionKey}";

            var response = await _httpClient.PostAsync(url, content);
            response.EnsureSuccessStatusCode();

            var jsonResponse = await response.Content.ReadAsStringAsync();

            var uploadResult = JsonSerializer.Deserialize<UploadResult>(jsonResponse, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (uploadResult == null || !uploadResult.Success || uploadResult.FilesUploaded.Count == 0)
                throw new Exception("Failed to upload blob.");

            return uploadResult.FilesUploaded[0].Url;
        }

        public class UploadResult
        {
            public bool Success { get; set; }
            public List<UploadedFile> FilesUploaded { get; set; } = new();
            public int TotalFiles { get; set; }
        }

        public class UploadedFile
        {
            public string OriginalName { get; set; } = "";
            public string BlobName { get; set; } = "";
            public string Url { get; set; } = "";
        }

        public async Task<List<string>> ListBlobsAsync()
        {
            var response = await _httpClient.GetAsync($"{_baseFunctionUrl.TrimEnd('/')}/blobs");
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<List<string>>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }) ?? new List<string>();
        }

        public async Task DeleteAsync(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return;

            var response = await _httpClient.DeleteAsync(
                $"{_baseFunctionUrl.TrimEnd('/')}/blobs/delete/{Uri.EscapeDataString(name)}");
            response.EnsureSuccessStatusCode();
        }

        public string GetFunctionBlobUrl(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return string.Empty;
            return $"{_baseFunctionUrl.TrimEnd('/')}/blobs/{Uri.EscapeDataString(name)}";
        }
    }
}

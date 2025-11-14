using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.IO;

namespace VogueVaultPOE.Services
{
    public class FileShareService
    {
        private readonly HttpClient _httpClient;
        private readonly string _functionBaseUrl;
        private readonly string _functionKey;

        public FileShareService(HttpClient httpClient, IConfiguration config)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));

            _functionBaseUrl = config["Functions:BaseUrl"]?.TrimEnd('/')
                ?? "https://st10433940functionapp.azurewebsites.net/api";

            _functionKey = config["Functions:Key"]
                ?? throw new ArgumentNullException("Functions:Key");
        }

     
        public async Task UploadFileAsync(IFormFile file)
        {
            if (file == null)
                throw new ArgumentNullException(nameof(file));

            using var content = new MultipartFormDataContent();
            await using var stream = file.OpenReadStream();
            content.Add(new StreamContent(stream), "file", file.FileName);

            var url = $"{_functionBaseUrl}/UploadFile?fileName={Uri.EscapeDataString(file.FileName)}&code={_functionKey}";
            var response = await _httpClient.PostAsync(url, content);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new HttpRequestException($"Upload failed ({response.StatusCode}): {error}");
            }
        }

       
        public async Task<IEnumerable<string>> ListFilesAsync()
        {
            var url = $"{_functionBaseUrl}/ListFiles?code={_functionKey}";
            var response = await _httpClient.GetAsync(url);

            var json = await response.Content.ReadAsStringAsync();
            Console.WriteLine($"RAW RESPONSE: {json}");

            response.EnsureSuccessStatusCode();
            return JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
        }

        
    }
}

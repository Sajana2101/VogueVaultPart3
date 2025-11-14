using Azure.Storage.Files.Shares;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;

public class FileStorageFunction
{
    private readonly ILogger<FileStorageFunction> _logger;
    private readonly string _connectionString;
    private readonly string _shareName;

    public FileStorageFunction(ILogger<FileStorageFunction> logger, IConfiguration config)
    {
        _logger = logger;
        _connectionString = config["AzureStorageConnectionString"];
        _shareName = config["FileShareName"];
    }

    [Function("UploadFile")]
    public async Task<HttpResponseData> UploadFile([HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
    {
        try
        {
            var query = System.Web.HttpUtility.ParseQueryString(req.Url.Query);
            string fileName = query["fileName"] ?? "uploadedfile.dat";

            using var ms = new MemoryStream();
            await req.Body.CopyToAsync(ms);
            ms.Position = 0;

            var shareClient = new ShareClient(_connectionString, _shareName);
            await shareClient.CreateIfNotExistsAsync();

            var fileClient = shareClient.GetRootDirectoryClient().GetFileClient(fileName);
            if (await fileClient.ExistsAsync())
                await fileClient.DeleteAsync();

            await fileClient.CreateAsync(ms.Length);
            await fileClient.UploadAsync(ms);

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteStringAsync($"Uploaded {fileName} successfully to root of {_shareName}.");
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "UploadFile failed");
            var response = req.CreateResponse(HttpStatusCode.InternalServerError);
            await response.WriteStringAsync(ex.Message);
            return response;
        }
    }

    [Function("ListFiles")]
    public async Task<HttpResponseData> ListFiles([HttpTrigger(AuthorizationLevel.Function, "get")] HttpRequestData req)
    {
        try
        {
            var shareClient = new ShareClient(_connectionString, _shareName);
            await shareClient.CreateIfNotExistsAsync();

            var dirClient = shareClient.GetRootDirectoryClient();

            var files = new List<string>();
            await foreach (var item in dirClient.GetFilesAndDirectoriesAsync())
            {
                if (!item.IsDirectory)
                    files.Add(item.Name);
            }

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteStringAsync(JsonSerializer.Serialize(files));
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ListFiles failed");
            var response = req.CreateResponse(HttpStatusCode.InternalServerError);
            await response.WriteStringAsync(ex.Message);
            return response;
        }
    }

   
    
}












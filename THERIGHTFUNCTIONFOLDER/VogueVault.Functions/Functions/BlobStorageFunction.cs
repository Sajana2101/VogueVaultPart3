using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Net.Http.Headers;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;

namespace VogueVaultPOE.Functions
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

            var containerName = Environment.GetEnvironmentVariable("BlobContainerName") ?? "productimages";

            _containerClient = new BlobContainerClient(conn, containerName);
            _containerClient.CreateIfNotExists();
        }

        
        [Function("UploadBlob")]
        public async Task<HttpResponseData> UploadBlob(
            [HttpTrigger(AuthorizationLevel.Function, "post", Route = "blobs/upload")] HttpRequestData req)
        {
            _logger.LogInformation("UploadBlob triggered");

           
            if (!req.Headers.TryGetValues("Content-Type", out var contentTypeValues))
            {
                _logger.LogWarning("No Content-Type header found");
                return req.CreateResponse(HttpStatusCode.BadRequest);
            }

            var contentTypeHeader = contentTypeValues.FirstOrDefault();
            if (string.IsNullOrWhiteSpace(contentTypeHeader))
            {
                _logger.LogWarning("Empty Content-Type header");
                return req.CreateResponse(HttpStatusCode.BadRequest);
            }

            var mediaType = MediaTypeHeaderValue.Parse(contentTypeHeader);
            var boundary = HeaderUtilities.RemoveQuotes(mediaType.Boundary).Value;
            if (string.IsNullOrEmpty(boundary))
            {
                _logger.LogWarning("Boundary not found in Content-Type");
                return req.CreateResponse(HttpStatusCode.BadRequest);
            }

            _logger.LogInformation("Multipart boundary detected: {Boundary}", boundary);

            var reader = new MultipartReader(boundary, req.Body);
            MultipartSection section;
            int fileCount = 0;
            var uploadedFiles = new List<object>();

            while ((section = await reader.ReadNextSectionAsync()) != null)
            {
                if (!ContentDispositionHeaderValue.TryParse(section.ContentDisposition, out var contentDisposition))
                    continue;

                if (contentDisposition?.DispositionType.Equals("form-data", StringComparison.OrdinalIgnoreCase) == true &&
                    !string.IsNullOrEmpty(contentDisposition.FileName.Value))
                {
                    fileCount++;
                    var fileName = contentDisposition.FileName.Value.Trim('"');
                    var uniqueName = $"{Guid.NewGuid()}_{fileName}";
                    var blobClient = _containerClient.GetBlobClient(uniqueName);

                    string partContentType = "application/octet-stream";
                    if (section.Headers.TryGetValue("Content-Type", out var partCTypeValues))
                        partContentType = partCTypeValues.FirstOrDefault() ?? partContentType;

                    var uploadOptions = new BlobUploadOptions
                    {
                        HttpHeaders = new BlobHttpHeaders { ContentType = partContentType }
                    };

                    try
                    {
                      
                        await blobClient.UploadAsync(section.Body, uploadOptions);
                        _logger.LogInformation("Uploaded file '{FileName}' to blob storage: {BlobUrl}", fileName, blobClient.Uri);

                        uploadedFiles.Add(new
                        {
                            originalName = fileName,
                            blobName = uniqueName,
                            url = blobClient.Uri.ToString()
                        });
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to upload file '{FileName}'", fileName);
                        return req.CreateResponse(HttpStatusCode.InternalServerError);
                    }
                }
            }

            _logger.LogInformation("Total files processed: {Count}", fileCount);

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteAsJsonAsync(new
            {
                success = true,
                filesUploaded = uploadedFiles,
                totalFiles = fileCount
            });

            return response;
        }


        [Function("ListBlobs")]
        public async Task<HttpResponseData> ListBlobs([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "blobs")] HttpRequestData req)
        {
            var blobs = new List<string>();
            await foreach (var blobItem in _containerClient.GetBlobsAsync())
                blobs.Add(blobItem.Name);

            var resp = req.CreateResponse(System.Net.HttpStatusCode.OK);
            await resp.WriteAsJsonAsync(blobs);
            return resp;
        }

        
        [Function("DeleteBlob")]
        public async Task<HttpResponseData> DeleteBlob([HttpTrigger(AuthorizationLevel.Function, "delete", Route = "blobs/delete/{name}")] HttpRequestData req, string name)
        {
            var blobClient = _containerClient.GetBlobClient(name);
            await blobClient.DeleteIfExistsAsync();

            var resp = req.CreateResponse(System.Net.HttpStatusCode.OK);
            await resp.WriteStringAsync($"Deleted blob: {name}");
            return resp;
        }

      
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


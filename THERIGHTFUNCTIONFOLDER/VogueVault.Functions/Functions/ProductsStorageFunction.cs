
using Azure;
using Azure.Data.Tables;
using VogueVaultSharedLibrary.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using System.IO;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace VogueVaultPOE.Functions
{
    public class ProductsStorageFunction
    {
        private readonly ILogger<ProductsStorageFunction> _logger;
        private readonly TableClient _tableClient;

        public ProductsStorageFunction(ILogger<ProductsStorageFunction> logger)
        {
            _logger = logger;
            var conn = Environment.GetEnvironmentVariable("AzureStorageConnectionString");
            if (string.IsNullOrWhiteSpace(conn))
                throw new InvalidOperationException("AzureStorageConnectionString is missing.");
            _tableClient = new TableClient(conn, "Products");
            _tableClient.CreateIfNotExists();
        }

        [Function("GetProducts")]
        public async Task<HttpResponseData> GetProducts([HttpTrigger(AuthorizationLevel.Function, "get", Route = "products")] HttpRequestData req)
        {
            _logger.LogInformation("Fetching all products");
            var products = new List<ProductEntity>();
            await foreach (var p in _tableClient.QueryAsync<ProductEntity>())
                products.Add(p);

            var resp = req.CreateResponse(System.Net.HttpStatusCode.OK);
            await resp.WriteAsJsonAsync(products);
            return resp;
        }

        [Function("GetProductById")]
        public async Task<HttpResponseData> GetProductById([HttpTrigger(AuthorizationLevel.Function, "get", Route = "products/{id}")] HttpRequestData req, string id)
        {
            _logger.LogInformation($"Fetching product {id}");
            try
            {
                var respEntity = await _tableClient.GetEntityAsync<ProductEntity>("Product", id);
                var resp = req.CreateResponse(System.Net.HttpStatusCode.OK);
                await resp.WriteAsJsonAsync(respEntity.Value);
                return resp;
            }
            catch (RequestFailedException ex) when (ex.Status == 404)
            {
                var resp = req.CreateResponse(System.Net.HttpStatusCode.NotFound);
                await resp.WriteStringAsync($"Product {id} not found");
                return resp;
            }
        }

        [Function("CreateProduct")]
        public async Task<HttpResponseData> CreateProduct([HttpTrigger(AuthorizationLevel.Function, "post", Route = "products")] HttpRequestData req)
        {
            var body = await new StreamReader(req.Body).ReadToEndAsync();
            var product = JsonSerializer.Deserialize<ProductEntity>(body, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (product == null)
            {
                var bad = req.CreateResponse(System.Net.HttpStatusCode.BadRequest);
                await bad.WriteStringAsync("Invalid product data");
                return bad;
            }

            product.PartitionKey = "PRODUCT";
            product.RowKey = Guid.NewGuid().ToString("N");

            await _tableClient.AddEntityAsync(product);

            var resp = req.CreateResponse(System.Net.HttpStatusCode.OK);
            await resp.WriteAsJsonAsync(product);
            return resp;
        }

        [Function("UpdateProduct")]
        public async Task<HttpResponseData> UpdateProduct([HttpTrigger(AuthorizationLevel.Function, "put", Route = "products/{id}")] HttpRequestData req, string id)
        {
            var body = await new StreamReader(req.Body).ReadToEndAsync();
            var updated = JsonSerializer.Deserialize<ProductEntity>(body, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (updated == null)
            {
                var bad = req.CreateResponse(System.Net.HttpStatusCode.BadRequest);
                await bad.WriteStringAsync("Invalid product data");
                return bad;
            }

            try
            {
                var existing = await _tableClient.GetEntityAsync<ProductEntity>("Product", id);

                existing.Value.Name = updated.Name;
                existing.Value.Price = updated.Price;
                existing.Value.ImageBlobUrl = updated.ImageBlobUrl;

                await _tableClient.UpdateEntityAsync(existing.Value, ETag.All, TableUpdateMode.Replace);

                var ok = req.CreateResponse(System.Net.HttpStatusCode.OK);
                await ok.WriteAsJsonAsync(existing.Value);
                return ok;
            }
            catch (RequestFailedException ex) when (ex.Status == 404)
            {
                var notFound = req.CreateResponse(System.Net.HttpStatusCode.NotFound);
                await notFound.WriteStringAsync($"Product {id} not found");
                return notFound;
            }
        }

        [Function("DeleteProduct")]
        public async Task<HttpResponseData> DeleteProduct([HttpTrigger(AuthorizationLevel.Function, "delete", Route = "products/{id}")] HttpRequestData req, string id)
        {
            try
            {
                await _tableClient.DeleteEntityAsync("Product", id);
                var ok = req.CreateResponse(System.Net.HttpStatusCode.OK);
                await ok.WriteStringAsync("Deleted");
                return ok;
            }
            catch (RequestFailedException ex) when (ex.Status == 404)
            {
                var notFound = req.CreateResponse(System.Net.HttpStatusCode.NotFound);
                await notFound.WriteStringAsync($"Product {id} not found");
                return notFound;
            }
        }
    }
}

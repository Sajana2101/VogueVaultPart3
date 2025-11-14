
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
    public class OrdersStorageFunction
    {
        private readonly ILogger<OrdersStorageFunction> _logger;
        private readonly TableClient _tableClient;

        public OrdersStorageFunction(ILogger<OrdersStorageFunction> logger)
        {
            _logger = logger;
            var connectionString = Environment.GetEnvironmentVariable("AzureStorageConnectionString");
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("AzureStorageConnectionString is missing.");
            _tableClient = new TableClient(connectionString, "Orders");
            _tableClient.CreateIfNotExists();
        }

        [Function("GetOrders")]
        public async Task<HttpResponseData> GetOrders([HttpTrigger(AuthorizationLevel.Function, "get", Route = "orders")] HttpRequestData req)
        {
            _logger.LogInformation("Fetching all orders");

            var orders = new List<OrderEntity>();
            await foreach (var entity in _tableClient.QueryAsync<OrderEntity>())
                orders.Add(entity);

            var resp = req.CreateResponse(System.Net.HttpStatusCode.OK);
            await resp.WriteAsJsonAsync(orders);
            return resp;
        }

        [Function("GetOrderById")]
        public async Task<HttpResponseData> GetOrderById([HttpTrigger(AuthorizationLevel.Function, "get", Route = "orders/{id}")] HttpRequestData req, string id)
        {
            try
            {
                var order = await _tableClient.GetEntityAsync<OrderEntity>("ORDER", id);
                var resp = req.CreateResponse(System.Net.HttpStatusCode.OK);
                await resp.WriteAsJsonAsync(order.Value);
                return resp;
            }
            catch (RequestFailedException ex) when (ex.Status == 404)
            {
                var notFound = req.CreateResponse(System.Net.HttpStatusCode.NotFound);
                await notFound.WriteStringAsync($"Order {id} not found");
                return notFound;
            }
        }

        [Function("CreateOrder")]
        public async Task<HttpResponseData> CreateOrder([HttpTrigger(AuthorizationLevel.Function, "post", Route = "orders")] HttpRequestData req)
        {
            var body = await new StreamReader(req.Body).ReadToEndAsync();
            var order = JsonSerializer.Deserialize<OrderEntity>(body, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (order == null)
            {
                var bad = req.CreateResponse(System.Net.HttpStatusCode.BadRequest);
                await bad.WriteStringAsync("Invalid order data");
                return bad;
            }

            order.PartitionKey = "ORDER";
            order.RowKey = Guid.NewGuid().ToString("n");
            order.OrderDateUtc = DateTime.UtcNow;

            await _tableClient.AddEntityAsync(order);

            var resp = req.CreateResponse(System.Net.HttpStatusCode.OK);
            await resp.WriteAsJsonAsync(order);
            return resp;
        }

        [Function("UpdateOrder")]
        public async Task<HttpResponseData> UpdateOrder([HttpTrigger(AuthorizationLevel.Function, "put", Route = "orders/{id}")] HttpRequestData req, string id)
        {
            var body = await new StreamReader(req.Body).ReadToEndAsync();
            var updatedOrder = JsonSerializer.Deserialize<OrderEntity>(body, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (updatedOrder == null)
            {
                var bad = req.CreateResponse(System.Net.HttpStatusCode.BadRequest);
                await bad.WriteStringAsync("Invalid order data");
                return bad;
            }

            try
            {
                var existingOrder = await _tableClient.GetEntityAsync<OrderEntity>("ORDER", id);
                existingOrder.Value.CustomerId = updatedOrder.CustomerId;
                existingOrder.Value.ProductId = updatedOrder.ProductId;
                existingOrder.Value.Total = updatedOrder.Total;
                existingOrder.Value.OrderDateUtc = updatedOrder.OrderDateUtc;

                await _tableClient.UpdateEntityAsync(existingOrder.Value, ETag.All, TableUpdateMode.Replace);

                var ok = req.CreateResponse(System.Net.HttpStatusCode.OK);
                await ok.WriteAsJsonAsync(existingOrder.Value);
                return ok;
            }
            catch (RequestFailedException ex) when (ex.Status == 404)
            {
                var notFound = req.CreateResponse(System.Net.HttpStatusCode.NotFound);
                await notFound.WriteStringAsync($"Order {id} not found");
                return notFound;
            }
        }

        [Function("DeleteOrder")]
        public async Task<HttpResponseData> DeleteOrder([HttpTrigger(AuthorizationLevel.Function, "delete", Route = "orders/{id}")] HttpRequestData req, string id)
        {
            try
            {
                await _tableClient.DeleteEntityAsync("ORDER", id);
                var ok = req.CreateResponse(System.Net.HttpStatusCode.OK);
                await ok.WriteStringAsync("Deleted");
                return ok;
            }
            catch (RequestFailedException ex) when (ex.Status == 404)
            {
                var notFound = req.CreateResponse(System.Net.HttpStatusCode.NotFound);
                await notFound.WriteStringAsync($"Order {id} not found");
                return notFound;
            }
        }

        
        [Function("EnqueueOrder")]
        public async Task<HttpResponseData> EnqueueOrder([HttpTrigger(AuthorizationLevel.Function, "post", Route = "orders/enqueue")] HttpRequestData req)
        {
            var body = await new StreamReader(req.Body).ReadToEndAsync();
            if (string.IsNullOrWhiteSpace(body))
            {
                var bad = req.CreateResponse(System.Net.HttpStatusCode.BadRequest);
                await bad.WriteStringAsync("Empty body");
                return bad;
            }

            var queueName = Environment.GetEnvironmentVariable("QueueName") ?? "order-processing";
            var conn = Environment.GetEnvironmentVariable("AzureStorageConnectionString");
            var queueClient = new Azure.Storage.Queues.QueueClient(conn, queueName);
            await queueClient.CreateIfNotExistsAsync();

          
            await queueClient.SendMessageAsync(body);


            var resp = req.CreateResponse(System.Net.HttpStatusCode.OK);
            await resp.WriteStringAsync("Enqueued");
            return resp;
        }
    }
}

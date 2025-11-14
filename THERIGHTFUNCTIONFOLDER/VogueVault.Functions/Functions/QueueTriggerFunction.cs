using System;
using System.Text.Json;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using VogueVaultSharedLibrary.Models;
using VogueVaultPOE.Services;
using System.Threading.Tasks;

namespace VogueVaultPOE.Functions.Functions
{
    public class QueueTriggerFunction
    {
        private readonly ILogger<QueueTriggerFunction> _logger;
        private readonly TableService _tableService;

        public QueueTriggerFunction(ILogger<QueueTriggerFunction> logger, TableService tableService)
        {
            _logger = logger;
            _tableService = tableService;
        }

        public async Task Run([QueueTrigger("queues", Connection = "AzureStorageConnectionString")] string message)
        {
            _logger.LogInformation("Queue trigger received message: {messageText}", message);

            try
            {
               
                var decodedJson = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(message));

               
                var order = JsonSerializer.Deserialize<OrderEntity>(decodedJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (order == null)
                {
                    _logger.LogWarning("Failed to deserialize queue message.");
                    return;
                }

                var customer = await _tableService.GetCustomerByIdAsync(order.CustomerId);
                var product = await _tableService.GetProductByIdAsync(order.ProductId);

                var orderToInsert = new OrderEntity
                {
                    PartitionKey = "ORDER",
                    RowKey = order.RowKey,
                    CustomerId = order.CustomerId,
                    ProductId = order.ProductId,
                    CustomerName = customer?.Name ?? "Unknown",
                    ProductName = product?.Name ?? "Unknown",
                    OrderDateUtc = order.OrderDateUtc,
                    Total = order.Total
                };


                await _tableService.CreateOrderAsync(orderToInsert);

                _logger.LogInformation("Processed Order: {OrderId}, Customer: {Customer}, Product: {Product}",
                    order.RowKey, orderToInsert.CustomerId, orderToInsert.ProductId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing queue message");
                throw; 
            }
        }

    }
}

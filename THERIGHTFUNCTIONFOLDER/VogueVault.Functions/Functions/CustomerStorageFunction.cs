
using Azure;
using Azure.Data.Tables;
using VogueVaultSharedLibrary.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace VogueVaultPOE.Functions
{
    public class CustomerStorageFunction
    {
        private readonly ILogger<CustomerStorageFunction> _logger;
        private readonly TableClient _tableClient;

        public CustomerStorageFunction(ILogger<CustomerStorageFunction> logger)
        {
            _logger = logger;
            var connectionString = Environment.GetEnvironmentVariable("AzureStorageConnectionString")
                                   ?? throw new InvalidOperationException("AzureStorageConnectionString env var is missing.");
            _tableClient = new TableClient(connectionString, "Customers");
            _tableClient.CreateIfNotExists();
        }

        [Function("GetCustomers")]
        public async Task<HttpResponseData> GetCustomers([HttpTrigger(AuthorizationLevel.Function, "get", Route = "customers")] HttpRequestData req)
        {
            _logger.LogInformation("Getting all customers");
            var customers = new List<CustomerEntity>();
            await foreach (var entity in _tableClient.QueryAsync<CustomerEntity>())
                customers.Add(entity);

            var resp = req.CreateResponse(System.Net.HttpStatusCode.OK);
            await resp.WriteAsJsonAsync(customers);
            return resp;
        }

        [Function("GetCustomerById")]
        public async Task<HttpResponseData> GetCustomerById([HttpTrigger(AuthorizationLevel.Function, "get", Route = "customers/{id}")] HttpRequestData req, string id)
        {
            _logger.LogInformation($"Getting customer {id}");
            try
            {
                var customer = await _tableClient.GetEntityAsync<CustomerEntity>("CUSTOMER", id);
                var resp = req.CreateResponse(System.Net.HttpStatusCode.OK);
                await resp.WriteAsJsonAsync(customer.Value);
                return resp;
            }
            catch (RequestFailedException ex) when (ex.Status == 404)
            {
                var notFound = req.CreateResponse(System.Net.HttpStatusCode.NotFound);
                await notFound.WriteStringAsync($"Customer {id} not found");
                return notFound;
            }
        }

        [Function("CreateCustomer")]
        public async Task<HttpResponseData> CreateCustomer([HttpTrigger(AuthorizationLevel.Function, "post", Route = "customers")] HttpRequestData req)
        {
            _logger.LogInformation("Creating new customer");
            string requestBody = await new StreamReader(req.Body).ReadToEndAsync();
            var customer = JsonSerializer.Deserialize<CustomerEntity>(requestBody, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (customer == null)
            {
                var bad = req.CreateResponse(System.Net.HttpStatusCode.BadRequest);
                await bad.WriteStringAsync("Invalid customer data");
                return bad;
            }

            customer.PartitionKey = "CUSTOMER";
            customer.RowKey = Guid.NewGuid().ToString("n");

            await _tableClient.AddEntityAsync(customer);

            var resp = req.CreateResponse(System.Net.HttpStatusCode.OK);
            await resp.WriteAsJsonAsync(customer);
            return resp;
        }

        [Function("UpdateCustomer")]
        public async Task<HttpResponseData> UpdateCustomer([HttpTrigger(AuthorizationLevel.Function, "put", Route = "customers/{id}")] HttpRequestData req, string id)
        {
            _logger.LogInformation($"Updating customer {id}");
            string requestBody = await new StreamReader(req.Body).ReadToEndAsync();
            var updatedCustomer = JsonSerializer.Deserialize<CustomerEntity>(requestBody, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (updatedCustomer == null)
            {
                var bad = req.CreateResponse(System.Net.HttpStatusCode.BadRequest);
                await bad.WriteStringAsync("Invalid customer data");
                return bad;
            }

            try
            {
                var existingCustomer = await _tableClient.GetEntityAsync<CustomerEntity>("CUSTOMER", id);
                existingCustomer.Value.Name = updatedCustomer.Name;
                existingCustomer.Value.Email = updatedCustomer.Email;
                existingCustomer.Value.PhoneNumber = updatedCustomer.PhoneNumber;

                await _tableClient.UpdateEntityAsync(existingCustomer.Value, ETag.All, TableUpdateMode.Replace);

                var ok = req.CreateResponse(System.Net.HttpStatusCode.OK);
                await ok.WriteAsJsonAsync(existingCustomer.Value);
                return ok;
            }
            catch (RequestFailedException ex) when (ex.Status == 404)
            {
                var notFound = req.CreateResponse(System.Net.HttpStatusCode.NotFound);
                await notFound.WriteStringAsync($"Customer {id} not found");
                return notFound;
            }
        }

        [Function("DeleteCustomer")]
        public async Task<HttpResponseData> DeleteCustomer([HttpTrigger(AuthorizationLevel.Function, "delete", Route = "customers/{id}")] HttpRequestData req, string id)
        {
            _logger.LogInformation($"Deleting customer {id}");
            try
            {
                await _tableClient.DeleteEntityAsync("CUSTOMER", id);
                var ok = req.CreateResponse(System.Net.HttpStatusCode.OK);
                await ok.WriteStringAsync($"Deleted customer {id}");
                return ok;
            }
            catch (RequestFailedException ex) when (ex.Status == 404)
            {
                var notFound = req.CreateResponse(System.Net.HttpStatusCode.NotFound);
                await notFound.WriteStringAsync($"Customer {id} not found");
                return notFound;
            }
        }
    }
}

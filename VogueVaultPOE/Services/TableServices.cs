using VogueVaultSharedLibrary.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Configuration;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Linq;
using System;

namespace VogueVaultPOE.Services
{
    public class TableService
    {
        private readonly string _functionKey;
        private readonly HttpClient _httpClient;
        private readonly string _baseFunctionUrl;

        public TableService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            _baseFunctionUrl = configuration["Functions:BaseUrl"]?.TrimEnd('/')
                   ?? throw new ArgumentNullException("Functions:BaseUrl");
            _functionKey = configuration["Functions:Key"]
                   ?? throw new ArgumentNullException("Functions:Key");
        }

       
        public async Task<List<ProductEntity>> GetProductsAsync()
        {
            var url = $"{_baseFunctionUrl}/products?code={_functionKey}";
            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<List<ProductEntity>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new List<ProductEntity>();
        }

        public async Task<ProductEntity?> GetProductByIdAsync(string id)
        {
            var url = $"{_baseFunctionUrl}/products/{id}?code={_functionKey}";
            var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode) return null;
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<ProductEntity>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        public async Task CreateProductAsync(ProductEntity product)
        {
            var url = $"{_baseFunctionUrl}/products?code={_functionKey}";
            var json = JsonSerializer.Serialize(product);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(url, content);
            response.EnsureSuccessStatusCode();
        }

        public async Task UpdateProductAsync(ProductEntity product)
        {
            var url = $"{_baseFunctionUrl}/products/{product.RowKey}?code={_functionKey}";
            var json = JsonSerializer.Serialize(product);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PutAsync(url, content);
            response.EnsureSuccessStatusCode();
        }

        public async Task DeleteProductAsync(string id)
        {
            var url = $"{_baseFunctionUrl}/products/{id}?code={_functionKey}";
            var response = await _httpClient.DeleteAsync(url);
            response.EnsureSuccessStatusCode();
        }

      
        public async Task<List<OrderEntity>> GetOrdersAsync()
        {
            var url = $"{_baseFunctionUrl}/orders?code={_functionKey}";
            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<List<OrderEntity>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new List<OrderEntity>();
        }

        public async Task<OrderEntity?> GetOrderByIdAsync(string id)
        {
            var url = $"{_baseFunctionUrl}/orders/{id}?code={_functionKey}";
            var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode) return null;
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<OrderEntity>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        public async Task CreateOrderAsync(OrderEntity order)
        {
            var url = $"{_baseFunctionUrl}/orders?code={_functionKey}";
            var json = JsonSerializer.Serialize(order);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(url, content);
            response.EnsureSuccessStatusCode();
        }

        public async Task UpdateOrderAsync(OrderEntity order)
        {
            var url = $"{_baseFunctionUrl}/orders/{order.RowKey}?code={_functionKey}";
            var json = JsonSerializer.Serialize(order);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PutAsync(url, content);
            response.EnsureSuccessStatusCode();
        }

        public async Task DeleteOrderAsync(string id)
        {
            var url = $"{_baseFunctionUrl}/orders/{id}?code={_functionKey}";
            var response = await _httpClient.DeleteAsync(url);
            response.EnsureSuccessStatusCode();
        }

        
        public async Task EnqueueOrderAsync(OrderEntity order)
        {
            var url = $"{_baseFunctionUrl}/orders/enqueue?code={_functionKey}";
            var json = JsonSerializer.Serialize(order);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(url, content);
            response.EnsureSuccessStatusCode();
        }

        public async Task EnqueueProductAsync(ProductEntity product)
        {
            var url = $"{_baseFunctionUrl}/products/enqueue?code={_functionKey}";
            var json = JsonSerializer.Serialize(product);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(url, content);
            response.EnsureSuccessStatusCode();
        }

      
        public async Task<List<CustomerEntity>> GetCustomersAsync()
        {
            var url = $"{_baseFunctionUrl}/customers?code={_functionKey}";
            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<List<CustomerEntity>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new List<CustomerEntity>();
        }

        public async Task<CustomerEntity?> GetCustomerByIdAsync(string id)
        {
            var url = $"{_baseFunctionUrl}/customers/{id}?code={_functionKey}";
            var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode) return null;
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<CustomerEntity>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        public async Task CreateCustomerAsync(CustomerEntity customer)
        {
            var url = $"{_baseFunctionUrl}/customers?code={_functionKey}";
            var json = JsonSerializer.Serialize(customer);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(url, content);
            response.EnsureSuccessStatusCode();
        }

        public async Task UpdateCustomerAsync(CustomerEntity customer)
        {
            var url = $"{_baseFunctionUrl}/customers/{customer.RowKey}?code={_functionKey}";
            var json = JsonSerializer.Serialize(customer);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PutAsync(url, content);
            response.EnsureSuccessStatusCode();
        }

        public async Task DeleteCustomerAsync(string id)
        {
            var url = $"{_baseFunctionUrl}/customers/{id}?code={_functionKey}";
            var response = await _httpClient.DeleteAsync(url);
            response.EnsureSuccessStatusCode();
        }

        public async Task<List<SelectListItem>> GetCustomerSelectListAsync()
        {
            var customers = await GetCustomersAsync();
            return customers.Select(c => new SelectListItem { Value = c.RowKey, Text = c.Name }).ToList();
        }

        public async Task<List<SelectListItem>> GetProductSelectListAsync()
        {
            var products = await GetProductsAsync();
            return products.Select(p => new SelectListItem { Value = p.RowKey, Text = p.Name }).ToList();
        }
    }
}

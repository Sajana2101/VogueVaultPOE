using CircuitCentralPOE.Models;
using ClassLibraryCircuitCentral.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Configuration;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Linq;
using System;

namespace CircuitCentralPOE.Services
{
    public class TableService
    {
        private readonly HttpClient _httpClient;
        private readonly string _baseFunctionUrl;

        public TableService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _baseFunctionUrl = (configuration["Functions:BaseUrl"] ?? configuration["Functions:BaseUrl:Local"])?.TrimEnd('/')
                               ?? throw new ArgumentNullException("Functions:BaseUrl");
        }

        // Products
        public async Task<List<ProductEntity>> GetProductsAsync()
        {
            var response = await _httpClient.GetAsync($"{_baseFunctionUrl}/products");
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<List<ProductEntity>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new List<ProductEntity>();
        }

        public async Task<ProductEntity?> GetProductByIdAsync(string id)
        {
            var response = await _httpClient.GetAsync($"{_baseFunctionUrl}/products/{id}");
            if (!response.IsSuccessStatusCode) return null;
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<ProductEntity>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        public async Task CreateProductAsync(ProductEntity product)
        {
            var json = JsonSerializer.Serialize(product);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync($"{_baseFunctionUrl}/products", content);
            response.EnsureSuccessStatusCode();
        }

        public async Task UpdateProductAsync(ProductEntity product)
        {
            var json = JsonSerializer.Serialize(product);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PutAsync($"{_baseFunctionUrl}/products/{product.RowKey}", content);
            response.EnsureSuccessStatusCode();
        }

        public async Task DeleteProductAsync(string id)
        {
            var response = await _httpClient.DeleteAsync($"{_baseFunctionUrl}/products/{id}");
            response.EnsureSuccessStatusCode();
        }

        // Orders
        public async Task<List<OrderEntity>> GetOrdersAsync()
        {
            var response = await _httpClient.GetAsync($"{_baseFunctionUrl}/orders");
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<List<OrderEntity>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new List<OrderEntity>();
        }

        public async Task<OrderEntity?> GetOrderByIdAsync(string id)
        {
            var response = await _httpClient.GetAsync($"{_baseFunctionUrl}/orders/{id}");
            if (!response.IsSuccessStatusCode) return null;
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<OrderEntity>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        public async Task CreateOrderAsync(OrderEntity order)
        {
            var json = JsonSerializer.Serialize(order);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync($"{_baseFunctionUrl}/orders", content);
            response.EnsureSuccessStatusCode();
        }

        public async Task UpdateOrderAsync(OrderEntity order)
        {
            var json = JsonSerializer.Serialize(order);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PutAsync($"{_baseFunctionUrl}/orders/{order.RowKey}", content);
            response.EnsureSuccessStatusCode();
        }

        public async Task DeleteOrderAsync(string id)
        {
            var response = await _httpClient.DeleteAsync($"{_baseFunctionUrl}/orders/{id}");
            response.EnsureSuccessStatusCode();
        }

        // Enqueue endpoints
        public async Task EnqueueOrderAsync(OrderEntity order)
        {
            var json = JsonSerializer.Serialize(order);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync($"{_baseFunctionUrl}/orders/enqueue", content);
            response.EnsureSuccessStatusCode();
        }

        public async Task EnqueueProductAsync(ProductEntity product)
        {
            var json = JsonSerializer.Serialize(product);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync($"{_baseFunctionUrl}/products/enqueue", content);
            response.EnsureSuccessStatusCode();
        }

        // Customers (NEW: CRUD)
        public async Task<List<CustomerEntity>> GetCustomersAsync()
        {
            var response = await _httpClient.GetAsync($"{_baseFunctionUrl}/customers");
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<List<CustomerEntity>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new List<CustomerEntity>();
        }

        public async Task<CustomerEntity?> GetCustomerByIdAsync(string id)
        {
            var response = await _httpClient.GetAsync($"{_baseFunctionUrl}/customers/{id}");
            if (!response.IsSuccessStatusCode) return null;
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<CustomerEntity>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        public async Task CreateCustomerAsync(CustomerEntity customer)
        {
            var json = JsonSerializer.Serialize(customer);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync($"{_baseFunctionUrl}/customers", content);
            response.EnsureSuccessStatusCode();
        }

        public async Task UpdateCustomerAsync(CustomerEntity customer)
        {
            var json = JsonSerializer.Serialize(customer);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PutAsync($"{_baseFunctionUrl}/customers/{customer.RowKey}", content);
            response.EnsureSuccessStatusCode();
        }

        public async Task DeleteCustomerAsync(string id)
        {
            var response = await _httpClient.DeleteAsync($"{_baseFunctionUrl}/customers/{id}");
            response.EnsureSuccessStatusCode();
        }

        // Dropdown helpers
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

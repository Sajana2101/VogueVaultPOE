using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using Azure.Data.Tables;
using CircuitCentralPOE.Functions.Models;
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace CircuitCentralPOE.Functions
{
    public class TableFunctions
    {
        private readonly string storageConnectionString = Environment.GetEnvironmentVariable("AzureWebJobsStorage");

        private TableClient GetTableClient(string tableName)
        {
            var serviceClient = new TableServiceClient(storageConnectionString);
            var tableClient = serviceClient.GetTableClient(tableName);
            tableClient.CreateIfNotExists();
            return tableClient;
        }

        [Function("GetCustomers")]
        public async Task<HttpResponseData> GetCustomers(
            [HttpTrigger(AuthorizationLevel.Function, "get", Route = "customers")] HttpRequestData req,
            FunctionContext context)
        {
            var logger = context.GetLogger("GetCustomers");
            logger.LogInformation("Fetching all customers.");

            var tableClient = GetTableClient("Customers");

            var tableEntities = tableClient.Query<TableEntity>().ToList();

            var customers = tableEntities.Select(te => new CustomerEntity
            {
                PartitionKey = te.PartitionKey,
                RowKey = te.RowKey,
                Name = te.GetString("Name"),
                Email = te.GetString("Email"),
                PhoneNumber = te.GetString("PhoneNumber")
            }).ToList();

            var response = req.CreateResponse(System.Net.HttpStatusCode.OK);
            response.Headers.Add("Content-Type", "application/json");
            await response.WriteAsJsonAsync(customers);

            logger.LogInformation($"Fetched {customers.Count} customers.");
            return response;
        }

        [Function("CreateCustomer")]
        public async Task<HttpResponseData> CreateCustomer(
            [HttpTrigger(AuthorizationLevel.Function, "post", Route = "customers")] HttpRequestData req,
            FunctionContext context)
        {
            var logger = context.GetLogger("CreateCustomer");
            logger.LogInformation("Creating a new customer.");

            string body = await new StreamReader(req.Body).ReadToEndAsync();
            logger.LogInformation($"Request body: {body}");

            CustomerEntity customer;
            try
            {
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                customer = JsonSerializer.Deserialize<CustomerEntity>(body, options);
            }
            catch (Exception ex)
            {
                logger.LogError($"Error deserializing JSON: {ex.Message}");
                var errorResp = req.CreateResponse(System.Net.HttpStatusCode.BadRequest);
                await errorResp.WriteStringAsync("Invalid JSON format.");
                return errorResp;
            }

            if (customer == null)
            {
                var response = req.CreateResponse(System.Net.HttpStatusCode.BadRequest);
                await response.WriteStringAsync("Customer data is null or invalid.");
                return response;
            }

            customer.PartitionKey = "CUSTOMER";
            customer.RowKey = Guid.NewGuid().ToString();

            var tableClient = GetTableClient("Customers");
            await tableClient.AddEntityAsync(customer);

            var successResp = req.CreateResponse(System.Net.HttpStatusCode.OK);
            successResp.Headers.Add("Content-Type", "application/json");
            await successResp.WriteStringAsync(JsonSerializer.Serialize(customer));

            logger.LogInformation($"Customer created with RowKey: {customer.RowKey}");

            return successResp;
        }
    }
}

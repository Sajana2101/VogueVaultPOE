using System;
using System.Text.Json;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using ClassLibraryCircuitCentral.Models;

namespace CircuitCentralPOE.Functions.Functions
{
    public class QueueTriggerFunction
    {
        private readonly ILogger<QueueTriggerFunction> _logger;

        public QueueTriggerFunction(ILogger<QueueTriggerFunction> logger)
        {
            _logger = logger;
        }

        [Function(nameof(QueueTriggerFunction))]
        public void Run([QueueTrigger("order-processing", Connection = "AzureStorageConnectionString")] string message)
        {
            _logger.LogInformation("Queue trigger received message: {messageText}", message);

            try
            {
                // If the message is base64-encoded JSON (we encoded on enqueue), try decode.
                string json = message;
                try
                {
                    var maybeBytes = Convert.FromBase64String(message);
                    var candidate = System.Text.Encoding.UTF8.GetString(maybeBytes);
                    // Heuristically decide if decode was appropriate:
                    if (candidate.TrimStart().StartsWith("{") || candidate.TrimStart().StartsWith("["))
                        json = candidate;
                }
                catch
                {
                    // not base64 or not decodable — use original
                }

                var order = JsonSerializer.Deserialize<OrderEntity>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (order != null)
                {
                    _logger.LogInformation("Processing Order Id: {OrderId}, Customer: {Customer}", order.RowKey, order.CustomerId);
                    // TODO: actual processing
                }
                else
                {
                    _logger.LogWarning("Failed to deserialize queue message.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing queue message");
            }
        }
    }
}

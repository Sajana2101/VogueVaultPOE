using Azure.Data.Tables;
using CircuitCentralPOE.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

public class HomeController : Controller
{
    private readonly TableClient _tableClient;

    public HomeController(IConfiguration configuration)
    {
        string conn = configuration["AzureStorage:ConnectionString"];
        var tableService = new TableService(conn);
        _tableClient = tableService.GetTableClient("Products");
        _tableClient.CreateIfNotExists();
    }

    public IActionResult Index()
    {
        //Products to display on homepage
        var products = _tableClient.Query<ProductEntity>(x => x.PartitionKey == "PRODUCT").ToList();
        return View(products);
    }
}

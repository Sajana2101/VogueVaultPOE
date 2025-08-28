using CircuitCentralPOE.Models;
using Azure;
using Azure.Data.Tables;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

public class OrdersController : Controller
{
    private readonly TableService _tableService;
    private readonly QueueService _queueService;

    private const string OrdersTable = "Orders";
    private const string CustomersTable = "Customers";
    private const string ProductsTable = "Products";

    public OrdersController(TableService tableService, QueueService queueService)
    {
        _tableService = tableService;
        _queueService = queueService;
    }

    public IActionResult Index()
    {
        var table = _tableService.GetTableClient(OrdersTable);

        var orders = table.Query<OrderEntity>(o => o.PartitionKey == "Orders").ToList();

        ViewBag.Customers = GetCustomerDictionary();
        ViewBag.Products = GetProductDictionary();

        return View(orders);
    }

    public IActionResult Details(string id)
    {
        if (string.IsNullOrEmpty(id)) return RedirectToAction(nameof(Index));

        var table = _tableService.GetTableClient(OrdersTable);
        if (!table.GetEntityIfExists<OrderEntity>("Orders", id, out var entity))
            return RedirectToAction(nameof(Index));

        ViewBag.CustomerName = GetCustomerDictionary().GetValueOrDefault(entity.CustomerId, entity.CustomerId);
        ViewBag.ProductName = GetProductDictionary().GetValueOrDefault(entity.ProductId, entity.ProductId);

        return View(entity);
    }

    public IActionResult Create()
    {
        PopulateDropdowns();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(OrderEntity model)
    {
        if (!ModelState.IsValid || string.IsNullOrEmpty(model.CustomerId) || string.IsNullOrEmpty(model.ProductId))
        {
            PopulateDropdowns();
            return View(model);
        }

        var table = _tableService.GetTableClient(OrdersTable);
        model.PartitionKey = "Orders";
        model.RowKey = Guid.NewGuid().ToString();
        model.OrderDateUtc = DateTime.UtcNow;

        await table.AddEntityAsync(model);
        await _queueService.EnqueueMessageAsync($"Order Created: {model.CustomerId} -> {model.ProductId}");

        TempData["Message"] = "Order created successfully!";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Edit(string id)
    {
        if (string.IsNullOrEmpty(id)) return RedirectToAction(nameof(Index));

        var table = _tableService.GetTableClient(OrdersTable);
        if (!table.GetEntityIfExists<OrderEntity>("Orders", id, out var entity))
            return RedirectToAction(nameof(Index));

        PopulateDropdowns();
        return View(entity);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(OrderEntity model)
    {
        if (!ModelState.IsValid)
        {
            PopulateDropdowns();
            return View(model);
        }

        var table = _tableService.GetTableClient(OrdersTable);
        await table.UpsertEntityAsync(model);

        TempData["Message"] = "Order updated successfully!";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Delete(string id)
    {
        if (string.IsNullOrEmpty(id)) return RedirectToAction(nameof(Index));

        var table = _tableService.GetTableClient(OrdersTable);
        if (!table.GetEntityIfExists<OrderEntity>("Orders", id, out var entity))
            return RedirectToAction(nameof(Index));

        ViewBag.CustomerName = GetCustomerDictionary().GetValueOrDefault(entity.CustomerId, entity.CustomerId);
        ViewBag.ProductName = GetProductDictionary().GetValueOrDefault(entity.ProductId, entity.ProductId);

        return View(entity);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            TempData["Error"] = "Delete failed: id is null";
            return RedirectToAction(nameof(Index));
        }

        var table = _tableService.GetTableClient(OrdersTable);

        await table.DeleteEntityAsync("Orders", id);

        TempData["Message"] = "Order deleted successfully!";
        return RedirectToAction(nameof(Index));
    }


    // Method to populate dropdowns via tables
    private void PopulateDropdowns()
    {
        ViewBag.CustomerList = new SelectList(GetCustomerDictionary(), "Key", "Value");
        ViewBag.ProductList = new SelectList(GetProductDictionary(), "Key", "Value");
    }

    private Dictionary<string, string> GetCustomerDictionary()
    {
        var table = _tableService.GetTableClient(CustomersTable);
        return table.Query<CustomerEntity>(c => c.PartitionKey == "CUSTOMER")
                    .ToDictionary(e => e.RowKey, e => e.Name ?? e.RowKey);
    }

    private Dictionary<string, string> GetProductDictionary()
    {
        var table = _tableService.GetTableClient(ProductsTable);
        return table.Query<ProductEntity>(p => p.PartitionKey == "PRODUCT")
                    .ToDictionary(e => e.RowKey, e => e.Name ?? e.RowKey);
    }
}

// Extension method to safely get an entity
public static class TableClientExtensions
{
    public static bool GetEntityIfExists<T>(this TableClient table, string partitionKey, string rowKey, out T entity)
        where T : class, ITableEntity, new()
    {
        try
        {
            var response = table.GetEntity<T>(partitionKey, rowKey);
            entity = response.Value;
            return true;
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            entity = null;
            return false;
        }
    }
}

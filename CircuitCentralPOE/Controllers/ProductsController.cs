using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Azure.Data.Tables;
using CircuitCentralPOE.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

public class ProductsController : Controller
{
    private const string Partition = "PRODUCT";

    private readonly TableClient _tableClient;
    private readonly BlobService _blobService;
    private readonly QueueService _queueService;

    public ProductsController(IConfiguration configuration)
    {
        string conn = configuration["AzureStorage:ConnectionString"];

        var tableService = new TableService(conn);
        _tableClient = tableService.GetTableClient("Products");
        _tableClient.CreateIfNotExists();

        _blobService = new BlobService(conn, configuration["AzureStorage:BlobContainerName"]);
        _queueService = new QueueService(conn, configuration["AzureStorage:QueueName"]);
    }

    private string GetUniqueFileName(string fileName)
    {
        foreach (var c in Path.GetInvalidFileNameChars()) fileName = fileName.Replace(c, '_');
        return $"{Guid.NewGuid()}_{fileName}";
    }

    // GET: Products
    // Contains search bar filtering 
    public IActionResult Index(string? search, double? minPrice, double? maxPrice)
    {
        var query = _tableClient.Query<ProductEntity>(x => x.PartitionKey == Partition).ToList();

        // Search by name
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query
                .Where(p => !string.IsNullOrEmpty(p.Name) &&
                            p.Name.Contains(search, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        // Filter by min price
        if (minPrice.HasValue)
        {
            query = query
                .Where(p => p.Price >= minPrice.Value)
                .ToList();
        }

        // Filter by max price
        if (maxPrice.HasValue)
        {
            query = query
                .Where(p => p.Price <= maxPrice.Value)
                .ToList();
        }

        return View(query);
    }



    // GET: Products/Details/5
    public IActionResult Details(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return NotFound();

        var resp = _tableClient.GetEntityIfExists<ProductEntity>(Partition, id);
        if (!resp.HasValue) return NotFound();

        return View(resp.Value);
    }

    // GET: Products/Create
    public IActionResult Create() => View();

    // POST: Products/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductEntity product, IFormFile? imageFile)
    {
        if (!ModelState.IsValid) return View(product);

        product.PartitionKey = Partition;
        product.RowKey ??= Guid.NewGuid().ToString("N");

        if (imageFile != null && imageFile.Length > 0)
        {
            using var stream = imageFile.OpenReadStream();
            string uniqueName = GetUniqueFileName(imageFile.FileName);
            product.ImageBlobUrl = await _blobService.UploadAsync(uniqueName, stream);
        }

        await _tableClient.AddEntityAsync(product);

        string queueMessageCreate = $"Created Product: {product.Name}, Id: {product.RowKey}";
        await _queueService.EnqueueMessageAsync(queueMessageCreate);

        return RedirectToAction(nameof(Index));
    }

    // GET: Products/Edit/5
    public IActionResult Edit(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return NotFound();

        var resp = _tableClient.GetEntityIfExists<ProductEntity>(Partition, id);
        if (!resp.HasValue) return NotFound();

        return View(resp.Value);
    }

    // POST: Products/Edit/5
    // Allow user to not upload an image when product is edited
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, ProductEntity product, IFormFile? imageFile)
    {
        if (string.IsNullOrWhiteSpace(id))
            return NotFound();

        // Fetch existing product
        var existingResp = _tableClient.GetEntityIfExists<ProductEntity>(Partition, id);
        if (!existingResp.HasValue) return NotFound();
        var existing = existingResp.Value;

        product.PartitionKey = existing.PartitionKey;
        product.RowKey = existing.RowKey;

        // Keep existing image
        if ((imageFile == null || imageFile.Length == 0) && !string.IsNullOrEmpty(existing.ImageBlobUrl))
        {
            product.ImageBlobUrl = existing.ImageBlobUrl;
        }

        //Capture errors
        if (ModelState.Any(kvp => kvp.Value.Errors.Count > 0))
        {
            var ms = ModelState
                .Where(kvp => kvp.Value.Errors.Count > 0)
                .Select(kvp => new {
                    Key = kvp.Key,
                    Errors = kvp.Value.Errors.Select(e => e.ErrorMessage ?? e.Exception?.Message ?? "(no message)").ToArray()
                })
                .ToList();

            TempData["ModelStateDebug"] = string.Join(" || ", ms.Select(m => $"{m.Key}: {string.Join("; ", m.Errors)}"));
        }

        // Remove any image-related ModelState entries that could be causing 'image required'
        var imageRelatedKeys = ModelState.Keys
            .Where(k => !string.IsNullOrEmpty(k) && k.IndexOf("image", StringComparison.OrdinalIgnoreCase) >= 0)
            .ToList();

        foreach (var key in imageRelatedKeys)
        {
            ModelState.Remove(key);
        }

        // Validation
        if (string.IsNullOrWhiteSpace(product.Name))
            ModelState.AddModelError(nameof(product.Name), "Name is required");

        if (product.Price <= 0)
            ModelState.AddModelError(nameof(product.Price), "Price must be greater than 0");

        if (!ModelState.IsValid)
        {
            ViewBag.ModelStateDebug = TempData["ModelStateDebug"] ?? "(no previous modelstate errors)";
            return View(product);
        }

        // Apply updates to existing and save
        existing.Name = product.Name;
        existing.Price = product.Price;

        if (imageFile != null && imageFile.Length > 0)
        {
            if (!string.IsNullOrEmpty(existing.ImageBlobUrl))
                await _blobService.DeleteAsync(existing.ImageBlobUrl);

            using var stream = imageFile.OpenReadStream();
            string uniqueName = GetUniqueFileName(imageFile.FileName);
            existing.ImageBlobUrl = await _blobService.UploadAsync(uniqueName, stream);

            string queueMessage = $"Replaced Image: {uniqueName}, Url: {existing.ImageBlobUrl}";
            await _queueService.EnqueueMessageAsync(queueMessage);
        }
        else
        {
            // If no image replaced, send an update message for other fields
            string queueMessage = $"Updated Product (no image change): {existing.Name}, Id: {existing.RowKey}";
            await _queueService.EnqueueMessageAsync(queueMessage);
        }

        await _tableClient.UpdateEntityAsync(existing, existing.ETag, TableUpdateMode.Replace);

        return RedirectToAction(nameof(Index));
    }

    // GET: Products/Delete/5
    public IActionResult Delete(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return NotFound();

        var resp = _tableClient.GetEntityIfExists<ProductEntity>(Partition, id);
        if (!resp.HasValue) return NotFound();

        return View(resp.Value);
    }

    // POST: Products/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return NotFound();

        var resp = _tableClient.GetEntityIfExists<ProductEntity>(Partition, id);
        if (!resp.HasValue) return NotFound();

        var product = resp.Value;

        if (!string.IsNullOrEmpty(product.ImageBlobUrl))
            await _blobService.DeleteAsync(product.ImageBlobUrl);

        await _tableClient.DeleteEntityAsync(Partition, id);

        string queueMessage = $"Deleted Product: {product.Name}, Id: {product.RowKey}";
        await _queueService.EnqueueMessageAsync(queueMessage);

        return RedirectToAction(nameof(Index));
    }
}

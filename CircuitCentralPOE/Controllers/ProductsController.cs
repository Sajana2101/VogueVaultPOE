using CircuitCentralPOE.Services;
using ClassLibraryCircuitCentral.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using System.IO;

namespace CircuitCentralPOE.Controllers
{
    public class ProductsController : Controller
    {
        private const string Partition = "PRODUCT";

        private readonly TableService _tableService;
        private readonly BlobService _blobService;
        private readonly ILogger<ProductsController> _logger;

        public ProductsController(TableService tableService, BlobService blobService, ILogger<ProductsController> logger)
        {
            _tableService = tableService;   // Calls Table Functions
            _blobService = blobService;     // Calls Blob Functions
            _logger = logger;
        }

        // GET: Products
        public async Task<IActionResult> Index(string? search, double? minPrice, double? maxPrice)
        {
            var products = await _tableService.GetProductsAsync();

            if (!string.IsNullOrWhiteSpace(search))
                products = products.FindAll(p => !string.IsNullOrEmpty(p.Name) &&
                                                 p.Name.Contains(search, StringComparison.OrdinalIgnoreCase));

            if (minPrice.HasValue)
                products = products.FindAll(p => p.Price >= minPrice.Value);

            if (maxPrice.HasValue)
                products = products.FindAll(p => p.Price <= maxPrice.Value);

            return View(products);
        }

        // GET: Products/Details/5
        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return NotFound();

            var product = await _tableService.GetProductByIdAsync(id);
            if (product == null) return NotFound();

            return View(product);
        }

        // GET: Products/Create
        public async Task<IActionResult> Create()
        {
            ViewBag.Products = await _tableService.GetProductSelectListAsync();
            return View();
        }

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
                try
                {
                    product.ImageBlobUrl = await _blobService.UploadAsync(imageFile);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error uploading image in Create");
                    ModelState.AddModelError("", "Failed to upload image.");
                    return View(product);
                }
            }

            await _tableService.CreateProductAsync(product);               // Call Table Function

            return RedirectToAction(nameof(Index));
        }

        // GET: Products/Edit/5
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return NotFound();

            var product = await _tableService.GetProductByIdAsync(id);
            if (product == null) return NotFound();

            return View(product);
        }

        // POST: Products/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, ProductEntity product, IFormFile? imageFile)
        {
            if (id != product.RowKey) return NotFound();
            if (!ModelState.IsValid) return View(product);

            var existing = await _tableService.GetProductByIdAsync(id);
            if (existing == null) return NotFound();

            product.PartitionKey = existing.PartitionKey;
            product.RowKey = existing.RowKey;

            // Handle image update
            if (imageFile != null && imageFile.Length > 0)
            {
                // delete old blob if present
                if (!string.IsNullOrEmpty(existing.ImageBlobUrl))
                {
                    try
                    {
                        string oldName = GetBlobNameFromUrl(existing.ImageBlobUrl);
                        if (!string.IsNullOrEmpty(oldName))
                        {
                            await _blobService.DeleteAsync(oldName);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to delete old blob for product {ProductId}", id);
                    }
                }

                product.ImageBlobUrl = await _blobService.UploadAsync(imageFile);
            }
            else
            {
                product.ImageBlobUrl = existing.ImageBlobUrl;
            }

            await _tableService.UpdateProductAsync(product);               // Call Table Function

            return RedirectToAction(nameof(Index));
        }

        // GET: Products/Delete/5
        public async Task<IActionResult> Delete(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return NotFound();

            var product = await _tableService.GetProductByIdAsync(id);
            if (product == null) return NotFound();

            return View(product);
        }

        // POST: Products/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var product = await _tableService.GetProductByIdAsync(id);
            if (product == null) return NotFound();

            if (!string.IsNullOrEmpty(product.ImageBlobUrl))
            {
                try
                {
                    string name = GetBlobNameFromUrl(product.ImageBlobUrl);
                    if (!string.IsNullOrEmpty(name))
                        await _blobService.DeleteAsync(name);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to delete blob during product delete for {ProductId}", id);
                }
            }

            await _tableService.DeleteProductAsync(id);                    // Call Table Function

            return RedirectToAction(nameof(Index));
        }

        // Helper to safely pull blob name from a function URL or raw blob name
        private string GetBlobNameFromUrl(string urlOrName)
        {
            if (string.IsNullOrWhiteSpace(urlOrName)) return string.Empty;

            // If it's a full URL, try parse and get local path filename
            if (Uri.TryCreate(urlOrName, UriKind.Absolute, out var uri))
            {
                var localPath = uri.LocalPath;
                var filename = Path.GetFileName(localPath);
                return string.IsNullOrEmpty(filename) ? string.Empty : Uri.UnescapeDataString(filename);
            }

            // Not a URL => maybe it's already a blob name
            return urlOrName;
        }
    }
}

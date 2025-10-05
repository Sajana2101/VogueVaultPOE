using CircuitCentralPOE.Services;
using ClassLibraryCircuitCentral.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;

namespace CircuitCentralPOE.Controllers
{
    public class OrdersController : Controller
    {
        private readonly TableService _tableService;
        private readonly ILogger<OrdersController> _logger;

        public OrdersController(TableService tableService, ILogger<OrdersController> logger)
        {
            _tableService = tableService;
            _logger = logger;
        }

        // GET: Orders
        public async Task<IActionResult> Index()
        {
            try
            {
                var orders = await _tableService.GetOrdersAsync();

                // Use SelectListItem for lookup in view
                ViewBag.Customers = await _tableService.GetCustomerSelectListAsync();
                ViewBag.Products = await _tableService.GetProductSelectListAsync();

                return View(orders);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching orders for Index");
                return View("Error");
            }
        }

        // GET: Orders/Details/5
        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();

            try
            {
                var order = await _tableService.GetOrderByIdAsync(id);
                if (order == null) return NotFound();

                var customer = await _tableService.GetCustomerByIdAsync(order.CustomerId ?? "");
                var product = await _tableService.GetProductByIdAsync(order.ProductId ?? "");

                ViewBag.CustomerName = customer?.Name ?? "Unknown";
                ViewBag.ProductName = product?.Name ?? "Unknown";

                return View(order);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching order {OrderId} for Details", id);
                return View("Error");
            }
        }

        // GET: Orders/Create
        public async Task<IActionResult> Create()
        {
            ViewBag.CustomerList = await _tableService.GetCustomerSelectListAsync();
            ViewBag.ProductList = await _tableService.GetProductSelectListAsync();
            return View();
        }

        // POST: Orders/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(OrderEntity order)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.CustomerList = await _tableService.GetCustomerSelectListAsync();
                ViewBag.ProductList = await _tableService.GetProductSelectListAsync();
                return View(order);
            }

            try
            {
                order.PartitionKey = "ORDER";
                order.RowKey = Guid.NewGuid().ToString("n");
                order.OrderDateUtc = DateTime.UtcNow;

                await _tableService.CreateOrderAsync(order);
                await _tableService.EnqueueOrderAsync(order);

                TempData["Message"] = "Order created successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating order");
                ModelState.AddModelError("", "Failed to create order. Try again.");
                ViewBag.CustomerList = await _tableService.GetCustomerSelectListAsync();
                ViewBag.ProductList = await _tableService.GetProductSelectListAsync();
                return View(order);
            }
        }

        // GET: Orders/Edit/5
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();

            var order = await _tableService.GetOrderByIdAsync(id);
            if (order == null) return NotFound();

            ViewBag.CustomerList = await _tableService.GetCustomerSelectListAsync();
            ViewBag.ProductList = await _tableService.GetProductSelectListAsync();
            return View(order);
        }

        // POST: Orders/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, OrderEntity order)
        {
            if (id != order.RowKey) return NotFound();

            if (!ModelState.IsValid)
            {
                ViewBag.CustomerList = await _tableService.GetCustomerSelectListAsync();
                ViewBag.ProductList = await _tableService.GetProductSelectListAsync();
                return View(order);
            }

            try
            {
                await _tableService.UpdateOrderAsync(order);
                TempData["Message"] = "Order updated successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating order {OrderId}", id);
                ModelState.AddModelError("", "Failed to update order.");
                ViewBag.CustomerList = await _tableService.GetCustomerSelectListAsync();
                ViewBag.ProductList = await _tableService.GetProductSelectListAsync();
                return View(order);
            }
        }

        // GET: Orders/Delete/5
        public async Task<IActionResult> Delete(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();

            try
            {
                var order = await _tableService.GetOrderByIdAsync(id);
                if (order == null) return NotFound();

                var customer = await _tableService.GetCustomerByIdAsync(order.CustomerId ?? "");
                var product = await _tableService.GetProductByIdAsync(order.ProductId ?? "");

                ViewBag.CustomerName = customer?.Name ?? "Unknown";
                ViewBag.ProductName = product?.Name ?? "Unknown";

                return View(order);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error preparing Delete view for order {OrderId}", id);
                return View("Error");
            }
        }

        // POST: Orders/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            try
            {
                await _tableService.DeleteOrderAsync(id);
                TempData["Message"] = "Order deleted successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting order {OrderId}", id);
                return View("Error");
            }
        }
    }
}

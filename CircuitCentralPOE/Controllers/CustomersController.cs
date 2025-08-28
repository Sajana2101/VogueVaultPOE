using Azure;
using Azure.Data.Tables;
using CircuitCentralPOE.Models;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Threading.Tasks;

namespace CircuitCentralPOE.Controllers
{
    public class CustomersController : Controller
    {
        private readonly TableClient _tableClient;

        public CustomersController(TableService tableService, IConfiguration configuration)
        {
            _tableClient = tableService.GetTableClient("Customers");
            _tableClient.CreateIfNotExists();
        }

        // GET: Customers
        public IActionResult Index()
        {
            var customers = _tableClient.Query<CustomerEntity>().ToList();
            return View(customers);
        }

        // GET: Customers/Details/5
        public IActionResult Details(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var customer = _tableClient.GetEntity<CustomerEntity>("CUSTOMER", id).Value;
            if (customer == null)
            {
                return NotFound();
            }

            return View(customer);
        }

        // GET: Customers/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Customers/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create([Bind("Name,Email,PhoneNumber")] CustomerEntity customer)
        {
            if (ModelState.IsValid)
            {
                customer.PartitionKey = "CUSTOMER";
                _tableClient.AddEntity(customer);
                return RedirectToAction(nameof(Index));
            }
            return View(customer);
        }

        // GET: Customers/Edit/5
        public IActionResult Edit(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var customer = _tableClient.GetEntity<CustomerEntity>("CUSTOMER", id).Value;
            if (customer == null)
            {
                return NotFound();
            }

            return View(customer);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(string id, [Bind("RowKey,PartitionKey,Name,Email,PhoneNumber")] CustomerEntity customer)
        {
            if (id != customer.RowKey)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                customer.PartitionKey = "CUSTOMER"; 
                _tableClient.UpdateEntity(customer, ETag.All, TableUpdateMode.Replace);
                return RedirectToAction(nameof(Index));
            }
            return View(customer);
        }


        // GET: Customers/Delete/5
        public IActionResult Delete(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var customer = _tableClient.GetEntity<CustomerEntity>("CUSTOMER", id).Value;
            if (customer == null)
            {
                return NotFound();
            }

            return View(customer);
        }

        // POST: Customers/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(string id)
        {
            _tableClient.DeleteEntity("CUSTOMER", id);
            return RedirectToAction(nameof(Index));
        }
    }
}

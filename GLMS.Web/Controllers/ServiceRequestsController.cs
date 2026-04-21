using GLMS.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace GLMS.Web.Controllers
{
    public class ServiceRequestsController : Controller
    {
        private readonly GLMSContext _context;
        private readonly HttpClient _httpClient;

        public ServiceRequestsController(GLMSContext context)
        {
            _context = context;
            _httpClient = new HttpClient();
        }

        // LIST
        public async Task<IActionResult> Index()
        {
            var requests = await _context.ServiceRequests
                .Include(r => r.Contract)
                .ThenInclude(c => c.Client)
                .ToListAsync();

            return View(requests);
        }

        // CREATE GET
        public async Task<IActionResult> Create()
        {
            var contracts = await _context.Contracts
                .Include(c => c.Client)
                .Where(c => c.Status == "Active")
                .Select(c => new
                {
                    c.ContractId,
                    Display = c.Client.Name + " - Contract #" + c.ContractId
                })
                .ToListAsync();

            ViewBag.Contracts = new SelectList(contracts, "ContractId", "Display");

            return View();
        }

        // CREATE POST
        [HttpPost]
        public async Task<IActionResult> Create(ServiceRequest request)
        {
            var contract = await _context.Contracts
                .FirstOrDefaultAsync(c => c.ContractId == request.ContractId);

            if (contract == null)
            {
                ModelState.AddModelError("", "Invalid contract");
            }
            else if (contract.Status != "Active")
            {
                ModelState.AddModelError("", "Only ACTIVE contracts can have service requests.");
            }

            if (ModelState.IsValid)
            {
                // Currency conversion
                var response = await _httpClient.GetStringAsync("https://api.exchangerate-api.com/v4/latest/USD");

                var jsonDoc = JsonDocument.Parse(response);
                decimal rate = jsonDoc.RootElement
                    .GetProperty("rates")
                    .GetProperty("ZAR")
                    .GetDecimal();

                request.CostZAR = request.CostUSD * rate;
                request.Status = "Pending";

                _context.ServiceRequests.Add(request);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            ViewBag.Contracts = new SelectList(
                await _context.Contracts
                    .Include(c => c.Client)
                    .Where(c => c.Status == "Active")
                    .Select(c => new
                    {
                        c.ContractId,
                        Display = c.Client.Name + " | Active | #" + c.ContractId
                    })
                    .ToListAsync(),
                "ContractId",
                "Display"
            );
            return View(request);
        }

        // AJAX Conversion
        public async Task<IActionResult> Convert(decimal usd)
        {
            var response = await _httpClient.GetStringAsync("https://api.exchangerate-api.com/v4/latest/USD");
            var jsonDoc = JsonDocument.Parse(response);
            decimal rate = jsonDoc.RootElement
                .GetProperty("rates")
                .GetProperty("ZAR")
                .GetDecimal();

            return Content((usd * rate).ToString());
        }

        // APPROVE
        [HttpPost]
        public async Task<IActionResult> Approve(int id)
        {
            var request = await _context.ServiceRequests.FindAsync(id);

            if (request == null)
            {
                return NotFound();
            }

            request.Status = "Approved";
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // REJECT
        [HttpPost]
        public async Task<IActionResult> Reject(int id)
        {
            var request = await _context.ServiceRequests.FindAsync(id);

            if (request == null)
            {
                return NotFound();
            }

            request.Status = "Rejected";
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
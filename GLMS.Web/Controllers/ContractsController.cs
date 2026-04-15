using GLMS.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GLMS.Web.Controllers
{
    public class ContractsController : Controller
    {
        private readonly GLMSContext _context;

        public ContractsController(GLMSContext context)
        {
            _context = context;
        }

        // LIST + FILTER
        public async Task<IActionResult> Index(string status, DateTime? startDate, DateTime? endDate)
        {
            var contracts = _context.Contracts.Include(c => c.Client).AsQueryable();

            if (!string.IsNullOrEmpty(status))
                contracts = contracts.Where(c => c.Status == status);

            if (startDate.HasValue && endDate.HasValue)
                contracts = contracts.Where(c => c.StartDate >= startDate && c.EndDate <= endDate);

            return View(await contracts.ToListAsync());
        }

        // CREATE GET
        public async Task<IActionResult> Create()
        {
            ViewBag.Clients = new SelectList(await _context.Clients.ToListAsync(), "ClientId", "Name");
            return View();
        }

        // CREATE POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Contract contract, IFormFile file)
        {
            if (file != null && file.Length > 0)
            {
                var ext = Path.GetExtension(file.FileName).ToLower();

                if (ext != ".pdf")
                {
                    ModelState.AddModelError("", "Only PDF files allowed.");
                    ViewBag.Clients = new SelectList(_context.Clients, "ClientId", "Name");
                    return View(contract);
                }

                // ✅ Save original file name
                contract.DocumentName = file.FileName;

                // ✅ Save file to wwwroot/files
                var fileName = Guid.NewGuid() + ".pdf";
                var path = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/files", fileName);

                Directory.CreateDirectory(Path.GetDirectoryName(path)!);

                using (var stream = new FileStream(path, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                contract.AgreementFilePath = "/files/" + fileName;
            }

            if (ModelState.IsValid)
            {
                _context.Contracts.Add(contract);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Clients = new SelectList(_context.Clients, "ClientId", "Name");
            return View(contract);
        }
    }
}
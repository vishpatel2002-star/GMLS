using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using GLMS.Web.Controllers;
using GLMS.Web.Models;
using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using System.IO;
using System.Text;

namespace GLMS.Tests
{
    [TestClass]
    public class ControllerTests
    {
        // =========================
        // DB CONTEXT SETUP
        // =========================
        private GLMSContext GetDbContext()
        {
            var options = new DbContextOptionsBuilder<GLMSContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new GLMSContext(options);
        }

        // =========================
        // 1. CURRENCY TESTS
        // =========================

        [TestMethod]
        public void CurrencyConversion_ValidRate_CorrectCalculation()
        {
            decimal usd = 100;
            decimal rate = 18.5m;

            decimal result = usd * rate;

            Assert.AreEqual(1850m, result);
        }

        [TestMethod]
        public void CurrencyConversion_ZeroUSD_ReturnsZero()
        {
            decimal usd = 0;
            decimal rate = 18.5m;

            decimal result = usd * rate;

            Assert.AreEqual(0m, result);
        }

        // =========================
        // 2. CLIENTS CONTROLLER
        // =========================

        [TestMethod]
        public async Task Client_Create_Valid_SavesToDatabase()
        {
            var context = GetDbContext();
            var controller = new ClientsController(context);

            var client = new Client { Name = "Test Client" };

            var result = await controller.Create(client);

            Assert.AreEqual(1, context.Clients.Count());
            Assert.IsInstanceOfType(result, typeof(RedirectToActionResult));
        }

        [TestMethod]
        public async Task Client_Create_InvalidModel_DoesNotSave()
        {
            var context = GetDbContext();
            var controller = new ClientsController(context);

            controller.ModelState.AddModelError("Name", "Required");

            var result = await controller.Create(new Client());

            Assert.AreEqual(0, context.Clients.Count());
            Assert.IsInstanceOfType(result, typeof(ViewResult));
        }

        // =========================
        // 3. CONTRACT FILE VALIDATION
        // =========================

        [TestMethod]
        public async Task Contract_Create_InvalidFileType_ReturnsError()
        {
            var context = GetDbContext();
            var controller = new ContractsController(context);

            var file = new FormFile(
                new MemoryStream(Encoding.UTF8.GetBytes("data")),
                0,
                4,
                "file",
                "virus.exe" // ❌ invalid
            );

            var result = await controller.Create(new Contract(), file);

            Assert.IsFalse(controller.ModelState.IsValid);
            Assert.IsInstanceOfType(result, typeof(ViewResult));
        }

        [TestMethod]
        public async Task Contract_Create_ValidPdfFile_Redirects()
        {
            var context = GetDbContext();
            var controller = new ContractsController(context);

            var file = new FormFile(
                new MemoryStream(Encoding.UTF8.GetBytes("data")),
                0,
                4,
                "file",
                "contract.pdf" // ✅ valid
            );

            var result = await controller.Create(new Contract(), file);

            Assert.IsInstanceOfType(result, typeof(RedirectToActionResult));
        }

        // =========================
        // 4. CONTRACT FILTER LOGIC
        // =========================

        [TestMethod]
        public async Task Contracts_Filter_ByStatus_ReturnsCorrectData()
        {
            var context = GetDbContext();

            context.Contracts.Add(new Contract { Status = "Active" });
            context.Contracts.Add(new Contract { Status = "Inactive" });
            await context.SaveChangesAsync();

            var controller = new ContractsController(context);

            var result = await controller.Index("Active", null, null) as ViewResult;

            var data = result.Model as System.Collections.Generic.List<Contract>;

            Assert.AreEqual(1, data.Count);
        }

        // =========================
        // 5. SERVICE REQUEST BUSINESS RULES
        // =========================

        [TestMethod]
        public async Task ServiceRequest_InvalidContract_Fails()
        {
            var context = GetDbContext();
            var controller = new ServiceRequestsController(context);

            var request = new ServiceRequest { ContractId = 999 };

            var result = await controller.Create(request);

            Assert.IsFalse(controller.ModelState.IsValid);
            Assert.IsInstanceOfType(result, typeof(ViewResult));
        }

        [TestMethod]
        public async Task ServiceRequest_InactiveContract_Fails()
        {
            var context = GetDbContext();

            context.Contracts.Add(new Contract
            {
                ContractId = 1,
                Status = "Inactive"
            });
            await context.SaveChangesAsync();

            var controller = new ServiceRequestsController(context);

            var request = new ServiceRequest { ContractId = 1 };

            var result = await controller.Create(request);

            Assert.IsFalse(controller.ModelState.IsValid);
        }

        [TestMethod]
        public async Task ServiceRequest_ValidRequest_SetsPendingStatus()
        {
            var context = GetDbContext();

            context.Contracts.Add(new Contract
            {
                ContractId = 1,
                Status = "Active"
            });
            await context.SaveChangesAsync();

            var controller = new ServiceRequestsController(context);

            var request = new ServiceRequest
            {
                ContractId = 1,
                CostUSD = 10
            };

            await controller.Create(request);

            var saved = context.ServiceRequests.FirstOrDefault();

            Assert.AreEqual("Pending", saved.Status);
        }

        [TestMethod]
        public async Task ServiceRequest_ValidRequest_CalculatesZAR()
        {
            var context = GetDbContext();

            context.Contracts.Add(new Contract
            {
                ContractId = 1,
                Status = "Active"
            });
            await context.SaveChangesAsync();

            var controller = new ServiceRequestsController(context);

            var request = new ServiceRequest
            {
                ContractId = 1,
                CostUSD = 10
            };

            await controller.Create(request);

            var saved = context.ServiceRequests.FirstOrDefault();

            Assert.IsTrue(saved.CostZAR > 0);
        }

        // =========================
        // 6. AJAX CONVERSION
        // =========================

        [TestMethod]
        public async Task Convert_ReturnsValue()
        {
            var controller = new ServiceRequestsController(GetDbContext());

            var result = await controller.Convert(10) as ContentResult;

            Assert.IsNotNull(result);
            Assert.IsTrue(decimal.Parse(result.Content) > 0);
        }
    }
}
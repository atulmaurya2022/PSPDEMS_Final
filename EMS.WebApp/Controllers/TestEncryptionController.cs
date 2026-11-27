using EMS.WebApp.Models;
using EMS.WebApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EMS.WebApp.Controllers
{
    [Authorize(Policy = "AdminOnly")]
    public class TestEncryptionController : Controller
    {
        private readonly IConnectionStringEncryptionService _connectionEncryptionService;
        private readonly IWebHostEnvironment _env;

        public TestEncryptionController(
            IConnectionStringEncryptionService connectionEncryptionService,
            IWebHostEnvironment env)
        {
            _connectionEncryptionService = connectionEncryptionService;
            _env = env;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View(new TestEncryptionViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(TestEncryptionViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.ConnectionString))
            {
                model.ErrorMessage = "Please enter a connection string to encrypt and test.";
                return View(model);
            }

            try
            {
                model.Encrypted = _connectionEncryptionService.EncryptConnectionString(model.ConnectionString);
                model.Decrypted = _connectionEncryptionService.DecryptConnectionString(model.Encrypted);
                model.TestPassed = model.ConnectionString == model.Decrypted;
            }
            catch (Exception ex)
            {
                model.ErrorMessage = ex.Message;
            }

            return View(model);
        }
    }
}

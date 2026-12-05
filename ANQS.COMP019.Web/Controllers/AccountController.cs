using ANQS.COMP019.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace ANQS.COMP019.Web.Controllers
{
    public class AccountController : Controller
    {
        // GET: /Account/Login
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        // POST: /Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Temporary UI preview redirect (to be wired to ASP.NET Identity later)
            return RedirectToAction("Index", "Home");
        }

        // GET: /Account/Register
        [HttpGet]
        public IActionResult Register()
        {
            return View(new RegisterViewModel());
        }

        // POST: /Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Pass registrant info to trigger the Pending Approval pop-up modal on Login.cshtml
            TempData["PendingFirstName"] = model.FirstName;
            TempData["PendingStudentNumber"] = model.StudentNumber;

            return RedirectToAction("Login");
        }
    }
}
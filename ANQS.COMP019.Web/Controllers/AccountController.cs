using ANQS.COMP019.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace ANQS.COMP019.Web.Controllers
{
    public class AccountController : Controller
    {
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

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
    }
}
using System.Diagnostics;
using LibraryManagementSystem.Models;
using LibraryManagementSystem.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagementSystem.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly AuthService _authService;

        public HomeController(ILogger<HomeController> logger, AuthService authService)
        {
            _logger = logger;
            _authService = authService;
        }

        public IActionResult Index()
        {
            // If not authenticated, redirect to login
            if (!_authService.IsAuthenticated())
            {
                return RedirectToAction("Login", "Account");
            }

            // If authenticated, show dashboard based on role
            var roles = _authService.GetCurrentUserRoles();
            ViewBag.UserName = _authService.GetCurrentUserFullName();
            ViewBag.Roles = roles;

            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
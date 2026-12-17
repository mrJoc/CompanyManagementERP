using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using CompanyManagementERP.Data;
using CompanyManagementERP.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CompanyManagementERP.Controllers
{
    public class HomeController : Controller
    {
        private readonly ErpAdoRepository _repo;
        private readonly IConfiguration _config;

        public HomeController(ErpAdoRepository repo, IConfiguration config)
        {
            _repo = repo;
            _config = config;
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction(nameof(Index));
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        // Authenticates ERP admin user and issues encrypted session cookie
        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Login(string username, string password, string? returnUrl = null)
        {
            var expectedUser = _config["ErpAuth:Username"] ?? "admin@companyerp.in";
            var expectedPass = _config["ErpAuth:Password"] ?? "Admin@123";

            if (string.Equals(username?.Trim(), expectedUser, StringComparison.OrdinalIgnoreCase) && password == expectedPass)
            {
                var claims = new List<Claim>
                {
                    new(ClaimTypes.Name, expectedUser),
                    new(ClaimTypes.Role, "ERPAdmin")
                };
                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

                if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Error = "Invalid credentials.";
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login));
        }

        [Authorize]
        public IActionResult Index() => View(_repo.GetDashboard());

        [Authorize]
        public IActionResult Inventory() => View(_repo.GetProducts());

        [Authorize]
        [HttpPost]
        public IActionResult AddProduct(string sku, string name, string category, int stockQty, int reorderLevel, decimal unitPrice)
        {
            if (!string.IsNullOrWhiteSpace(name))
            {
                _repo.AddProduct(new ProductItem
                {
                    Sku = string.IsNullOrWhiteSpace(sku) ? $"SKU-{Random.Shared.Next(200, 999)}" : sku.Trim(),
                    Name = name.Trim(),
                    Category = string.IsNullOrWhiteSpace(category) ? "General" : category.Trim(),
                    StockQty = stockQty,
                    ReorderLevel = reorderLevel > 0 ? reorderLevel : 10,
                    UnitPrice = unitPrice
                });
                TempData["Toast"] = $"Product '{name.Trim()}' added via ADO.NET.";
            }
            return RedirectToAction(nameof(Inventory));
        }

        [Authorize]
        public IActionResult Purchases()
        {
            ViewBag.Products = _repo.GetProducts();
            return View(_repo.GetPurchases());
        }

        // Records supplier purchase and updates product stock inside an atomic ADO.NET transaction
        [Authorize]
        [HttpPost]
        public IActionResult RecordPurchase(int productId, string supplierName, int quantity, decimal totalCost)
        {
            if (productId > 0 && quantity > 0)
            {
                _repo.RecordPurchase(productId, supplierName?.Trim() ?? "Supplier", quantity, totalCost);
                TempData["Toast"] = "Purchase recorded & inventory stock updated atomically.";
            }
            return RedirectToAction(nameof(Purchases));
        }

        [Authorize]
        public IActionResult Employees() => View(_repo.GetEmployees());

        [Authorize]
        [HttpPost]
        public IActionResult AddEmployee(string empCode, string fullName, string department, string designation, string email, decimal baseSalary, int daysPresent)
        {
            if (!string.IsNullOrWhiteSpace(fullName))
            {
                _repo.AddEmployee(new EmployeeRecord
                {
                    EmpCode = string.IsNullOrWhiteSpace(empCode) ? $"EMP-{Random.Shared.Next(100, 999)}" : empCode.Trim(),
                    FullName = fullName.Trim(),
                    Department = string.IsNullOrWhiteSpace(department) ? "Operations" : department.Trim(),
                    Designation = string.IsNullOrWhiteSpace(designation) ? "Executive" : designation.Trim(),
                    Email = email?.Trim() ?? "",
                    BaseSalary = baseSalary,
                    DaysPresent = daysPresent > 0 ? daysPresent : 26,
                    WorkingDays = 26
                });
                TempData["Toast"] = $"Employee '{fullName.Trim()}' added to HR directory.";
            }
            return RedirectToAction(nameof(Employees));
        }

        [Authorize]
        [HttpPost]
        public IActionResult ToggleSalaryPaid(int id)
        {
            _repo.ToggleSalaryPaid(id);
            TempData["Toast"] = "Employee salary status updated.";
            return RedirectToAction(nameof(Employees));
        }

        [Authorize]
        public IActionResult Expenses() => View(_repo.GetExpenses());

        [Authorize]
        [HttpPost]
        public IActionResult AddExpense(string expenseType, string title, decimal amount)
        {
            if (!string.IsNullOrWhiteSpace(title) && amount > 0)
            {
                _repo.AddExpense(expenseType ?? "Direct", title.Trim(), amount);
                TempData["Toast"] = $"{expenseType} expense recorded.";
            }
            return RedirectToAction(nameof(Expenses));
        }
    }
}

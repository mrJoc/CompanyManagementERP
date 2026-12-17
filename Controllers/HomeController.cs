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

        // Role-based user directory (Admin, HRManager, InventoryManager)
        private static readonly Dictionary<string, (string Password, string Role)> _users = new(StringComparer.OrdinalIgnoreCase)
        {
            ["admin@companyerp.in"] = ("Admin@123", "Admin"),
            ["hr@companyerp.in"] = ("Hr@123", "HRManager"),
            ["inventory@companyerp.in"] = ("Inv@123", "InventoryManager")
        };

        public HomeController(ErpAdoRepository repo)
        {
            _repo = repo;
        }

        private string CurrentUser => User.Identity?.Name ?? "Anonymous";
        private string CurrentRole => User.FindFirstValue(ClaimTypes.Role) ?? "Guest";

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction(nameof(Index));
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        // Authenticates user, assigns role permissions, and logs login timestamp in AuditLogs
        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Login(string username, string password, string? returnUrl = null)
        {
            var key = username?.Trim() ?? "";
            if (_users.TryGetValue(key, out var account) && account.Password == password)
            {
                var claims = new List<Claim>
                {
                    new(ClaimTypes.Name, key),
                    new(ClaimTypes.Role, account.Role)
                };
                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

                _repo.LogAudit(key, account.Role, "Login", "Signed into CompanyERP portal.");

                if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Error = "Invalid username or password.";
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            _repo.LogAudit(CurrentUser, CurrentRole, "Logout", "Signed out of CompanyERP portal.");
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login));
        }

        [Authorize]
        public IActionResult Index() => View(_repo.GetDashboard());

        [Authorize]
        public IActionResult Inventory() => View(_repo.GetProducts());

        // Restricted to Admin and InventoryManager roles
        [Authorize(Roles = "Admin,InventoryManager")]
        [HttpPost]
        public IActionResult AddProduct(string sku, string name, string category, int stockQty, int reorderLevel, decimal unitPrice)
        {
            if (!string.IsNullOrWhiteSpace(name))
            {
                var finalSku = string.IsNullOrWhiteSpace(sku) ? $"SKU-{Random.Shared.Next(200, 999)}" : sku.Trim();
                _repo.AddProduct(new ProductItem
                {
                    Sku = finalSku,
                    Name = name.Trim(),
                    Category = string.IsNullOrWhiteSpace(category) ? "General" : category.Trim(),
                    StockQty = stockQty,
                    ReorderLevel = reorderLevel > 0 ? reorderLevel : 10,
                    UnitPrice = unitPrice
                });
                _repo.LogAudit(CurrentUser, CurrentRole, "Add Product", $"Added {name.Trim()} ({finalSku}), Qty={stockQty}");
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

        // Restricted to Admin and InventoryManager roles; runs atomic ADO.NET transaction
        [Authorize(Roles = "Admin,InventoryManager")]
        [HttpPost]
        public IActionResult RecordPurchase(int productId, string supplierName, int quantity, decimal totalCost)
        {
            if (productId > 0 && quantity > 0)
            {
                _repo.RecordPurchase(productId, supplierName?.Trim() ?? "Supplier", quantity, totalCost);
                _repo.LogAudit(CurrentUser, CurrentRole, "Record Purchase", $"ProductId={productId}, Supplier={supplierName}, Qty={quantity}, Cost=Rs.{totalCost:N0}");
                TempData["Toast"] = "Purchase recorded & inventory stock updated atomically.";
            }
            return RedirectToAction(nameof(Purchases));
        }

        [Authorize]
        public IActionResult Employees() => View(_repo.GetEmployees());

        // Restricted to Admin and HRManager roles
        [Authorize(Roles = "Admin,HRManager")]
        [HttpPost]
        public IActionResult AddEmployee(string empCode, string fullName, string department, string designation, string email, decimal baseSalary, int daysPresent)
        {
            if (!string.IsNullOrWhiteSpace(fullName))
            {
                var code = string.IsNullOrWhiteSpace(empCode) ? $"EMP-{Random.Shared.Next(100, 999)}" : empCode.Trim();
                _repo.AddEmployee(new EmployeeRecord
                {
                    EmpCode = code,
                    FullName = fullName.Trim(),
                    Department = string.IsNullOrWhiteSpace(department) ? "Operations" : department.Trim(),
                    Designation = string.IsNullOrWhiteSpace(designation) ? "Executive" : designation.Trim(),
                    Email = email?.Trim() ?? "",
                    BaseSalary = baseSalary,
                    DaysPresent = daysPresent > 0 ? daysPresent : 26,
                    WorkingDays = 26
                });
                _repo.LogAudit(CurrentUser, CurrentRole, "Add Employee", $"Added {fullName.Trim()} ({code}) in {department}");
                TempData["Toast"] = $"Employee '{fullName.Trim()}' added to HR directory.";
            }
            return RedirectToAction(nameof(Employees));
        }

        // Restricted to Admin and HRManager roles
        [Authorize(Roles = "Admin,HRManager")]
        [HttpPost]
        public IActionResult ToggleSalaryPaid(int id)
        {
            _repo.ToggleSalaryPaid(id);
            _repo.LogAudit(CurrentUser, CurrentRole, "Salary Update", $"Toggled salary disbursement status for EmployeeId={id}");
            TempData["Toast"] = "Employee salary status updated.";
            return RedirectToAction(nameof(Employees));
        }

        [Authorize]
        public IActionResult Expenses() => View(_repo.GetExpenses());

        // Restricted to Admin role only
        [Authorize(Roles = "Admin")]
        [HttpPost]
        public IActionResult AddExpense(string expenseType, string title, decimal amount)
        {
            if (!string.IsNullOrWhiteSpace(title) && amount > 0)
            {
                _repo.AddExpense(expenseType ?? "Direct", title.Trim(), amount);
                _repo.LogAudit(CurrentUser, CurrentRole, "Add Expense", $"{expenseType}: {title.Trim()} (Rs.{amount:N0})");
                TempData["Toast"] = $"{expenseType} expense recorded.";
            }
            return RedirectToAction(nameof(Expenses));
        }

        // Displays Profit & Loss, GST/Tax Summary, Sales, and CSR Management
        [Authorize]
        public IActionResult Finance()
        {
            ViewBag.Dashboard = _repo.GetDashboard();
            ViewBag.Products = _repo.GetProducts();
            ViewBag.Sales = _repo.GetSales();
            return View(_repo.GetCsrInitiatives());
        }

        // Records a customer sale with GST calculation and stock decrement in ADO.NET
        [Authorize(Roles = "Admin,InventoryManager")]
        [HttpPost]
        public IActionResult RecordSale(int productId, string customerName, int quantity, decimal gstPercent)
        {
            if (productId > 0 && quantity > 0)
            {
                _repo.RecordSale(productId, customerName?.Trim() ?? "Customer", quantity, gstPercent > 0 ? gstPercent : 18);
                _repo.LogAudit(CurrentUser, CurrentRole, "Record Sale", $"ProductId={productId}, Customer={customerName}, Qty={quantity}, GST={gstPercent}%");
                TempData["Toast"] = "Sale recorded with GST & stock updated.";
            }
            return RedirectToAction(nameof(Finance));
        }

        // Adds a Corporate Social Responsibility (CSR) initiative (Admin only)
        [Authorize(Roles = "Admin")]
        [HttpPost]
        public IActionResult AddCsrInitiative(string title, string category, decimal budgetAllocated, decimal amountSpent)
        {
            if (!string.IsNullOrWhiteSpace(title))
            {
                _repo.AddCsrInitiative(title.Trim(), category ?? "Education", budgetAllocated, amountSpent);
                _repo.LogAudit(CurrentUser, CurrentRole, "Add CSR Initiative", $"{title.Trim()} ({category}), Spent=Rs.{amountSpent:N0}");
                TempData["Toast"] = $"CSR initiative '{title.Trim()}' recorded.";
            }
            return RedirectToAction(nameof(Finance));
        }

        // Displays user login history, timestamps, and role permission audit trail
        [Authorize]
        public IActionResult AuditLogs() => View(_repo.GetAuditLogs());
    }
}

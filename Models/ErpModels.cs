using System;
using System.Collections.Generic;

namespace CompanyManagementERP.Models
{
    public class ProductItem
    {
        public int Id { get; set; }
        public string Sku { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public int StockQty { get; set; }
        public int ReorderLevel { get; set; } = 10;
        public decimal UnitPrice { get; set; }

        // Flags items whose current stock is at or below the reorder threshold
        public bool IsLowStock => StockQty <= ReorderLevel;
    }

    public class EmployeeRecord
    {
        public int Id { get; set; }
        public string EmpCode { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public string Designation { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public decimal BaseSalary { get; set; }
        public int DaysPresent { get; set; } = 26;
        public int WorkingDays { get; set; } = 26;
        public bool SalaryPaid { get; set; }

        // Calculates pro-rated net salary from attendance days
        public decimal NetSalary =>
            WorkingDays > 0 ? Math.Round(BaseSalary * DaysPresent / WorkingDays, 0) : BaseSalary;
    }

    public class PurchaseOrder
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string SupplierName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal TotalCost { get; set; }
        public DateTime PurchasedAt { get; set; } = DateTime.Now;
    }

    public class ExpenseEntry
    {
        public int Id { get; set; }
        public string ExpenseType { get; set; } = "Direct";
        public string Title { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public DateTime RecordedAt { get; set; } = DateTime.Now;
    }

    public class AuditLogEntry
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.Now;
    }

    public class CsrInitiative
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Category { get; set; } = "Education";
        public decimal BudgetAllocated { get; set; }
        public decimal AmountSpent { get; set; }
        public string Status { get; set; } = "Active";
        public DateTime RecordedAt { get; set; } = DateTime.Now;
    }

    public class SaleRecord
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal Subtotal { get; set; }
        public decimal GstPercent { get; set; } = 18;
        public decimal GstAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public DateTime SoldAt { get; set; } = DateTime.Now;
    }

    public class ErpDashboardViewModel
    {
        public int TotalProducts { get; set; }
        public int LowStockCount { get; set; }
        public decimal InventoryValue { get; set; }
        public int TotalEmployees { get; set; }
        public decimal MonthlyPayroll { get; set; }
        public decimal TotalPurchases { get; set; }
        public decimal DirectExpenses { get; set; }
        public decimal IndirectExpenses { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal TotalGstCollected { get; set; }
        public decimal TotalCsrSpent { get; set; }
        public decimal NetProfit { get; set; }
        public decimal EstimatedCorpTax { get; set; }
        public List<ProductItem> LowStockItems { get; set; } = new();
        public List<ExpenseEntry> RecentExpenses { get; set; } = new();
    }
}

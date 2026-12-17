using System;
using System.Collections.Generic;
using System.IO;
using CompanyManagementERP.Models;
using Microsoft.Data.Sqlite;

namespace CompanyManagementERP.Data
{
    /// <summary>
    /// Pure ADO.NET repository using parameterized SQL commands, DataReader mapping,
    /// and explicit database transactions without any ORM layer.
    /// </summary>
    public class ErpAdoRepository
    {
        private readonly string _connStr;

        public ErpAdoRepository(IWebHostEnvironment env)
        {
            var dataDir = Path.Combine(env.ContentRootPath, "App_Data");
            Directory.CreateDirectory(dataDir);
            var dbPath = Path.Combine(dataDir, "company_erp.db");
            _connStr = $"Data Source={dbPath}";
            InitializeSchemaAndSeed();
        }

        // Creates relational tables and seeds initial ERP data on first startup
        private void InitializeSchemaAndSeed()
        {
            using var conn = new SqliteConnection(_connStr);
            conn.Open();

            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    CREATE TABLE IF NOT EXISTS Products (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Sku TEXT NOT NULL,
                        Name TEXT NOT NULL,
                        Category TEXT NOT NULL,
                        StockQty INTEGER NOT NULL,
                        ReorderLevel INTEGER NOT NULL,
                        UnitPrice REAL NOT NULL
                    );
                    CREATE TABLE IF NOT EXISTS Employees (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        EmpCode TEXT NOT NULL,
                        FullName TEXT NOT NULL,
                        Department TEXT NOT NULL,
                        Designation TEXT NOT NULL,
                        Email TEXT NOT NULL,
                        BaseSalary REAL NOT NULL,
                        DaysPresent INTEGER NOT NULL,
                        WorkingDays INTEGER NOT NULL,
                        SalaryPaid INTEGER NOT NULL DEFAULT 0
                    );
                    CREATE TABLE IF NOT EXISTS Purchases (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        ProductId INTEGER NOT NULL,
                        ProductName TEXT NOT NULL,
                        SupplierName TEXT NOT NULL,
                        Quantity INTEGER NOT NULL,
                        TotalCost REAL NOT NULL,
                        PurchasedAt TEXT NOT NULL
                    );
                    CREATE TABLE IF NOT EXISTS Expenses (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        ExpenseType TEXT NOT NULL,
                        Title TEXT NOT NULL,
                        Amount REAL NOT NULL,
                        RecordedAt TEXT NOT NULL
                    );
                    CREATE TABLE IF NOT EXISTS AuditLogs (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Username TEXT NOT NULL,
                        Role TEXT NOT NULL,
                        Action TEXT NOT NULL,
                        Details TEXT NOT NULL,
                        Timestamp TEXT NOT NULL
                    );
                    CREATE TABLE IF NOT EXISTS Sales (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        ProductId INTEGER NOT NULL,
                        ProductName TEXT NOT NULL,
                        CustomerName TEXT NOT NULL,
                        Quantity INTEGER NOT NULL,
                        Subtotal REAL NOT NULL,
                        GstPercent REAL NOT NULL,
                        GstAmount REAL NOT NULL,
                        TotalAmount REAL NOT NULL,
                        SoldAt TEXT NOT NULL
                    );
                    CREATE TABLE IF NOT EXISTS CsrInitiatives (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Title TEXT NOT NULL,
                        Category TEXT NOT NULL,
                        BudgetAllocated REAL NOT NULL,
                        AmountSpent REAL NOT NULL,
                        Status TEXT NOT NULL,
                        RecordedAt TEXT NOT NULL
                    );";
                cmd.ExecuteNonQuery();
            }

            using var checkCmd = conn.CreateCommand();
            checkCmd.CommandText = "SELECT COUNT(1) FROM Products;";
            var count = Convert.ToInt32(checkCmd.ExecuteScalar());
            if (count == 0)
            {
                using var tx = conn.BeginTransaction();
                using var seedCmd = conn.CreateCommand();
                seedCmd.Transaction = tx;
                seedCmd.CommandText = @"
                    INSERT INTO Products (Sku, Name, Category, StockQty, ReorderLevel, UnitPrice) VALUES
                    ('SKU-101', 'Industrial Barcode Scanner', 'Hardware', 28, 10, 4200),
                    ('SKU-102', 'Thermal Receipt Printer', 'Hardware', 6, 10, 6800),
                    ('SKU-103', 'A4 Thermal Paper Box (50 Rolls)', 'Consumables', 45, 15, 1450);

                    INSERT INTO Employees (EmpCode, FullName, Department, Designation, Email, BaseSalary, DaysPresent, WorkingDays, SalaryPaid) VALUES
                    ('EMP-001', 'Amitabh Joshi', 'Engineering', 'Senior .NET Developer', 'amitabh@companyerp.in', 68000, 25, 26, 0),
                    ('EMP-002', 'Neha Kulkarni', 'HR & Operations', 'HR Manager', 'neha.hr@companyerp.in', 52000, 26, 26, 1),
                    ('EMP-003', 'Vikram Bisht', 'Supply Chain', 'Inventory Lead', 'vikram@companyerp.in', 41000, 24, 26, 0);

                    INSERT INTO Purchases (ProductId, ProductName, SupplierName, Quantity, TotalCost, PurchasedAt) VALUES
                    (1, 'Industrial Barcode Scanner', 'Apex Tech Distributors', 20, 84000, @dt);

                    INSERT INTO Expenses (ExpenseType, Title, Amount, RecordedAt) VALUES
                    ('Direct', 'Raw Packaging & Freight', 14500, @dt),
                    ('Indirect', 'Cloud Hosting & Office Utilities', 9200, @dt);

                    INSERT INTO Sales (ProductId, ProductName, CustomerName, Quantity, Subtotal, GstPercent, GstAmount, TotalAmount, SoldAt) VALUES
                    (1, 'Industrial Barcode Scanner', 'Himalayan Retail Pvt Ltd', 45, 240000, 18, 43200, 283200, @dt),
                    (2, 'Thermal Receipt Printer', 'Metro Mart Logistics', 20, 165000, 18, 29700, 194700, @dt);

                    INSERT INTO CsrInitiatives (Title, Category, BudgetAllocated, AmountSpent, Status, RecordedAt) VALUES
                    ('Rural Digital Literacy & School Lab', 'Education', 15000, 12000, 'Active', @dt),
                    ('Clean Drinking Water & Tree Plantation', 'Environment', 10000, 6500, 'Active', @dt);";
                seedCmd.Parameters.AddWithValue("@dt", DateTime.Now.ToString("O"));
                seedCmd.ExecuteNonQuery();
                tx.Commit();
            }
        }

        public List<ProductItem> GetProducts()
        {
            var list = new List<ProductItem>();
            using var conn = new SqliteConnection(_connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, Sku, Name, Category, StockQty, ReorderLevel, UnitPrice FROM Products ORDER BY Id DESC;";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new ProductItem
                {
                    Id = reader.GetInt32(0),
                    Sku = reader.GetString(1),
                    Name = reader.GetString(2),
                    Category = reader.GetString(3),
                    StockQty = reader.GetInt32(4),
                    ReorderLevel = reader.GetInt32(5),
                    UnitPrice = Convert.ToDecimal(reader.GetDouble(6))
                });
            }
            return list;
        }

        public void AddProduct(ProductItem p)
        {
            using var conn = new SqliteConnection(_connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO Products (Sku, Name, Category, StockQty, ReorderLevel, UnitPrice) VALUES (@sku, @name, @cat, @qty, @reorder, @price);";
            cmd.Parameters.AddWithValue("@sku", p.Sku);
            cmd.Parameters.AddWithValue("@name", p.Name);
            cmd.Parameters.AddWithValue("@cat", p.Category);
            cmd.Parameters.AddWithValue("@qty", p.StockQty);
            cmd.Parameters.AddWithValue("@reorder", p.ReorderLevel);
            cmd.Parameters.AddWithValue("@price", (double)p.UnitPrice);
            cmd.ExecuteNonQuery();
        }

        // Executes an atomic ADO.NET transaction: inserts purchase record and increments product stock
        public void RecordPurchase(int productId, string supplierName, int quantity, decimal totalCost)
        {
            using var conn = new SqliteConnection(_connStr);
            conn.Open();
            using var tx = conn.BeginTransaction();

            string prodName = "Product";
            using (var findCmd = conn.CreateCommand())
            {
                findCmd.Transaction = tx;
                findCmd.CommandText = "SELECT Name FROM Products WHERE Id = @id;";
                findCmd.Parameters.AddWithValue("@id", productId);
                prodName = Convert.ToString(findCmd.ExecuteScalar()) ?? "Product";
            }

            using (var updCmd = conn.CreateCommand())
            {
                updCmd.Transaction = tx;
                updCmd.CommandText = "UPDATE Products SET StockQty = StockQty + @qty WHERE Id = @id;";
                updCmd.Parameters.AddWithValue("@qty", quantity);
                updCmd.Parameters.AddWithValue("@id", productId);
                updCmd.ExecuteNonQuery();
            }

            using (var insCmd = conn.CreateCommand())
            {
                insCmd.Transaction = tx;
                insCmd.CommandText = "INSERT INTO Purchases (ProductId, ProductName, SupplierName, Quantity, TotalCost, PurchasedAt) VALUES (@pid, @pname, @sup, @qty, @cost, @dt);";
                insCmd.Parameters.AddWithValue("@pid", productId);
                insCmd.Parameters.AddWithValue("@pname", prodName);
                insCmd.Parameters.AddWithValue("@sup", supplierName);
                insCmd.Parameters.AddWithValue("@qty", quantity);
                insCmd.Parameters.AddWithValue("@cost", (double)totalCost);
                insCmd.Parameters.AddWithValue("@dt", DateTime.Now.ToString("O"));
                insCmd.ExecuteNonQuery();
            }

            tx.Commit();
        }

        public List<PurchaseOrder> GetPurchases()
        {
            var list = new List<PurchaseOrder>();
            using var conn = new SqliteConnection(_connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, ProductId, ProductName, SupplierName, Quantity, TotalCost, PurchasedAt FROM Purchases ORDER BY Id DESC;";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new PurchaseOrder
                {
                    Id = reader.GetInt32(0),
                    ProductId = reader.GetInt32(1),
                    ProductName = reader.GetString(2),
                    SupplierName = reader.GetString(3),
                    Quantity = reader.GetInt32(4),
                    TotalCost = Convert.ToDecimal(reader.GetDouble(5)),
                    PurchasedAt = DateTime.Parse(reader.GetString(6))
                });
            }
            return list;
        }

        public List<EmployeeRecord> GetEmployees()
        {
            var list = new List<EmployeeRecord>();
            using var conn = new SqliteConnection(_connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, EmpCode, FullName, Department, Designation, Email, BaseSalary, DaysPresent, WorkingDays, SalaryPaid FROM Employees ORDER BY Id DESC;";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new EmployeeRecord
                {
                    Id = reader.GetInt32(0),
                    EmpCode = reader.GetString(1),
                    FullName = reader.GetString(2),
                    Department = reader.GetString(3),
                    Designation = reader.GetString(4),
                    Email = reader.GetString(5),
                    BaseSalary = Convert.ToDecimal(reader.GetDouble(6)),
                    DaysPresent = reader.GetInt32(7),
                    WorkingDays = reader.GetInt32(8),
                    SalaryPaid = reader.GetInt32(9) == 1
                });
            }
            return list;
        }

        public void AddEmployee(EmployeeRecord emp)
        {
            using var conn = new SqliteConnection(_connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO Employees (EmpCode, FullName, Department, Designation, Email, BaseSalary, DaysPresent, WorkingDays, SalaryPaid) VALUES (@code, @name, @dept, @desig, @email, @sal, @days, @work, 0);";
            cmd.Parameters.AddWithValue("@code", emp.EmpCode);
            cmd.Parameters.AddWithValue("@name", emp.FullName);
            cmd.Parameters.AddWithValue("@dept", emp.Department);
            cmd.Parameters.AddWithValue("@desig", emp.Designation);
            cmd.Parameters.AddWithValue("@email", emp.Email);
            cmd.Parameters.AddWithValue("@sal", (double)emp.BaseSalary);
            cmd.Parameters.AddWithValue("@days", emp.DaysPresent);
            cmd.Parameters.AddWithValue("@work", emp.WorkingDays);
            cmd.ExecuteNonQuery();
        }

        public void ToggleSalaryPaid(int empId)
        {
            using var conn = new SqliteConnection(_connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE Employees SET SalaryPaid = CASE WHEN SalaryPaid = 1 THEN 0 ELSE 1 END WHERE Id = @id;";
            cmd.Parameters.AddWithValue("@id", empId);
            cmd.ExecuteNonQuery();
        }

        public List<ExpenseEntry> GetExpenses()
        {
            var list = new List<ExpenseEntry>();
            using var conn = new SqliteConnection(_connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, ExpenseType, Title, Amount, RecordedAt FROM Expenses ORDER BY Id DESC;";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new ExpenseEntry
                {
                    Id = reader.GetInt32(0),
                    ExpenseType = reader.GetString(1),
                    Title = reader.GetString(2),
                    Amount = Convert.ToDecimal(reader.GetDouble(3)),
                    RecordedAt = DateTime.Parse(reader.GetString(4))
                });
            }
            return list;
        }

        public void AddExpense(string type, string title, decimal amount)
        {
            using var conn = new SqliteConnection(_connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO Expenses (ExpenseType, Title, Amount, RecordedAt) VALUES (@type, @title, @amt, @dt);";
            cmd.Parameters.AddWithValue("@type", type);
            cmd.Parameters.AddWithValue("@title", title);
            cmd.Parameters.AddWithValue("@amt", (double)amount);
            cmd.Parameters.AddWithValue("@dt", DateTime.Now.ToString("O"));
            cmd.ExecuteNonQuery();
        }

        // Records user login, logout, and data modification audit trail in ADO.NET
        public void LogAudit(string username, string role, string action, string details)
        {
            using var conn = new SqliteConnection(_connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO AuditLogs (Username, Role, Action, Details, Timestamp) VALUES (@u, @r, @a, @d, @ts);";
            cmd.Parameters.AddWithValue("@u", username);
            cmd.Parameters.AddWithValue("@r", role);
            cmd.Parameters.AddWithValue("@a", action);
            cmd.Parameters.AddWithValue("@d", details);
            cmd.Parameters.AddWithValue("@ts", DateTime.Now.ToString("O"));
            cmd.ExecuteNonQuery();
        }

        public List<AuditLogEntry> GetAuditLogs()
        {
            var list = new List<AuditLogEntry>();
            using var conn = new SqliteConnection(_connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, Username, Role, Action, Details, Timestamp FROM AuditLogs ORDER BY Id DESC LIMIT 100;";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new AuditLogEntry
                {
                    Id = reader.GetInt32(0),
                    Username = reader.GetString(1),
                    Role = reader.GetString(2),
                    Action = reader.GetString(3),
                    Details = reader.GetString(4),
                    Timestamp = DateTime.Parse(reader.GetString(5))
                });
            }
            return list;
        }

        // Executes an atomic ADO.NET transaction: records customer sale, calculates GST, and decrements stock
        public void RecordSale(int productId, string customerName, int quantity, decimal gstPercent)
        {
            using var conn = new SqliteConnection(_connStr);
            conn.Open();
            using var tx = conn.BeginTransaction();

            string prodName = "Product";
            decimal unitPrice = 0;
            using (var findCmd = conn.CreateCommand())
            {
                findCmd.Transaction = tx;
                findCmd.CommandText = "SELECT Name, UnitPrice FROM Products WHERE Id = @id;";
                findCmd.Parameters.AddWithValue("@id", productId);
                using var r = findCmd.ExecuteReader();
                if (r.Read())
                {
                    prodName = r.GetString(0);
                    unitPrice = Convert.ToDecimal(r.GetDouble(1));
                }
            }

            using (var updCmd = conn.CreateCommand())
            {
                updCmd.Transaction = tx;
                updCmd.CommandText = "UPDATE Products SET StockQty = MAX(0, StockQty - @qty) WHERE Id = @id;";
                updCmd.Parameters.AddWithValue("@qty", quantity);
                updCmd.Parameters.AddWithValue("@id", productId);
                updCmd.ExecuteNonQuery();
            }

            var subtotal = unitPrice * quantity;
            var gstAmt = Math.Round(subtotal * gstPercent / 100m, 2);
            var totalAmt = subtotal + gstAmt;

            using (var insCmd = conn.CreateCommand())
            {
                insCmd.Transaction = tx;
                insCmd.CommandText = "INSERT INTO Sales (ProductId, ProductName, CustomerName, Quantity, Subtotal, GstPercent, GstAmount, TotalAmount, SoldAt) VALUES (@pid, @pname, @cust, @qty, @sub, @gp, @ga, @tot, @dt);";
                insCmd.Parameters.AddWithValue("@pid", productId);
                insCmd.Parameters.AddWithValue("@pname", prodName);
                insCmd.Parameters.AddWithValue("@cust", customerName);
                insCmd.Parameters.AddWithValue("@qty", quantity);
                insCmd.Parameters.AddWithValue("@sub", (double)subtotal);
                insCmd.Parameters.AddWithValue("@gp", (double)gstPercent);
                insCmd.Parameters.AddWithValue("@ga", (double)gstAmt);
                insCmd.Parameters.AddWithValue("@tot", (double)totalAmt);
                insCmd.Parameters.AddWithValue("@dt", DateTime.Now.ToString("O"));
                insCmd.ExecuteNonQuery();
            }

            tx.Commit();
        }

        public List<SaleRecord> GetSales()
        {
            var list = new List<SaleRecord>();
            using var conn = new SqliteConnection(_connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, ProductId, ProductName, CustomerName, Quantity, Subtotal, GstPercent, GstAmount, TotalAmount, SoldAt FROM Sales ORDER BY Id DESC;";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new SaleRecord
                {
                    Id = reader.GetInt32(0),
                    ProductId = reader.GetInt32(1),
                    ProductName = reader.GetString(2),
                    CustomerName = reader.GetString(3),
                    Quantity = reader.GetInt32(4),
                    Subtotal = Convert.ToDecimal(reader.GetDouble(5)),
                    GstPercent = Convert.ToDecimal(reader.GetDouble(6)),
                    GstAmount = Convert.ToDecimal(reader.GetDouble(7)),
                    TotalAmount = Convert.ToDecimal(reader.GetDouble(8)),
                    SoldAt = DateTime.Parse(reader.GetString(9))
                });
            }
            return list;
        }

        public List<CsrInitiative> GetCsrInitiatives()
        {
            var list = new List<CsrInitiative>();
            using var conn = new SqliteConnection(_connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, Title, Category, BudgetAllocated, AmountSpent, Status, RecordedAt FROM CsrInitiatives ORDER BY Id DESC;";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new CsrInitiative
                {
                    Id = reader.GetInt32(0),
                    Title = reader.GetString(1),
                    Category = reader.GetString(2),
                    BudgetAllocated = Convert.ToDecimal(reader.GetDouble(3)),
                    AmountSpent = Convert.ToDecimal(reader.GetDouble(4)),
                    Status = reader.GetString(5),
                    RecordedAt = DateTime.Parse(reader.GetString(6))
                });
            }
            return list;
        }

        public void AddCsrInitiative(string title, string category, decimal budget, decimal spent)
        {
            using var conn = new SqliteConnection(_connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO CsrInitiatives (Title, Category, BudgetAllocated, AmountSpent, Status, RecordedAt) VALUES (@t, @c, @b, @s, 'Active', @dt);";
            cmd.Parameters.AddWithValue("@t", title);
            cmd.Parameters.AddWithValue("@c", category);
            cmd.Parameters.AddWithValue("@b", (double)budget);
            cmd.Parameters.AddWithValue("@s", (double)spent);
            cmd.Parameters.AddWithValue("@dt", DateTime.Now.ToString("O"));
            cmd.ExecuteNonQuery();
        }

        public ErpDashboardViewModel GetDashboard()
        {
            var products = GetProducts();
            var employees = GetEmployees();
            var purchases = GetPurchases();
            var expenses = GetExpenses();
            var sales = GetSales();
            var csrList = GetCsrInitiatives();

            decimal invVal = 0;
            var lowItems = new List<ProductItem>();
            foreach (var p in products)
            {
                invVal += p.StockQty * p.UnitPrice;
                if (p.IsLowStock) lowItems.Add(p);
            }

            decimal payroll = 0;
            foreach (var e in employees) payroll += e.NetSalary;

            decimal totalPurch = 0;
            foreach (var pu in purchases) totalPurch += pu.TotalCost;

            decimal direct = 0, indirect = 0;
            foreach (var ex in expenses)
            {
                if (ex.ExpenseType == "Direct") direct += ex.Amount;
                else indirect += ex.Amount;
            }

            decimal totalRev = 0, totalGst = 0;
            foreach (var s in sales)
            {
                totalRev += s.Subtotal;
                totalGst += s.GstAmount;
            }

            decimal totalCsr = 0;
            foreach (var c in csrList) totalCsr += c.AmountSpent;

            var grossProfit = totalRev - totalPurch - payroll - direct - indirect - totalCsr;
            var estTax = grossProfit > 0 ? Math.Round(grossProfit * 0.25m, 0) : 0;

            return new ErpDashboardViewModel
            {
                TotalProducts = products.Count,
                LowStockCount = lowItems.Count,
                InventoryValue = invVal,
                TotalEmployees = employees.Count,
                MonthlyPayroll = payroll,
                TotalPurchases = totalPurch,
                DirectExpenses = direct,
                IndirectExpenses = indirect,
                TotalRevenue = totalRev,
                TotalGstCollected = totalGst,
                TotalCsrSpent = totalCsr,
                NetProfit = grossProfit - estTax,
                EstimatedCorpTax = estTax,
                LowStockItems = lowItems,
                RecentExpenses = expenses.Count > 5 ? expenses.GetRange(0, 5) : expenses
            };
        }
    }
}

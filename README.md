# Company Management ERP — ASP.NET Core MVC & ADO.NET (C#)

An enterprise **Company Management ERP** built with **C#, ASP.NET Core MVC (.NET 10), and pure ADO.NET** (`DbConnection`, `DbCommand`, `DbDataReader`, parameterized SQL queries, and explicit database transactions without any ORM).

## Technologies Used
- **Backend & Data Access:** C#, ASP.NET Core MVC (.NET 10), Pure **ADO.NET** (`Microsoft.Data.Sqlite` / SQL-compatible parameterized queries & `BeginTransaction()` atomic updates)
- **Security:** ASP.NET Core Cookie Authentication (`[Authorize]` / `[AllowAnonymous]`)
- **Frontend:** Razor Views (`.cshtml`), HTML5, Clean Corporate CSS (`wwwroot/css/erp.css`)

## Core Modules
- **ERP Dashboard:** Inventory valuation, low-stock alerts, active employee count, monthly payroll, and purchase/expense totals.
- **Inventory & Product Management:** SKU catalog, stock quantities, reorder-level alerts.
- **Purchase Orders:** Atomic ADO.NET transactions that record supplier purchases and auto-increment product stock.
- **HR, Employee & Salary Payroll:** Employee directory, attendance-based pro-rated salary calculation, and 1-click salary disbursement.
- **Direct & Indirect Expenses:** Expense categorization and ledger tracking.

## Demo Login
- **Username:** `admin@companyerp.in`
- **Password:** `Admin@123`

## Run Locally
```bash
dotnet run
```

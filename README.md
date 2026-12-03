# 🏪 InventoryPOS — Enterprise Inventory & Point-of-Sale System

![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge&logo=dotnet)
![WPF](https://img.shields.io/badge/WPF-Desktop-0078D4?style=for-the-badge&logo=windows)
![SQL Server](https://img.shields.io/badge/SQL%20Server-2022-CC2927?style=for-the-badge&logo=microsoftsqlserver)
![Entity Framework](https://img.shields.io/badge/EF%20Core-8.0-512BD4?style=for-the-badge)
![License](https://img.shields.io/badge/License-MIT-green?style=for-the-badge)

A full-featured **Enterprise Inventory Management & Point-of-Sale (POS)** desktop application built with **WPF (.NET 8)**, following **Clean Architecture** principles. Designed for retail businesses to manage products, process sales, track stock, and generate insights — all in a fast, local desktop experience.

---

## ✨ Features

| Module | Description |
|---|---|
| 🔐 **Authentication** | Secure login with BCrypt hashing, role-based access, account lockout after 5 failed attempts |
| 📦 **Product Management** | Full CRUD — add/edit/delete products with SKU, barcode, category, brand, supplier, cost/sell price, stock levels |
| 🛒 **Point of Sale (POS)** | Fast checkout terminal — barcode/search lookup, cart management, discount application, payment processing |
| 📊 **Dashboard** | Real-time KPIs — total sales, low-stock alerts, revenue charts via LiveCharts2 |
| 🏷️ **Categories & Brands** | Organize your product catalog with hierarchical categories and brand associations |
| 🚚 **Suppliers** | Track supplier contacts, outstanding balances, and purchase orders |
| 👥 **Customer Management** | Customer profiles, loyalty points, credit balances, and purchase history |
| 📋 **Purchase Orders** | Create and manage POs with status tracking (Draft → Ordered → Received) |
| 📝 **Inventory Logs** | Full audit trail for every stock movement — sales, adjustments, PO receipts |
| 🔒 **Audit Logs** | Security event tracking — logins, role actions, administrative changes |

---

## 🏗️ Architecture

This project follows **Clean Architecture** (Onion Architecture) with a strict dependency rule — inner layers never depend on outer layers.

```
InventoryPOS/
├── src/
│   ├── InventoryPOS.Domain/          # 🟡 Core: Entities, Enums — no dependencies
│   ├── InventoryPOS.Application/     # 🟠 Use Cases: Interfaces, Business Rules
│   ├── InventoryPOS.Infrastructure/  # 🔵 External: BCrypt Auth Service, 3rd-party integrations
│   ├── InventoryPOS.Persistence/     # 🟢 Data: EF Core DbContext, Repositories, Migrations, Seeding
│   ├── InventoryPOS.Shared/          # ⚪ Cross-cutting: DTOs, helpers, constants
│   └── InventoryPOS.UI/              # 🔴 Presentation: WPF Views, ViewModels (MVVM pattern)
├── tests/
│   ├── InventoryPOS.Tests/           # Unit Tests (domain rules, BCrypt, stock alerts)
│   └── ScratchVerifier/              # Developer scratch/integration testing
├── InventoryPOS/
│   ├── CREDENTIALS.md                # Default seeded user credentials
│   └── SETUP_GUIDE.md                # Step-by-step run & deployment guide
└── InventoryPOS.sln
```

### Layer Dependency Flow

```
UI → Application → Domain
         ↓
  Infrastructure / Persistence
```

---

## 🛠️ Technology Stack

| Layer | Technology |
|---|---|
| **UI Framework** | WPF (.NET 8, Windows) |
| **Architecture Pattern** | Clean Architecture + MVVM |
| **ORM** | Entity Framework Core 8 |
| **Database** | Microsoft SQL Server 2022 |
| **Authentication** | BCrypt.Net-Next (salted hashing) |
| **Charts** | LiveChartsCore.SkiaSharpView.WPF |
| **Dependency Injection** | Microsoft.Extensions.DependencyInjection |
| **Unit Testing** | xUnit / NUnit |
| **Migration Tool** | EF Core Migrations |

---

## ⚙️ Prerequisites

Before running, ensure the following are installed:

- ✅ [**.NET 8.0 SDK**](https://dotnet.microsoft.com/download/dotnet/8.0) — `dotnet --version` should return `8.x`
- ✅ **Microsoft SQL Server 2022** (Express or Developer Edition)
  - Service must be running (`services.msc` → `SQL Server (MSSQLSERVER)`)
- ✅ **Windows OS** (WPF is Windows-only)

---

## 🚀 Getting Started

### 1. Clone the Repository

```bash
git clone https://github.com/YOUR_USERNAME/InventoryPOS.git
cd InventoryPOS
```

### 2. Restore Dependencies

```bash
dotnet restore
```

### 3. Configure Database Connection

The app uses **Windows Authentication** by default. The connection string is:

```
Server=localhost;Database=InventoryPOS_Db;Trusted_Connection=True;TrustServerCertificate=True;
```

> If your SQL Server uses a named instance (e.g., `.\SQLEXPRESS`), update the connection string in:
> `src/InventoryPOS.Persistence/ApplicationDbContext.cs` or `appsettings.json`

### 4. Run the Application

```bash
cd src/InventoryPOS.UI
dotnet run
```

> **On first launch**, the app automatically:
> - Creates the `InventoryPOS_Db` database
> - Applies all migrations
> - Seeds default users, categories, brands, suppliers, and sample products
> - Seeds `Store`, `Tax` (`VatRate`), and `Currency` (`CurrencySymbol`) settings from `appsettings.json` into the `SystemSettings` table.
>
> **Note:** `appsettings.json` Store/Tax/Currency values are **first-run seed defaults only** — once seeded, the `SystemSetting` database table is the single source of truth.

### 5. Login with Default Credentials

| Role | Username | Password |
|---|---|---|
| Super Admin | `admin` | `Admin123!` |
| Store Manager | `manager` | `Manager123!` |
| Cashier | `cashier` | `Cashier123!` |

> ⚠️ Change these credentials after first login in a production environment.

---

## 🗄️ Database Management

### Apply / Reset Migrations Manually

```bash
dotnet ef database update \
  --project src/InventoryPOS.Persistence/InventoryPOS.Persistence.csproj \
  --startup-project src/InventoryPOS.Persistence/InventoryPOS.Persistence.csproj
```

### Add a New Migration

```bash
dotnet ef migrations add <MigrationName> \
  --project src/InventoryPOS.Persistence/InventoryPOS.Persistence.csproj \
  --startup-project src/InventoryPOS.Persistence/InventoryPOS.Persistence.csproj
```

### Drop & Recreate Database

```bash
dotnet ef database drop --force \
  --project src/InventoryPOS.Persistence/InventoryPOS.Persistence.csproj \
  --startup-project src/InventoryPOS.Persistence/InventoryPOS.Persistence.csproj
dotnet ef database update ...
```

---

## 🧪 Running Tests

```bash
dotnet test
```

Tests cover:
- Domain entity business rules
- BCrypt password hashing & verification
- Stock alert threshold logic
- Inventory transaction calculations

---

## 🔐 Security

- **Passwords** are never stored in plain text — BCrypt salted hashing is used (`BCrypt.Net-Next`)
- **Account Lockout**: 5 consecutive failed logins locks the account for **15 minutes**
- **Role-Based Access Control (RBAC)**:
  - `SuperAdmin` — Full access (users, settings, all modules)
  - `StoreManager` — Products, stock, purchase orders, analytics
  - `Cashier` — POS terminal only
- **Audit Logs** track all authentication events and administrative actions

---

## 📁 Key Files

| File | Purpose |
|---|---|
| [`src/InventoryPOS.Domain/Entities.cs`](src/InventoryPOS.Domain/Entities.cs) | All domain entities (Product, Sale, User, etc.) |
| [`src/InventoryPOS.Domain/Enums.cs`](src/InventoryPOS.Domain/Enums.cs) | Domain enumerations (UserRole, PaymentMethod, etc.) |
| [`src/InventoryPOS.Persistence/ApplicationDbContext.cs`](src/InventoryPOS.Persistence/ApplicationDbContext.cs) | EF Core DbContext |
| [`src/InventoryPOS.Persistence/DbInitializer.cs`](src/InventoryPOS.Persistence/DbInitializer.cs) | Database seeding logic |
| [`src/InventoryPOS.UI/ViewModels/PosViewModel.cs`](src/InventoryPOS.UI/ViewModels/PosViewModel.cs) | POS terminal business logic |
| [`src/InventoryPOS.UI/Views/MainWindow.xaml`](src/InventoryPOS.UI/Views/MainWindow.xaml) | Shell window with navigation |
| [`InventoryPOS/CREDENTIALS.md`](InventoryPOS/CREDENTIALS.md) | Default seeded accounts reference |
| [`InventoryPOS/SETUP_GUIDE.md`](InventoryPOS/SETUP_GUIDE.md) | Detailed setup & deployment guide |

---

## 🤝 Contributing

1. Fork the repository
2. Create your feature branch: `git checkout -b feature/amazing-feature`
3. Commit your changes: `git commit -m 'feat: add amazing feature'`
4. Push to the branch: `git push origin feature/amazing-feature`
5. Open a Pull Request

---

## 📄 License

This project is licensed under the **MIT License** — see the [LICENSE](LICENSE) file for details.

---

## 👤 Author

Built with ❤️ as a full-featured enterprise desktop application demonstrating Clean Architecture, MVVM, and modern .NET 8 patterns.

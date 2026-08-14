# Step-by-Step Execution & Deployment Guide

This guide provides complete instructions to launch, compile, run, and deploy the Enterprise Inventory & POS Desktop Application.

---

## 📋 System Prerequisites

Ensure the following tools are installed on your machine:

1. **.NET 8.0 SDK (LTS)**
   - Download: [dotnet.microsoft.com/download/dotnet/8.0](https://dotnet.microsoft.com/download/dotnet/8.0)
   - Verify installation:
     ```powershell
     dotnet --version
     ```
2. **Microsoft SQL Server 2022 (Express or Developer Edition)**
   - Service Name: `MSSQLSERVER`
   - Ensure the SQL Server service is running in Windows Services (`services.msc`).

---

## 🚀 How to Run the Application

### Option A: Running via PowerShell / Command Line

1. Open PowerShell or Command Prompt.
2. Navigate to the project root directory:
   ```powershell
   cd "f:\for fun\desktop\src\InventoryPOS.UI"
   ```
3. Execute the launch command:
   ```powershell
   dotnet run
   ```

---

### Option B: Running via Visual Studio 2022

1. Open Visual Studio 2022.
2. File ➡️ Open ➡️ Project/Solution.
3. Select `f:\for fun\desktop\InventoryPOS.sln`.
4. Set **`InventoryPOS.UI`** as the Startup Project (Right-click `InventoryPOS.UI` -> *Set as Startup Project*).
5. Press **F5** or click **Start** to run.

---

## 🗄️ Database Setup & Migration Commands (If needed)

The application automatically creates and seeds the SQL Server database on first startup. If you wish to manually reset or re-apply migrations:

1. Open terminal at the project root.
2. Run database update command:
   ```powershell
   dotnet ef database update --project src/InventoryPOS.Persistence/InventoryPOS.Persistence.csproj --startup-project src/InventoryPOS.Persistence/InventoryPOS.Persistence.csproj
   ```

---

## 🧪 Running Automated Unit Tests

To verify domain rules, BCrypt password hashing, and stock alert logic:

```powershell
dotnet test
```

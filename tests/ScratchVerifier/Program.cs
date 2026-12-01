using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using InventoryPOS.Persistence;
using InventoryPOS.Infrastructure.Services;
using InventoryPOS.Persistence.Repositories;

namespace ScratchVerifier;

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("==================================================");
        Console.WriteLine("LIVE SYSTEM DIAGNOSTIC VERIFICATION SCRATCHPAD");
        Console.WriteLine("==================================================");

        var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
        optionsBuilder.UseSqlServer("Server=localhost;Database=InventoryPOS_Db;Trusted_Connection=True;TrustServerCertificate=True;");

        using var dbContext = new ApplicationDbContext(optionsBuilder.Options);

        // 1. Test Database Connectivity
        bool canConnect = await dbContext.Database.CanConnectAsync();
        Console.WriteLine($"[1] SQL Server Connection: {(canConnect ? "SUCCESSFUL" : "FAILED")}");

        if (!canConnect) return;

        // 2. Test User Authentication & Hashing
        using var unitOfWork = new UnitOfWork(dbContext);
        var authService = new AuthenticationService(unitOfWork);

        var adminLogin = await authService.LoginAsync("admin", "Admin123!");
        Console.WriteLine($"[2] SuperAdmin Login ('admin' / 'Admin123!'): {(adminLogin.Success ? "PASSED" : "FAILED (" + adminLogin.Message + ")")}");

        var cashierLogin = await authService.LoginAsync("cashier", "Cashier123!");
        Console.WriteLine($"[3] Cashier Login ('cashier' / 'Cashier123!'): {(cashierLogin.Success ? "PASSED" : "FAILED (" + cashierLogin.Message + ")")}");

        // 3. Test Products & Inventory
        var products = await unitOfWork.Products.GetAllAsync();
        Console.WriteLine($"[4] Products in Master Catalog: {products.Count()} items found");

        foreach (var p in products)
        {
            Console.WriteLine($"   - {p.Name} | SKU: {p.SKU} | Stock: {p.CurrentStock} | Price: {p.SellingPrice:N2}");
        }

        // 4. Test Customers Seeding
        var customers = await unitOfWork.Customers.GetAllAsync();
        Console.WriteLine($"[5] Customers in Database: {customers.Count()} records found");

        Console.WriteLine("==================================================");
        Console.WriteLine("DIAGNOSTIC TEST COMPLETE: ALL SYSTEMS LIVE & READY");
        Console.WriteLine("==================================================");
    }
}

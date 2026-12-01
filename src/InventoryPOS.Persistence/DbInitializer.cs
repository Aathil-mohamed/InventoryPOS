using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using InventoryPOS.Application.Common;
using InventoryPOS.Application.Interfaces;
using InventoryPOS.Domain.Entities;
using InventoryPOS.Domain.Enums;

namespace InventoryPOS.Persistence;

public static class DbInitializer
{
    public static async Task SeedAsync(
        ApplicationDbContext context,
        IAuthenticationService authService,
        IConfiguration? configuration = null)
    {
        await context.Database.MigrateAsync();

        // Seed System Settings
        if (!await context.SystemSettings.AnyAsync())
        {
            var vatRateVal = configuration?["Store:VatRate"] ?? configuration?["VatRate"] ?? string.Empty;
            var currencyVal = configuration?["Store:CurrencySymbol"] ?? configuration?["CurrencySymbol"] ?? string.Empty;
            var storeName = configuration?["Store:StoreName"] ?? "InventoryPOS Retail";
            var storeAddr = configuration?["Store:Address"] ?? string.Empty;
            var storePhone = configuration?["Store:Phone"] ?? string.Empty;

            var defaultSettings = new List<SystemSetting>
            {
                new() { Key = SettingKeys.VatRate, Value = vatRateVal, Category = "Tax" },
                new() { Key = SettingKeys.CurrencySymbol, Value = currencyVal, Category = "Currency" },
                new() { Key = SettingKeys.StoreName, Value = storeName, Category = "Store" },
                new() { Key = SettingKeys.StoreAddress, Value = storeAddr, Category = "Store" },
                new() { Key = SettingKeys.StorePhone, Value = storePhone, Category = "Store" }
            };

            await context.SystemSettings.AddRangeAsync(defaultSettings);
            await context.SaveChangesAsync();
        }

        // Seed Default Users if none exist
        if (!await context.Users.AnyAsync())
        {
            var adminUser = new User
            {
                Username = "admin",
                FullName = "Super Administrator",
                Email = "admin@inventorypos.local",
                PasswordHash = authService.HashPassword("Admin123!"),
                Role = UserRole.SuperAdmin,
                IsActive = true
            };

            var cashierUser = new User
            {
                Username = "cashier",
                FullName = "Primary Cashier",
                Email = "cashier@inventorypos.local",
                PasswordHash = authService.HashPassword("Cashier123!"),
                Role = UserRole.Cashier,
                IsActive = true
            };

            var managerUser = new User
            {
                Username = "manager",
                FullName = "Store Manager",
                Email = "manager@inventorypos.local",
                PasswordHash = authService.HashPassword("Manager123!"),
                Role = UserRole.StoreManager,
                IsActive = true
            };

            await context.Users.AddRangeAsync(adminUser, cashierUser, managerUser);
            await context.SaveChangesAsync();
        }

        // Seed Categories & Brands
        if (!await context.Categories.AnyAsync())
        {
            var electronics = new Category { Name = "Electronics", Description = "Electronic devices and accessories" };
            var beverages = new Category { Name = "Beverages", Description = "Drinks, juices, and soda" };
            var snacks = new Category { Name = "Groceries & Snacks", Description = "Food items and packaged snacks" };

            await context.Categories.AddRangeAsync(electronics, beverages, snacks);
            await context.SaveChangesAsync();
        }

        if (!await context.Brands.AnyAsync())
        {
            var samsung = new Brand { Name = "Samsung", Description = "Global tech manufacturer" };
            var cocaCola = new Brand { Name = "Coca-Cola", Description = "Beverage company" };
            var nestle = new Brand { Name = "Nestle", Description = "Food & Drink company" };

            await context.Brands.AddRangeAsync(samsung, cocaCola, nestle);
            await context.SaveChangesAsync();
        }

        // Seed Suppliers
        if (!await context.Suppliers.AnyAsync())
        {
            var mainSupplier = new Supplier
            {
                CompanyName = "Apex Enterprise Distribution",
                ContactPerson = "John Doe",
                Phone = "+1 800 555 0199",
                Email = "supply@apex.com",
                Address = "100 Industrial Parkway, Tech City",
                OutstandingBalance = 0m
            };

            await context.Suppliers.AddAsync(mainSupplier);
            await context.SaveChangesAsync();
        }

        // Seed Initial Products
        if (!await context.Products.AnyAsync())
        {
            var catElectronics = await context.Categories.FirstAsync(c => c.Name == "Electronics");
            var catBeverages = await context.Categories.FirstAsync(c => c.Name == "Beverages");
            var brandSamsung = await context.Brands.FirstAsync(b => b.Name == "Samsung");
            var brandCoke = await context.Brands.FirstAsync(b => b.Name == "Coca-Cola");
            var supplier = await context.Suppliers.FirstAsync();

            var products = new List<Product>
            {
                new Product
                {
                    Name = "Samsung Fast Wireless Charger",
                    SKU = "PRD-SAM-001",
                    Barcode = "8806088123456",
                    Description = "15W Fast Wireless Charging Pad",
                    CategoryId = catElectronics.Id,
                    BrandId = brandSamsung.Id,
                    SupplierId = supplier.Id,
                    CostPrice = 25.00m,
                    SellingPrice = 39.99m,
                    CurrentStock = 50,
                    ReorderLevel = 10
                },
                new Product
                {
                    Name = "Coca-Cola Original 500ml",
                    SKU = "PRD-COK-001",
                    Barcode = "5449000000996",
                    Description = "Cold Carbonated Soft Drink 500ml",
                    CategoryId = catBeverages.Id,
                    BrandId = brandCoke.Id,
                    SupplierId = supplier.Id,
                    CostPrice = 0.80m,
                    SellingPrice = 1.50m,
                    CurrentStock = 200,
                    ReorderLevel = 30
                },
                new Product
                {
                    Name = "Wireless Bluetooth Mouse",
                    SKU = "PRD-ACC-002",
                    Barcode = "6901234567890",
                    Description = "Ergonomic 2.4G Optical Wireless Mouse",
                    CategoryId = catElectronics.Id,
                    SupplierId = supplier.Id,
                    CostPrice = 8.50m,
                    SellingPrice = 18.99m,
                    CurrentStock = 3,
                    ReorderLevel = 5
                }
            };

            await context.Products.AddRangeAsync(products);
            await context.SaveChangesAsync();
        }

        // Seed Customers
        if (!await context.Customers.AnyAsync())
        {
            var walkInCustomer = new Customer
            {
                FullName = "Walk-in Customer",
                Phone = "N/A",
                CreditBalance = 0m,
                CreditLimit = 0m,
                LoyaltyPoints = 0
            };

            var regularCustomer = new Customer
            {
                FullName = "Alice Smith",
                Phone = "+1 555 014 332",
                Email = "alice@example.com",
                Address = "42 Maple Street",
                CreditBalance = 0m,
                CreditLimit = 1000m,
                LoyaltyPoints = 120
            };

            await context.Customers.AddRangeAsync(walkInCustomer, regularCustomer);
            await context.SaveChangesAsync();
        }
    }
}

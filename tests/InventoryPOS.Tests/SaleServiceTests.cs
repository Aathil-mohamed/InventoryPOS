using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using InventoryPOS.Application.Common;
using InventoryPOS.Application.Interfaces;
using InventoryPOS.Domain.Entities;
using InventoryPOS.Domain.Enums;
using InventoryPOS.Infrastructure.Services;
using InventoryPOS.Persistence;
using InventoryPOS.Persistence.Repositories;
using InventoryPOS.Shared.DTOs;
using Moq;
using Xunit;

namespace InventoryPOS.Tests;

public class SaleServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<ApplicationDbContext> _contextOptions;

    public SaleServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _contextOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var context = new ApplicationDbContext(_contextOptions);
        context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _connection.Close();
        _connection.Dispose();
    }

    private ApplicationDbContext CreateContext() => new(_contextOptions);

    private async Task<(int CashierId, int ProductId)> SeedBasicDataAsync(int stock = 10, decimal price = 50m, decimal vatRate = 0.10m)
    {
        using var context = CreateContext();

        var cashier = new User
        {
            Username = "testcashier",
            FullName = "Test Cashier",
            Email = "cashier@test.com",
            PasswordHash = "hash",
            Role = UserRole.Cashier,
            IsActive = true
        };
        await context.Users.AddAsync(cashier);

        var category = new Category { Name = "General" };
        await context.Categories.AddAsync(category);
        await context.SaveChangesAsync();

        var product = new Product
        {
            Name = "Test Widget",
            SKU = "WID-001",
            Barcode = "123456789",
            CostPrice = 20m,
            SellingPrice = price,
            CurrentStock = stock,
            ReorderLevel = 2,
            CategoryId = category.Id,
            RowVersion = Guid.NewGuid().ToByteArray()
        };
        await context.Products.AddAsync(product);

        var vatSetting = new SystemSetting
        {
            Key = SettingKeys.VatRate,
            Value = vatRate.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Category = "Tax"
        };
        var currencySetting = new SystemSetting
        {
            Key = SettingKeys.CurrencySymbol,
            Value = "LKR",
            Category = "Currency"
        };
        await context.SystemSettings.AddRangeAsync(vatSetting, currencySetting);

        await context.SaveChangesAsync();

        return (cashier.Id, product.Id);
    }

    [Fact]
    public async Task ProcessSale_Success_CreatesSaleAndDeductsStockAtomically()
    {
        // Arrange
        var (cashierId, productId) = await SeedBasicDataAsync(stock: 10, price: 50m, vatRate: 0.10m);

        using var context = CreateContext();
        var uow = new UnitOfWork(context);
        var settingsService = new SettingsService(uow);
        var saleService = new SaleService(uow, settingsService);

        var request = new CreateSaleRequest
        {
            CashierId = cashierId,
            PaymentMethod = PaymentMethod.Cash,
            PaidAmount = 150m,
            DiscountAmount = 0m,
            Items = new List<CreateSaleItemRequest>
            {
                new()
                {
                    ProductId = productId,
                    Quantity = 2,
                    UnitPrice = 50m,
                    Discount = 0m
                }
            }
        };

        // Act
        var result = await saleService.ProcessSaleAsync(request);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.InvoiceNumber);
        Assert.StartsWith("INV-", result.InvoiceNumber);
        Assert.Empty(result.Errors);

        // Verify Product stock was decremented from 10 to 8
        using var verifyContext = CreateContext();
        var productInDb = await verifyContext.Products.FindAsync(productId);
        Assert.NotNull(productInDb);
        Assert.Equal(8, productInDb.CurrentStock);

        // Verify Sale and SaleItem were created
        var saleInDb = await verifyContext.Sales.Include(s => s.SaleItems).FirstOrDefaultAsync(s => s.InvoiceNumber == result.InvoiceNumber);
        Assert.NotNull(saleInDb);
        Assert.Equal(100m, saleInDb.SubTotal);
        Assert.Equal(10m, saleInDb.TaxAmount); // 100 * 0.10
        Assert.Equal(110m, saleInDb.GrandTotal);
        Assert.Equal(150m, saleInDb.PaidAmount);
        Assert.Equal(40m, saleInDb.ChangeAmount);
        Assert.Single(saleInDb.SaleItems);
        Assert.Equal(2, saleInDb.SaleItems.First().Quantity);

        // Verify InventoryLog was written
        var log = await verifyContext.InventoryLogs.FirstOrDefaultAsync(l => l.ReferenceNumber == result.InvoiceNumber);
        Assert.NotNull(log);
        Assert.Equal(-2, log.QuantityChanged);
        Assert.Equal(8, log.ResultingStock);
        Assert.Equal(InventoryTransactionType.SaleDeduction, log.TransactionType);
    }

    [Fact]
    public async Task ProcessSale_InsufficientStock_FailsAndDoesNotDeductStock()
    {
        // Arrange
        var (cashierId, productId) = await SeedBasicDataAsync(stock: 3, price: 50m);

        using var context = CreateContext();
        var uow = new UnitOfWork(context);
        var settingsService = new SettingsService(uow);
        var saleService = new SaleService(uow, settingsService);

        var request = new CreateSaleRequest
        {
            CashierId = cashierId,
            PaymentMethod = PaymentMethod.Cash,
            PaidAmount = 500m,
            Items = new List<CreateSaleItemRequest>
            {
                new()
                {
                    ProductId = productId,
                    Quantity = 5, // More than stock (3)
                    UnitPrice = 50m
                }
            }
        };

        // Act
        var result = await saleService.ProcessSaleAsync(request);

        // Assert
        Assert.False(result.Success);
        Assert.NotEmpty(result.Errors);
        Assert.Contains(result.Errors, e => e.Contains("Insufficient stock", StringComparison.OrdinalIgnoreCase));

        // Verify stock unchanged
        using var verifyContext = CreateContext();
        var product = await verifyContext.Products.FindAsync(productId);
        Assert.NotNull(product);
        Assert.Equal(3, product.CurrentStock);

        // Verify no sale was created
        var salesCount = await verifyContext.Sales.CountAsync();
        Assert.Equal(0, salesCount);

        // Verify no inventory log was created
        var logsCount = await verifyContext.InventoryLogs.CountAsync();
        Assert.Equal(0, logsCount);
    }

    [Fact]
    public async Task ProcessSale_ConcurrencyConflict_HandlesGracefullyWithRetryMessage()
    {
        // Arrange
        var (cashierId, productId) = await SeedBasicDataAsync(stock: 10, price: 25m);

        // Simulate concurrency by mocking IUnitOfWork to throw DbUpdateConcurrencyException on CommitTransactionAsync
        var mockUow = new Mock<IUnitOfWork>();
        var mockProductRepo = new Mock<IRepository<Product>>();
        var mockLogsRepo = new Mock<IRepository<InventoryLog>>();
        var mockSalesRepo = new Mock<IRepository<Sale>>();
        var mockSettings = new Mock<ISettingsService>();

        mockSettings.Setup(s => s.GetVatRateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(0.10m);
        mockSettings.Setup(s => s.GetCurrencySymbolAsync(It.IsAny<CancellationToken>())).ReturnsAsync("LKR");

        var product = new Product { Id = productId, Name = "Test Product", CurrentStock = 10, SellingPrice = 25m };
        mockProductRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(product);

        mockUow.Setup(u => u.Products).Returns(mockProductRepo.Object);
        mockUow.Setup(u => u.InventoryLogs).Returns(mockLogsRepo.Object);
        mockUow.Setup(u => u.Sales).Returns(mockSalesRepo.Object);
        mockUow.Setup(u => u.GenerateInvoiceNumberAsync(It.IsAny<CancellationToken>())).ReturnsAsync("INV-20261130-000001");
        mockUow.Setup(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()))
               .ThrowsAsync(new DbUpdateConcurrencyException("Concurrency conflict occurred"));

        var saleService = new SaleService(mockUow.Object, mockSettings.Object);

        var request = new CreateSaleRequest
        {
            CashierId = cashierId,
            PaymentMethod = PaymentMethod.Cash,
            PaidAmount = 100m,
            Items = new List<CreateSaleItemRequest>
            {
                new() { ProductId = productId, Quantity = 2, UnitPrice = 25m }
            }
        };

        // Act
        var result = await saleService.ProcessSaleAsync(request);

        // Assert
        Assert.False(result.Success);
        Assert.NotEmpty(result.Errors);
        Assert.Contains(result.Errors, e => e.Contains("modified by another concurrent transaction", StringComparison.OrdinalIgnoreCase) || e.Contains("try again", StringComparison.OrdinalIgnoreCase));
        mockUow.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcessSale_RollbackOnFailure_LeavesDatabaseUnmodified()
    {
        // Arrange: Seed basic data first so Category, Cashier and Product1 exist
        var (cashierId, product1Id) = await SeedBasicDataAsync(stock: 10, price: 40m);

        int product2Id;
        using (var seedContext = CreateContext())
        {
            var cat = await seedContext.Categories.FirstAsync();
            var p2 = new Product
            {
                Name = "Second Item",
                SKU = "SEC-002",
                Barcode = "987654321",
                CostPrice = 10m,
                SellingPrice = 30m,
                CurrentStock = 1, // Only 1 in stock
                CategoryId = cat.Id,
                RowVersion = Guid.NewGuid().ToByteArray()
            };
            await seedContext.Products.AddAsync(p2);
            await seedContext.SaveChangesAsync();
            product2Id = p2.Id;
        }

        using var context = CreateContext();
        var uow = new UnitOfWork(context);
        var settingsService = new SettingsService(uow);
        var saleService = new SaleService(uow, settingsService);

        // Request has item 1 (valid stock: 2 <= 10), but item 2 has insufficient stock (3 > 1)
        var request = new CreateSaleRequest
        {
            CashierId = cashierId,
            PaymentMethod = PaymentMethod.Cash,
            PaidAmount = 500m,
            Items = new List<CreateSaleItemRequest>
            {
                new() { ProductId = product1Id, Quantity = 2, UnitPrice = 40m },
                new() { ProductId = product2Id, Quantity = 3, UnitPrice = 30m }
            }
        };

        // Act
        var result = await saleService.ProcessSaleAsync(request);

        // Assert
        Assert.False(result.Success);

        // Verify product 1 stock was NOT decremented because transaction rolled back
        using var verifyContext = CreateContext();
        var p1InDb = await verifyContext.Products.FindAsync(product1Id);
        Assert.NotNull(p1InDb);
        Assert.Equal(10, p1InDb.CurrentStock);

        var p2InDb = await verifyContext.Products.FindAsync(product2Id);
        Assert.NotNull(p2InDb);
        Assert.Equal(1, p2InDb.CurrentStock);

        // No sales or inventory logs created
        Assert.Equal(0, await verifyContext.Sales.CountAsync());
        Assert.Equal(0, await verifyContext.InventoryLogs.CountAsync());
    }

    [Fact]
    public async Task ProcessSale_VatCalculationFromSettings_UsesConfiguredRate()
    {
        // Arrange: custom VAT rate 0.25 (25%)
        decimal customVatRate = 0.25m;
        var (cashierId, productId) = await SeedBasicDataAsync(stock: 20, price: 100m, vatRate: customVatRate);

        using var context = CreateContext();
        var uow = new UnitOfWork(context);
        var settingsService = new SettingsService(uow);
        var saleService = new SaleService(uow, settingsService);

        var request = new CreateSaleRequest
        {
            CashierId = cashierId,
            PaymentMethod = PaymentMethod.Cash,
            PaidAmount = 300m,
            DiscountAmount = 0m,
            Items = new List<CreateSaleItemRequest>
            {
                new() { ProductId = productId, Quantity = 2, UnitPrice = 100m } // SubTotal = 200m
            }
        };

        // Act
        var result = await saleService.ProcessSaleAsync(request);

        // Assert
        Assert.True(result.Success);

        using var verifyContext = CreateContext();
        var saleInDb = await verifyContext.Sales.FirstOrDefaultAsync(s => s.InvoiceNumber == result.InvoiceNumber);
        Assert.NotNull(saleInDb);

        // SubTotal = 200, Tax = 200 * 0.25 = 50, GrandTotal = 250
        Assert.Equal(200.00m, saleInDb.SubTotal);
        Assert.Equal(50.00m, saleInDb.TaxAmount);
        Assert.Equal(250.00m, saleInDb.GrandTotal);
    }
}

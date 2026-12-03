using System.Collections.Concurrent;
using InventoryPOS.Application.Common;
using InventoryPOS.Domain.Entities;
using InventoryPOS.Domain.Enums;
using InventoryPOS.Infrastructure.Services;
using InventoryPOS.Persistence;
using InventoryPOS.Persistence.Repositories;
using InventoryPOS.Shared.DTOs;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace InventoryPOS.Tests;

internal static class SqlServerTestConfig
{
    public const string EnvVarName = "INVENTORYPOS_TEST_CONNECTION";

    public static string BuildTestConnectionString(string databaseName)
    {
        var envConn = Environment.GetEnvironmentVariable(EnvVarName);
        if (string.IsNullOrWhiteSpace(envConn))
        {
            return $"Server=localhost;Database={databaseName};Trusted_Connection=True;TrustServerCertificate=True;";
        }

        var builder = new SqlConnectionStringBuilder(envConn)
        {
            InitialCatalog = databaseName
        };
        return builder.ConnectionString;
    }

    public static string BuildProbeConnectionString(out string targetServer)
    {
        var envConn = Environment.GetEnvironmentVariable(EnvVarName);
        var baseConn = string.IsNullOrWhiteSpace(envConn)
            ? "Server=localhost;Database=master;Trusted_Connection=True;TrustServerCertificate=True;"
            : envConn;

        var builder = new SqlConnectionStringBuilder(baseConn)
        {
            InitialCatalog = "master",
            ConnectTimeout = 2
        };

        targetServer = string.IsNullOrWhiteSpace(builder.DataSource) ? "localhost" : builder.DataSource;
        return builder.ConnectionString;
    }
}

public sealed class SqlServerFactAttribute : FactAttribute
{
    private static readonly Lazy<(bool IsAvailable, string? SkipReason)> ProbeResult = new(CheckSqlServerAvailability);

    public SqlServerFactAttribute()
    {
        if (!ProbeResult.Value.IsAvailable)
        {
            Skip = ProbeResult.Value.SkipReason;
        }
    }

    private static (bool IsAvailable, string? SkipReason) CheckSqlServerAvailability()
    {
        string targetServer = "localhost";
        try
        {
            var probeConnStr = SqlServerTestConfig.BuildProbeConnectionString(out targetServer);
            using var conn = new SqlConnection(probeConnStr);
            conn.Open();
            return (true, null);
        }
        catch (Exception ex)
        {
            var reason = $"SQL Server unreachable at '{targetServer}' (from {SqlServerTestConfig.EnvVarName} or default localhost): {ex.Message}";
            Console.WriteLine($"[SqlServerFact SKIP] {reason}");
            return (false, reason);
        }
    }
}

public class SqlServerIntegrationTests : IAsyncLifetime
{
    private readonly string _databaseName = $"InventoryPOS_Test_{Guid.NewGuid():N}";
    private string ConnectionString => SqlServerTestConfig.BuildTestConnectionString(_databaseName);

    private DbContextOptions<ApplicationDbContext> CreateOptions() =>
        new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;

    public async Task InitializeAsync()
    {
        await using var context = new ApplicationDbContext(CreateOptions());
        await context.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        try
        {
            await using var context = new ApplicationDbContext(CreateOptions());
            await context.Database.EnsureDeletedAsync();
        }
        catch
        {
            // Ignore cleanup errors if the database was never created
        }
    }

    [SqlServerFact]
    public async Task ProcessSaleAsync_20ParallelCalls_GeneratesUniqueInvoiceNumbers()
    {
        // Arrange: Seed cashier, category, settings, and 20 distinct products so parallel calls
        // exercise the SQL Server InvoiceSequence concurrently without product RowVersion contention.
        int cashierId;
        var productIds = new List<int>();

        await using (var seedContext = new ApplicationDbContext(CreateOptions()))
        {
            var cashier = new User
            {
                Username = "parallel_cashier",
                FullName = "Parallel Cashier",
                Email = "parallel@test.local",
                PasswordHash = "hash",
                Role = UserRole.Cashier,
                IsActive = true
            };
            await seedContext.Users.AddAsync(cashier);

            var category = new Category { Name = "Integration Category" };
            await seedContext.Categories.AddAsync(category);

            await seedContext.SystemSettings.AddRangeAsync(
                new SystemSetting { Key = SettingKeys.VatRate, Value = "0.18", Category = "Tax" },
                new SystemSetting { Key = SettingKeys.CurrencySymbol, Value = "Rs.", Category = "Currency" }
            );
            await seedContext.SaveChangesAsync();

            cashierId = cashier.Id;

            for (int i = 1; i <= 20; i++)
            {
                var product = new Product
                {
                    Name = $"Parallel Item {i}",
                    SKU = $"PAR-{i:D3}",
                    Barcode = $"PARBC-{i:D3}",
                    CostPrice = 10m,
                    SellingPrice = 25m,
                    CurrentStock = 50,
                    ReorderLevel = 5,
                    CategoryId = category.Id
                };
                await seedContext.Products.AddAsync(product);
            }
            await seedContext.SaveChangesAsync();

            productIds = await seedContext.Products
                .OrderBy(p => p.Id)
                .Select(p => p.Id)
                .ToListAsync();
        }

        // Act: Run 20 ProcessSaleAsync calls concurrently across separate DbContext instances
        var results = new ConcurrentBag<ProcessSaleResult>();

        var tasks = productIds.Select(productId => Task.Run(async () =>
        {
            await using var context = new ApplicationDbContext(CreateOptions());
            var uow = new UnitOfWork(context);
            var settingsService = new SettingsService(uow);
            var saleService = new SaleService(uow, settingsService);

            var request = new CreateSaleRequest
            {
                CashierId = cashierId,
                PaymentMethod = PaymentMethod.Cash,
                PaidAmount = 100m,
                Items = new List<CreateSaleItemRequest>
                {
                    new() { ProductId = productId, Quantity = 1, UnitPrice = 25m }
                }
            };

            var result = await saleService.ProcessSaleAsync(request);
            results.Add(result);
        }));

        await Task.WhenAll(tasks);

        // Assert: All 20 succeeded and all 20 invoice numbers are strictly unique
        Assert.Equal(20, results.Count);
        Assert.All(results, r =>
        {
            Assert.True(r.Success, string.Join("; ", r.Errors));
            Assert.False(string.IsNullOrWhiteSpace(r.InvoiceNumber));
        });

        var uniqueInvoices = results.Select(r => r.InvoiceNumber).Distinct().ToList();
        Assert.Equal(20, uniqueInvoices.Count);
    }

    [SqlServerFact]
    public async Task UpdateProductAsync_RealRowVersionConflict_ReturnsFailureResult()
    {
        // Arrange: Seed a category and product in SQL Server
        int productId;

        await using (var seedContext = new ApplicationDbContext(CreateOptions()))
        {
            var category = new Category { Name = "Concurrency Category" };
            await seedContext.Categories.AddAsync(category);
            await seedContext.SaveChangesAsync();

            var product = new Product
            {
                Name = "Concurrency Widget",
                SKU = "CONC-001",
                Barcode = "CONC-BC-001",
                CostPrice = 15m,
                SellingPrice = 30m,
                CurrentStock = 20,
                ReorderLevel = 5,
                CategoryId = category.Id
            };
            await seedContext.Products.AddAsync(product);
            await seedContext.SaveChangesAsync();
            productId = product.Id;
        }

        // Load two independent copies with the same initial RowVersion
        ProductDto? user1Copy;
        ProductDto? user2Copy;

        await using (var ctx1 = new ApplicationDbContext(CreateOptions()))
        {
            var svc1 = new ProductService(new UnitOfWork(ctx1));
            user1Copy = await svc1.GetProductByIdAsync(productId);
        }

        await using (var ctx2 = new ApplicationDbContext(CreateOptions()))
        {
            var svc2 = new ProductService(new UnitOfWork(ctx2));
            user2Copy = await svc2.GetProductByIdAsync(productId);
        }

        Assert.NotNull(user1Copy);
        Assert.NotNull(user2Copy);
        Assert.NotNull(user1Copy!.RowVersion);

        // User 1 updates the product first (SQL Server advances RowVersion)
        await using (var updateCtx1 = new ApplicationDbContext(CreateOptions()))
        {
            var svc1 = new ProductService(new UnitOfWork(updateCtx1));
            var firstUpdate = await svc1.UpdateProductAsync(new UpdateProductDto
            {
                Id = user1Copy.Id,
                Name = "Updated By User 1",
                SKU = user1Copy.SKU,
                Barcode = user1Copy.Barcode,
                CategoryId = user1Copy.CategoryId,
                CostPrice = user1Copy.CostPrice,
                SellingPrice = 35m,
                CurrentStock = user1Copy.CurrentStock,
                ReorderLevel = user1Copy.ReorderLevel,
                RowVersion = user1Copy.RowVersion
            });
            Assert.True(firstUpdate.Success, string.Join("; ", firstUpdate.Errors));
        }

        // Act: User 2 attempts to update using the stale RowVersion
        ServiceResult<ProductDto> secondUpdate;
        await using (var updateCtx2 = new ApplicationDbContext(CreateOptions()))
        {
            var svc2 = new ProductService(new UnitOfWork(updateCtx2));
            secondUpdate = await svc2.UpdateProductAsync(new UpdateProductDto
            {
                Id = user2Copy!.Id,
                Name = "Updated By User 2",
                SKU = user2Copy.SKU,
                Barcode = user2Copy.Barcode,
                CategoryId = user2Copy.CategoryId,
                CostPrice = user2Copy.CostPrice,
                SellingPrice = 40m,
                CurrentStock = user2Copy.CurrentStock,
                ReorderLevel = user2Copy.ReorderLevel,
                RowVersion = user2Copy.RowVersion
            });
        }

        // Assert: Real SQL Server RowVersion conflict is caught and returned as a friendly error
        Assert.False(secondUpdate.Success);
        Assert.Contains(secondUpdate.Errors, e => e.Contains("updated or deleted by another user", StringComparison.OrdinalIgnoreCase));
    }
}

using System.IO;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using InventoryPOS.Application.Interfaces;
using InventoryPOS.Infrastructure.Services;
using InventoryPOS.Persistence;
using InventoryPOS.Persistence.Repositories;
using InventoryPOS.UI.Converters;
using InventoryPOS.UI.ViewModels;
using InventoryPOS.UI.Views;
using Serilog;

namespace InventoryPOS.UI;

public partial class App : System.Windows.Application
{
    public static IServiceProvider ServiceProvider { get; private set; } = null!;
    public static IConfiguration Configuration { get; private set; } = null!;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Configure Serilog Enterprise Logger
        Log.Logger = new LoggerConfiguration()
            .WriteTo.File("logs/inventory_pos_.log", rollingInterval: RollingInterval.Day)
            .CreateLogger();

        Log.Information("Starting Enterprise Inventory & POS Management System...");

        // Load Configuration from appsettings.json
        var builder = new ConfigurationBuilder()
            .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);

        Configuration = builder.Build();

        var serviceCollection = new ServiceCollection();
        ConfigureServices(serviceCollection, Configuration);

        ServiceProvider = serviceCollection.BuildServiceProvider();

        // Database Migration & Seeding
        try
        {
            using (var scope = ServiceProvider.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var authService = scope.ServiceProvider.GetRequiredService<IAuthenticationService>();
                await DbInitializer.SeedAsync(dbContext, authService, Configuration);

                var settingsService = scope.ServiceProvider.GetRequiredService<ISettingsService>();
                await settingsService.RefreshCacheAsync();
                CurrencyConverter.Initialize(settingsService);
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Database Initialization Failed.");
            System.Windows.MessageBox.Show($"Database initialization failed: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        // Show Login Window
        var loginViewModel = ServiceProvider.GetRequiredService<LoginViewModel>();
        var loginWindow = new LoginWindow { DataContext = loginViewModel };

        loginViewModel.OnLoginSuccess += (user) =>
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                try
                {
                    var unitOfWork = ServiceProvider.GetRequiredService<IUnitOfWork>();
                    var barcodeService = ServiceProvider.GetRequiredService<IBarcodeService>();
                    var authService = ServiceProvider.GetRequiredService<IAuthenticationService>();
                    var saleService = ServiceProvider.GetRequiredService<ISaleService>();
                    var productService = ServiceProvider.GetRequiredService<IProductService>();
                    var customerService = ServiceProvider.GetRequiredService<ICustomerService>();
                    var settingsService = ServiceProvider.GetRequiredService<ISettingsService>();
                    var inventoryService = ServiceProvider.GetRequiredService<IInventoryService>();

                    var mainViewModel = new MainViewModel(
                        unitOfWork,
                        barcodeService,
                        authService,
                        saleService,
                        productService,
                        customerService,
                        settingsService,
                        inventoryService,
                        user);

                    var mainWindow = new Views.MainWindow { DataContext = mainViewModel };

                    System.Windows.Application.Current.MainWindow = mainWindow;
                    mainWindow.Show();
                    loginWindow.Close();
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Error creating MainWindow");
                    System.Windows.MessageBox.Show($"Error opening Main Window: {ex.Message}");
                }
            });
        };

        System.Windows.Application.Current.MainWindow = loginWindow;
        loginWindow.Show();
    }

    private void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IConfiguration>(configuration);

        // Entity Framework Core SQL Server Context loaded from Configuration
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' was not found in appsettings.json.");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString));

        // Application & Infrastructure Services
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IBarcodeService, BarcodeService>();
        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddScoped<ISaleService, SaleService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<ICustomerService, CustomerService>();

        // ViewModels
        services.AddTransient<LoginViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<PosViewModel>();
        services.AddTransient<ProductManagementViewModel>();
    }
}

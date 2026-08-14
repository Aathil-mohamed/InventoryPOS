using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using InventoryPOS.Application.Interfaces;
using InventoryPOS.Infrastructure.Services;
using InventoryPOS.Persistence;
using InventoryPOS.Persistence.Repositories;
using InventoryPOS.UI.ViewModels;
using InventoryPOS.UI.Views;
using Serilog;

namespace InventoryPOS.UI;

public partial class App : System.Windows.Application
{
    public static IServiceProvider ServiceProvider { get; private set; } = null!;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Configure Serilog Enterprise Logger
        Log.Logger = new LoggerConfiguration()
            .WriteTo.File("logs/inventory_pos_.log", rollingInterval: RollingInterval.Day)
            .CreateLogger();

        Log.Information("Starting Enterprise Inventory & POS Management System...");

        var serviceCollection = new ServiceCollection();
        ConfigureServices(serviceCollection);

        ServiceProvider = serviceCollection.BuildServiceProvider();

        // Database Migration & Seeding
        try
        {
            using (var scope = ServiceProvider.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var authService = scope.ServiceProvider.GetRequiredService<IAuthenticationService>();
                await DbInitializer.SeedAsync(dbContext, authService);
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

                    var mainViewModel = new MainViewModel(unitOfWork, barcodeService, authService, user);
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

    private void ConfigureServices(IServiceCollection services)
    {
        // Entity Framework Core SQL Server Context
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer("Server=localhost;Database=InventoryPOS_Db;Trusted_Connection=True;TrustServerCertificate=True;"));

        // Application & Persistence Services
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IBarcodeService, BarcodeService>();

        // ViewModels
        services.AddTransient<LoginViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<PosViewModel>();
        services.AddTransient<ProductManagementViewModel>();
    }
}

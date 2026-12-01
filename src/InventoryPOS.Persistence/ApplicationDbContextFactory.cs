using System.IO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace InventoryPOS.Persistence;

public class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();

        // Attempt to load from UI appsettings.json if present
        var basePath = Directory.GetCurrentDirectory();
        var uiPath = Path.Combine(basePath, "..", "InventoryPOS.UI");
        if (!Directory.Exists(uiPath))
        {
            uiPath = Path.Combine(basePath, "src", "InventoryPOS.UI");
        }

        var configBuilder = new ConfigurationBuilder();
        if (Directory.Exists(uiPath) && File.Exists(Path.Combine(uiPath, "appsettings.json")))
        {
            configBuilder.SetBasePath(uiPath).AddJsonFile("appsettings.json", optional: true);
        }
        else if (File.Exists(Path.Combine(basePath, "appsettings.json")))
        {
            configBuilder.SetBasePath(basePath).AddJsonFile("appsettings.json", optional: true);
        }

        var config = configBuilder.Build();
        var connectionString = config.GetConnectionString("Default")
            ?? "Server=localhost;Database=InventoryPOS_Db;Trusted_Connection=True;TrustServerCertificate=True;";

        optionsBuilder.UseSqlServer(connectionString);

        return new ApplicationDbContext(optionsBuilder.Options);
    }
}

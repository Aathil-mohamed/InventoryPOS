using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventoryPOS.Application.Interfaces;
using InventoryPOS.Domain.Entities;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;

namespace InventoryPOS.UI.ViewModels;

public partial class DashboardViewModel : ObservableObject
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISaleService? _saleService;
    private readonly IInventoryService? _inventoryService;

    [ObservableProperty]
    private decimal _todaySales;

    [ObservableProperty]
    private decimal _monthlySales;

    [ObservableProperty]
    private int _totalProducts;

    [ObservableProperty]
    private int _lowStockCount;

    [ObservableProperty]
    private ObservableCollection<Product> _lowStockProducts = new();

    [ObservableProperty]
    private ObservableCollection<Sale> _recentTransactions = new();

    public ISeries[] SalesSeries { get; set; } = new ISeries[]
    {
        new ColumnSeries<decimal>
        {
            Values = new decimal[] { 1200, 1900, 1500, 2400, 3100, 2800, 4200 },
            Name = "Sales"
        }
    };

    public Axis[] XAxes { get; set; } = new Axis[]
    {
        new Axis
        {
            Labels = new string[] { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" }
        }
    };

    public DashboardViewModel(
        IUnitOfWork unitOfWork,
        ISaleService? saleService = null,
        IInventoryService? inventoryService = null)
    {
        _unitOfWork = unitOfWork;
        _saleService = saleService;
        _inventoryService = inventoryService;
        _ = LoadDashboardDataAsync();
    }

    [RelayCommand]
    public async Task LoadDashboardDataAsync()
    {
        var products = await _unitOfWork.Products.GetAllAsync();
        TotalProducts = products.Count();

        var lowStock = products.Where(p => p.CurrentStock <= p.ReorderLevel).ToList();
        LowStockCount = lowStock.Count;
        LowStockProducts = new ObservableCollection<Product>(lowStock);

        if (_saleService != null)
        {
            TodaySales = await _saleService.GetTodaySalesTotalAsync();
            MonthlySales = await _saleService.GetMonthlySalesTotalAsync();
            var recentDtos = await _saleService.GetRecentSalesAsync(5);
            // Convert or fetch recent sales
            var sales = await _unitOfWork.Sales.GetAllAsync();
            RecentTransactions = new ObservableCollection<Sale>(sales.OrderByDescending(s => s.CreatedAt).Take(5));
        }
        else
        {
            var sales = await _unitOfWork.Sales.GetAllAsync();
            var today = DateTime.UtcNow.Date;
            TodaySales = sales.Where(s => s.CreatedAt.Date == today).Sum(s => s.GrandTotal);
            MonthlySales = sales.Where(s => s.CreatedAt.Month == DateTime.UtcNow.Month && s.CreatedAt.Year == DateTime.UtcNow.Year).Sum(s => s.GrandTotal);
            RecentTransactions = new ObservableCollection<Sale>(sales.OrderByDescending(s => s.CreatedAt).Take(5));
        }
    }
}

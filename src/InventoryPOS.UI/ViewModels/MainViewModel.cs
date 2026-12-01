using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventoryPOS.Application.Interfaces;
using InventoryPOS.Domain.Entities;
using InventoryPOS.Infrastructure.Services;

namespace InventoryPOS.UI.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBarcodeService _barcodeService;
    private readonly IAuthenticationService _authService;
    private readonly ISaleService _saleService;
    private readonly IProductService _productService;
    private readonly ICustomerService _customerService;
    private readonly ISettingsService _settingsService;
    private readonly IInventoryService _inventoryService;

    [ObservableProperty]
    private User _currentUser;

    [ObservableProperty]
    private ObservableObject _currentView;

    public DashboardViewModel DashboardVM { get; }
    public PosViewModel PosVM { get; }
    public ProductManagementViewModel ProductVM { get; }

    public MainViewModel(
        IUnitOfWork unitOfWork,
        IBarcodeService barcodeService,
        IAuthenticationService authService,
        ISaleService saleService,
        IProductService productService,
        ICustomerService customerService,
        ISettingsService settingsService,
        IInventoryService inventoryService,
        User currentUser)
    {
        _unitOfWork = unitOfWork;
        _barcodeService = barcodeService;
        _authService = authService;
        _saleService = saleService;
        _productService = productService;
        _customerService = customerService;
        _settingsService = settingsService;
        _inventoryService = inventoryService;
        _currentUser = currentUser;

        DashboardVM = new DashboardViewModel(_unitOfWork, _saleService, _inventoryService);
        PosVM = new PosViewModel(_saleService, _productService, _customerService, _settingsService, _barcodeService, _unitOfWork, _currentUser);
        ProductVM = new ProductManagementViewModel(_productService, _unitOfWork);

        _currentView = DashboardVM;
    }

    [RelayCommand]
    private void NavigateTo(string viewName)
    {
        CurrentView = viewName switch
        {
            "Dashboard" => DashboardVM,
            "POS" => PosVM,
            "Products" => ProductVM,
            _ => DashboardVM
        };
    }
}

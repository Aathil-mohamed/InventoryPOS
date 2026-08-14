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

    [ObservableProperty]
    private User _currentUser;

    [ObservableProperty]
    private ObservableObject _currentView;

    public DashboardViewModel DashboardVM { get; }
    public PosViewModel PosVM { get; }
    public ProductManagementViewModel ProductVM { get; }

    public MainViewModel(IUnitOfWork unitOfWork, IBarcodeService barcodeService, IAuthenticationService authService, User currentUser)
    {
        _unitOfWork = unitOfWork;
        _barcodeService = barcodeService;
        _authService = authService;
        _currentUser = currentUser;

        DashboardVM = new DashboardViewModel(_unitOfWork);
        PosVM = new PosViewModel(_unitOfWork, _barcodeService, _currentUser);
        ProductVM = new ProductManagementViewModel(_unitOfWork);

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

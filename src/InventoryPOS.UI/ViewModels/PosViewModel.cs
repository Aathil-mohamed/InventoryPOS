using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventoryPOS.Application.Interfaces;
using InventoryPOS.Domain.Entities;
using InventoryPOS.Domain.Enums;
using InventoryPOS.Infrastructure.Services;
using InventoryPOS.Shared.DTOs;

namespace InventoryPOS.UI.ViewModels;

public partial class CartItemViewModel : ObservableObject
{
    public Product Product { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TotalPrice))]
    private int _quantity = 1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TotalPrice))]
    private decimal _unitPrice;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TotalPrice))]
    private decimal _discount;

    public decimal TotalPrice => (UnitPrice * Quantity) - Discount;

    public CartItemViewModel(Product product)
    {
        Product = product;
        UnitPrice = product.SellingPrice;
    }
}

public partial class PosViewModel : ObservableObject
{
    private readonly ISaleService _saleService;
    private readonly IProductService _productService;
    private readonly ICustomerService _customerService;
    private readonly ISettingsService _settingsService;
    private readonly IBarcodeService _barcodeService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly User _currentUser;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private ObservableCollection<Product> _products = new();

    [ObservableProperty]
    private ObservableCollection<CartItemViewModel> _cartItems = new();

    [ObservableProperty]
    private Customer? _selectedCustomer;

    [ObservableProperty]
    private ObservableCollection<Customer> _customers = new();

    [ObservableProperty]
    private decimal _subTotal;

    [ObservableProperty]
    private decimal _taxAmount;

    [ObservableProperty]
    private decimal _discountAmount;

    [ObservableProperty]
    private decimal _grandTotal;

    [ObservableProperty]
    private decimal _paidAmount;

    [ObservableProperty]
    private decimal _changeAmount;

    [ObservableProperty]
    private string _vatLabel = "VAT Tax:";

    [ObservableProperty]
    private PaymentMethod _selectedPaymentMethod = PaymentMethod.Cash;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    public PosViewModel(
        ISaleService saleService,
        IProductService productService,
        ICustomerService customerService,
        ISettingsService settingsService,
        IBarcodeService barcodeService,
        IUnitOfWork unitOfWork,
        User currentUser)
    {
        _saleService = saleService;
        _productService = productService;
        _customerService = customerService;
        _settingsService = settingsService;
        _barcodeService = barcodeService;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        var productList = await _unitOfWork.Products.GetAllAsync();
        Products = new ObservableCollection<Product>(productList);

        var customerList = await _unitOfWork.Customers.GetAllAsync();
        Customers = new ObservableCollection<Customer>(customerList);
        SelectedCustomer = Customers.FirstOrDefault(c => c.FullName.Contains("Walk-in"));

        var vatRate = await _settingsService.GetVatRateAsync();
        VatLabel = vatRate > 0 ? $"VAT Tax ({vatRate * 100:0.#}%):" : "VAT Tax:";
        RecalculateTotals();
    }

    [RelayCommand]
    private void AddToCart(Product product)
    {
        if (product.CurrentStock <= 0)
        {
            StatusMessage = $"'{product.Name}' is out of stock!";
            return;
        }

        var existingItem = CartItems.FirstOrDefault(c => c.Product.Id == product.Id);
        if (existingItem != null)
        {
            if (existingItem.Quantity + 1 > product.CurrentStock)
            {
                StatusMessage = $"Cannot add more. Current stock limit ({product.CurrentStock}) reached.";
                return;
            }
            existingItem.Quantity++;
        }
        else
        {
            var cartItem = new CartItemViewModel(product);
            cartItem.PropertyChanged += (s, e) => RecalculateTotals();
            CartItems.Add(cartItem);
        }

        RecalculateTotals();
    }

    [RelayCommand]
    private void RemoveFromCart(CartItemViewModel item)
    {
        CartItems.Remove(item);
        RecalculateTotals();
    }

    [RelayCommand]
    private void ClearCart()
    {
        CartItems.Clear();
        RecalculateTotals();
    }

    private void RecalculateTotals()
    {
        SubTotal = CartItems.Sum(i => i.TotalPrice);
        TaxAmount = SubTotal * _settingsService.VatRate;
        GrandTotal = SubTotal + TaxAmount - DiscountAmount;
        CalculateChange();
    }

    partial void OnPaidAmountChanged(decimal value) => CalculateChange();
    partial void OnGrandTotalChanged(decimal value) => CalculateChange();

    private void CalculateChange()
    {
        ChangeAmount = PaidAmount > GrandTotal ? PaidAmount - GrandTotal : 0m;
    }

    [RelayCommand]
    private async Task CompleteSaleAsync()
    {
        if (!CartItems.Any())
        {
            StatusMessage = "Cart is empty!";
            return;
        }

        var request = new CreateSaleRequest
        {
            CashierId = _currentUser.Id,
            CustomerId = SelectedCustomer?.Id,
            PaymentMethod = SelectedPaymentMethod,
            PaidAmount = PaidAmount,
            DiscountAmount = DiscountAmount,
            Items = CartItems.Select(ci => new CreateSaleItemRequest
            {
                ProductId = ci.Product.Id,
                Quantity = ci.Quantity,
                UnitPrice = ci.UnitPrice,
                Discount = ci.Discount
            }).ToList()
        };

        var result = await _saleService.ProcessSaleAsync(request);

        if (result.Success)
        {
            StatusMessage = $"Sale completed successfully! Invoice: {result.InvoiceNumber}";
            ClearCart();
            PaidAmount = 0m;
            await InitializeAsync();
        }
        else
        {
            StatusMessage = string.Join("; ", result.Errors);
        }
    }
}

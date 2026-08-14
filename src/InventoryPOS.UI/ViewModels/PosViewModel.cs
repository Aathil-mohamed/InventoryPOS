using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventoryPOS.Application.Interfaces;
using InventoryPOS.Domain.Entities;
using InventoryPOS.Domain.Enums;
using InventoryPOS.Infrastructure.Services;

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
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBarcodeService _barcodeService;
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
    private PaymentMethod _selectedPaymentMethod = PaymentMethod.Cash;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    public PosViewModel(IUnitOfWork unitOfWork, IBarcodeService barcodeService, User currentUser)
    {
        _unitOfWork = unitOfWork;
        _barcodeService = barcodeService;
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
        TaxAmount = SubTotal * 0.18m; // Sri Lanka Standard 18% VAT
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

        if (PaidAmount < GrandTotal && SelectedPaymentMethod != PaymentMethod.CustomerCredit)
        {
            StatusMessage = $"Paid amount (${PaidAmount}) is less than total price (${GrandTotal})!";
            return;
        }

        try
        {
            var sale = new Sale
            {
                InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMddHHmmss}",
                CashierId = _currentUser.Id,
                CustomerId = SelectedCustomer?.Id,
                SubTotal = SubTotal,
                TaxAmount = TaxAmount,
                DiscountAmount = DiscountAmount,
                GrandTotal = GrandTotal,
                PaidAmount = PaidAmount,
                ChangeAmount = ChangeAmount,
                PaymentMethod = SelectedPaymentMethod,
                Status = SaleStatus.Completed,
                CreatedAt = DateTime.UtcNow
            };

            foreach (var item in CartItems)
            {
                sale.SaleItems.Add(new SaleItem
                {
                    ProductId = item.Product.Id,
                    ProductName = item.Product.Name,
                    UnitPrice = item.UnitPrice,
                    Quantity = item.Quantity,
                    Discount = item.Discount,
                    TotalPrice = item.TotalPrice
                });

                // Deduct stock
                var dbProduct = await _unitOfWork.Products.GetByIdAsync(item.Product.Id);
                if (dbProduct != null)
                {
                    dbProduct.CurrentStock -= item.Quantity;
                    _unitOfWork.Products.Update(dbProduct);

                    // Add inventory log
                    await _unitOfWork.InventoryLogs.AddAsync(new InventoryLog
                    {
                        ProductId = dbProduct.Id,
                        QuantityChanged = -item.Quantity,
                        ResultingStock = dbProduct.CurrentStock,
                        TransactionType = InventoryTransactionType.SaleDeduction,
                        ReferenceNumber = sale.InvoiceNumber,
                        Remarks = $"POS Sale #{sale.InvoiceNumber}"
                    });
                }
            }

            await _unitOfWork.Sales.AddAsync(sale);
            await _unitOfWork.SaveChangesAsync();

            StatusMessage = $"Sale completed successfully! Invoice: {sale.InvoiceNumber}";
            ClearCart();
            PaidAmount = 0m;

            // Refresh product list
            await InitializeAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Failed to process sale: {ex.Message}";
        }
    }
}

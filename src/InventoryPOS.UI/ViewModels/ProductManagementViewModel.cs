using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventoryPOS.Application.Interfaces;
using InventoryPOS.Domain.Entities;

namespace InventoryPOS.UI.ViewModels;

public partial class ProductManagementViewModel : ObservableObject
{
    private readonly IUnitOfWork _unitOfWork;

    [ObservableProperty]
    private ObservableCollection<Product> _products = new();

    [ObservableProperty]
    private ObservableCollection<Category> _categories = new();

    [ObservableProperty]
    private ObservableCollection<Brand> _brands = new();

    [ObservableProperty]
    private ObservableCollection<Supplier> _suppliers = new();

    [ObservableProperty]
    private Product? _selectedProduct;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    // Form Properties
    [ObservableProperty] private string _name = string.Empty;
    [ObservableProperty] private string _skuCode = string.Empty;
    [ObservableProperty] private string _barcode = string.Empty;
    [ObservableProperty] private decimal _costPrice;
    [ObservableProperty] private decimal _sellingPrice;
    [ObservableProperty] private int _currentStock;
    [ObservableProperty] private int _reorderLevel = 10;
    [ObservableProperty] private Category? _selectedCategory;
    [ObservableProperty] private Brand? _selectedBrand;
    [ObservableProperty] private Supplier? _selectedSupplier;
    [ObservableProperty] private string _statusMessage = string.Empty;

    public ProductManagementViewModel(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
        _ = LoadDataAsync();
    }

    [RelayCommand]
    public async Task LoadDataAsync()
    {
        var productList = await _unitOfWork.Products.GetAllAsync();
        Products = new ObservableCollection<Product>(productList);

        var catList = await _unitOfWork.Categories.GetAllAsync();
        Categories = new ObservableCollection<Category>(catList);

        var brandList = await _unitOfWork.Brands.GetAllAsync();
        Brands = new ObservableCollection<Brand>(brandList);

        var suppList = await _unitOfWork.Suppliers.GetAllAsync();
        Suppliers = new ObservableCollection<Supplier>(suppList);
    }

    [RelayCommand]
    private async Task SaveProductAsync()
    {
        if (string.IsNullOrWhiteSpace(Name) || string.IsNullOrWhiteSpace(SkuCode) || SelectedCategory == null)
        {
            StatusMessage = "Name, SKU Code, and Category are required.";
            return;
        }

        try
        {
            if (SelectedProduct == null)
            {
                // New Product
                var product = new Product
                {
                    Name = Name,
                    SKU = SkuCode,
                    Barcode = string.IsNullOrWhiteSpace(Barcode) ? SkuCode : Barcode,
                    CostPrice = CostPrice,
                    SellingPrice = SellingPrice,
                    CurrentStock = CurrentStock,
                    ReorderLevel = ReorderLevel,
                    CategoryId = SelectedCategory.Id,
                    BrandId = SelectedBrand?.Id,
                    SupplierId = SelectedSupplier?.Id
                };

                await _unitOfWork.Products.AddAsync(product);
                StatusMessage = "Product created successfully!";
            }
            else
            {
                // Update Existing
                SelectedProduct.Name = Name;
                SelectedProduct.SKU = SkuCode;
                SelectedProduct.Barcode = Barcode;
                SelectedProduct.CostPrice = CostPrice;
                SelectedProduct.SellingPrice = SellingPrice;
                SelectedProduct.CurrentStock = CurrentStock;
                SelectedProduct.ReorderLevel = ReorderLevel;
                SelectedProduct.CategoryId = SelectedCategory.Id;
                SelectedProduct.BrandId = SelectedBrand?.Id;
                SelectedProduct.SupplierId = SelectedSupplier?.Id;

                _unitOfWork.Products.Update(SelectedProduct);
                StatusMessage = "Product updated successfully!";
            }

            await _unitOfWork.SaveChangesAsync();
            await LoadDataAsync();
            ClearForm();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error saving product: {ex.Message}";
        }
    }

    [RelayCommand]
    private void ClearForm()
    {
        SelectedProduct = null;
        Name = string.Empty;
        SkuCode = string.Empty;
        Barcode = string.Empty;
        CostPrice = 0m;
        SellingPrice = 0m;
        CurrentStock = 0;
        ReorderLevel = 10;
        SelectedCategory = null;
        SelectedBrand = null;
        SelectedSupplier = null;
    }

    partial void OnSelectedProductChanged(Product? value)
    {
        if (value != null)
        {
            Name = value.Name;
            SkuCode = value.SKU;
            Barcode = value.Barcode;
            CostPrice = value.CostPrice;
            SellingPrice = value.SellingPrice;
            CurrentStock = value.CurrentStock;
            ReorderLevel = value.ReorderLevel;
            SelectedCategory = Categories.FirstOrDefault(c => c.Id == value.CategoryId);
            SelectedBrand = Brands.FirstOrDefault(b => b.Id == value.BrandId);
            SelectedSupplier = Suppliers.FirstOrDefault(s => s.Id == value.SupplierId);
        }
    }
}

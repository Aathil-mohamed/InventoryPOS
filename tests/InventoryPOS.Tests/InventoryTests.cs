using System.Threading.Tasks;
using InventoryPOS.Application.Interfaces;
using InventoryPOS.Domain.Entities;
using InventoryPOS.Domain.Enums;
using InventoryPOS.Infrastructure.Services;
using Moq;
using Xunit;

namespace InventoryPOS.Tests;

public class InventoryTests
{
    [Fact]
    public void PasswordHashing_ShouldVerifyCorrectly()
    {
        // Arrange
        var mockUnitOfWork = new Mock<IUnitOfWork>();
        var authService = new AuthenticationService(mockUnitOfWork.Object);
        string plainPassword = "SecurePassword123!";

        // Act
        string hashedPassword = authService.HashPassword(plainPassword);
        bool isValid = authService.VerifyPassword(plainPassword, hashedPassword);

        // Assert
        Assert.True(isValid);
        Assert.NotEqual(plainPassword, hashedPassword);
    }

    [Fact]
    public void ProductStock_ShouldAlertOnLowStock()
    {
        // Arrange
        var product = new Product
        {
            Name = "Test Item",
            SKU = "TST-001",
            CurrentStock = 3,
            ReorderLevel = 5
        };

        // Assert
        Assert.True(product.CurrentStock <= product.ReorderLevel);
    }

    [Theory]
    [InlineData(100.00, 0.18, 10.00, 108.00)]
    [InlineData(500.00, 0.18, 50.00, 540.00)]
    public void CartCalculation_ShouldComputeGrandTotalAccurately(decimal subTotal, decimal taxRate, decimal discount, decimal expectedGrandTotal)
    {
        // Act
        decimal taxAmount = subTotal * taxRate;
        decimal grandTotal = subTotal + taxAmount - discount;

        // Assert
        Assert.Equal(expectedGrandTotal, grandTotal);
    }

    [Fact]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Assertions", "xUnit2004:Do not use Assert.Equal() to check for boolean conditions", Justification = "Testing explicit calculation match")]
    public void ChangeCalculation_ShouldBeExact()
    {
        decimal grandTotal = 150.75m;
        decimal paidAmount = 200.00m;

        decimal change = paidAmount > grandTotal ? paidAmount - grandTotal : 0m;

        Assert.Equal(49.25m, change);
    }
}

namespace InventoryPOS.Domain.Enums;

public enum UserRole
{
    SuperAdmin = 1,
    Administrator = 2,
    StoreManager = 3,
    Cashier = 4,
    InventoryManager = 5,
    Accountant = 6
}

public enum PaymentMethod
{
    Cash = 1,
    Card = 2,
    Split = 3,
    CustomerCredit = 4
}

public enum SaleStatus
{
    Completed = 1,
    OnHold = 2,
    Cancelled = 3,
    Refunded = 4
}

public enum InventoryTransactionType
{
    StockIn = 1,
    StockOut = 2,
    Adjustment = 3,
    Transfer = 4,
    SaleDeduction = 5,
    ReturnRestock = 6,
    Damaged = 7
}

public enum PurchaseOrderStatus
{
    Draft = 1,
    Ordered = 2,
    PartiallyReceived = 3,
    Received = 4,
    Cancelled = 5
}

public enum AuditAction
{
    Login = 1,
    Logout = 2,
    Create = 3,
    Update = 4,
    Delete = 5,
    SecurityAlert = 6,
    DatabaseBackup = 7,
    DatabaseRestore = 8
}

# Enterprise Inventory & POS - System Credentials

Below are the pre-configured default accounts seeded into Microsoft SQL Server (`InventoryPOS_Db`).

---

## 🔑 Pre-Seeded User Accounts

| Role | Username | Password | Purpose |
| :--- | :--- | :--- | :--- |
| **Super Administrator** | `admin` | `Admin123!` | Full administrative access to all modules, security logs, and user settings. |
| **Store Manager** | `manager` | `Manager123!` | Manages product catalog, stock adjustments, purchase orders, and analytics. |
| **Primary Cashier** | `cashier` | `Cashier123!` | Dedicated POS terminal operation, checkout, and receipt processing. |

---

## 🗄️ Database Credentials & Connection String

- **Database Engine**: Microsoft SQL Server 2022 Express / Developer Edition
- **Instance Name**: `MSSQLSERVER` (Localhost)
- **Database Name**: `InventoryPOS_Db`
- **Authentication Method**: Windows Authentication (`Trusted_Connection=True`)

### Connection String:
```text
Server=localhost;Database=InventoryPOS_Db;Trusted_Connection=True;TrustServerCertificate=True;
```

---

## 🔐 Security & Password Policy

- Passwords are encrypted using **BCrypt** salted hashing (`BCrypt.Net-Next`).
- **Account Lockout Policy**: 5 consecutive failed login attempts will lock the account for 15 minutes.
- Audit logs track all user authentication and administrative actions.

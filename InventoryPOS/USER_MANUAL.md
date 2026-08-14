# Enterprise Inventory & POS - User Manual

Welcome to the **Enterprise Inventory & POS Management System**. This user manual covers system operation, modules, navigation, and step-by-step procedures.

---

## 🔐 1. Logging Into the System

1. Launch the application. The **Sign In** screen will appear.
2. Enter your assigned **Username** and **Password** (Refer to `CREDENTIALS.md` for default accounts).
3. Click **Sign In**.

> [!NOTE]
> If you enter incorrect credentials 5 times, the account will lock automatically for 15 minutes to protect against unauthorized access.

---

## 📊 2. Executive Dashboard

Upon successful login, you will land on the **Executive Dashboard**.

### Features:
- **KPI Summary Cards**: Real-time stats on Today's Sales, Monthly Revenue, Product Catalog count, and Low Stock Alerts.
- **Weekly Revenue Chart**: Visual trend analysis of weekly store sales.
- **Low Stock Warnings**: Instant list of products reaching reorder thresholds.
- **Recent POS Invoices**: Quick view of recent completed transactions.

---

## 🛒 3. Operating the POS Sales Terminal

Click **🛒 POS Sales Terminal** on the sidebar menu.

### Step-by-Step Checkout Process:
1. **Search Products**: Type product name, SKU, or scan barcode into the top search bar.
2. **Add to Cart**: Click **Add to Cart** on any item card.
3. **Cart Management**:
   - Subtotal, 10% Tax, and Grand Total calculate automatically.
   - Adjust quantities or remove items directly in the cart grid.
4. **Complete Payment**:
   - Enter the **Amount Tendered ($)** in the payment input box.
   - The system displays the change to return to the customer.
   - Click **COMPLETE SALE & PRINT RECEIPT**.
5. The inventory stock level is automatically deducted in SQL Server!

---

## 📦 4. Product Master Catalog Management

Click **📦 Product Master** on the sidebar menu.

### Adding a New Product:
1. Fill out the fields in the **Product Details Form**:
   - **Product Name** (e.g., *Wireless Keyboard*)
   - **SKU Code** (e.g., *PRD-KB-001*)
   - **Barcode / EAN**
   - **Cost Price ($)** and **Selling Price ($)**
   - **Current Stock** & **Category**
2. Click **Save Product**.

### Editing an Existing Product:
1. Select any product from the catalog table on the left.
2. Form fields will populate automatically with its details.
3. Modify the desired fields and click **Save Product**.

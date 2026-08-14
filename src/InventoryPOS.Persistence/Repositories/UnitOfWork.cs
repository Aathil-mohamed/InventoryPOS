using System.Linq.Expressions;
using InventoryPOS.Application.Interfaces;
using InventoryPOS.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventoryPOS.Persistence.Repositories;

public class Repository<T> : IRepository<T> where T : BaseEntity
{
    protected readonly ApplicationDbContext _context;

    public Repository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<T?> GetByIdAsync(int id)
    {
        return await _context.Set<T>().FindAsync(id);
    }

    public async Task<IEnumerable<T>> GetAllAsync()
    {
        return await _context.Set<T>().ToListAsync();
    }

    public async Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate)
    {
        return await _context.Set<T>().Where(predicate).ToListAsync();
    }

    public async Task AddAsync(T entity)
    {
        await _context.Set<T>().AddAsync(entity);
    }

    public void Update(T entity)
    {
        entity.LastModifiedAt = DateTime.UtcNow;
        _context.Set<T>().Update(entity);
    }

    public void Delete(T entity)
    {
        entity.IsDeleted = true;
        entity.LastModifiedAt = DateTime.UtcNow;
        _context.Set<T>().Update(entity);
    }
}

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;

    public UnitOfWork(ApplicationDbContext context)
    {
        _context = context;
        Users = new Repository<User>(_context);
        Products = new Repository<Product>(_context);
        Categories = new Repository<Category>(_context);
        Brands = new Repository<Brand>(_context);
        Suppliers = new Repository<Supplier>(_context);
        Customers = new Repository<Customer>(_context);
        Sales = new Repository<Sale>(_context);
        InventoryLogs = new Repository<InventoryLog>(_context);
        PurchaseOrders = new Repository<PurchaseOrder>(_context);
        AuditLogs = new Repository<AuditLog>(_context);
        SystemSettings = new Repository<SystemSetting>(_context);
    }

    public IRepository<User> Users { get; }
    public IRepository<Product> Products { get; }
    public IRepository<Category> Categories { get; }
    public IRepository<Brand> Brands { get; }
    public IRepository<Supplier> Suppliers { get; }
    public IRepository<Customer> Customers { get; }
    public IRepository<Sale> Sales { get; }
    public IRepository<InventoryLog> InventoryLogs { get; }
    public IRepository<PurchaseOrder> PurchaseOrders { get; }
    public IRepository<AuditLog> AuditLogs { get; }
    public IRepository<SystemSetting> SystemSettings { get; }

    public async Task<int> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync();
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}

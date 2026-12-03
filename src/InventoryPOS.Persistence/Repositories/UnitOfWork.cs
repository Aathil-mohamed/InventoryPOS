using System.Data;
using System.Linq.Expressions;
using InventoryPOS.Application.Interfaces;
using InventoryPOS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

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

    public void SetOriginalValue<TProperty>(T entity, string propertyName, TProperty value)
    {
        _context.Entry(entity).Property(propertyName).OriginalValue = value;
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
    private IDbContextTransaction? _currentTransaction;
    private static long _sqliteCounter = 0;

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

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_currentTransaction != null) return;
        _currentTransaction = await _context.Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            if (_currentTransaction != null)
            {
                await _currentTransaction.CommitAsync(cancellationToken);
            }
        }
        finally
        {
            if (_currentTransaction != null)
            {
                await _currentTransaction.DisposeAsync();
                _currentTransaction = null;
            }
        }
    }

    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (_currentTransaction != null)
            {
                await _currentTransaction.RollbackAsync(cancellationToken);
            }
        }
        finally
        {
            if (_currentTransaction != null)
            {
                await _currentTransaction.DisposeAsync();
                _currentTransaction = null;
            }
        }
    }

    public async Task<string> GenerateInvoiceNumberAsync(CancellationToken cancellationToken = default)
    {
        long sequenceNumber;

        if (_context.Database.IsSqlServer())
        {
            var conn = _context.Database.GetDbConnection();
            if (conn.State != ConnectionState.Open)
            {
                await conn.OpenAsync(cancellationToken);
            }

            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT NEXT VALUE FOR InvoiceSequence";
            if (_currentTransaction != null)
            {
                cmd.Transaction = _currentTransaction.GetDbTransaction();
            }

            var result = await cmd.ExecuteScalarAsync(cancellationToken);
            sequenceNumber = Convert.ToInt64(result);
        }
        else
        {
            sequenceNumber = Interlocked.Increment(ref _sqliteCounter);
        }

        return $"INV-{DateTime.UtcNow:yyyyMMdd}-{sequenceNumber:D6}";
    }

    public void Dispose()
    {
        _currentTransaction?.Dispose();
        _context.Dispose();
    }
}

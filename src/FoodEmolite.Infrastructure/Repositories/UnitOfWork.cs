using FoodEmolite.Domain.Interfaces;
using FoodEmolite.Infrastructure.Persistence;

namespace FoodEmolite.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;
    private readonly Dictionary<Type, object> _repositories = new();
    private readonly List<Func<Task>> _afterCommit = new();

    public UnitOfWork(AppDbContext context)
    {
        _context = context;
    }

    public IRepository<T> GetRepository<T>() where T : class
    {
        var type = typeof(T);
        if (!_repositories.TryGetValue(type, out var repo))
        {
            repo = new Repository<T>(_context);
            _repositories[type] = repo;
        }
        return (IRepository<T>)repo;
    }

    public Task<int> SaveChangesAsync()
        => _context.SaveChangesAsync();

    public async Task BeginTransactionAsync()
    {
        if (_context.Database.CurrentTransaction == null)
            await _context.Database.BeginTransactionAsync();
    }

    public async Task CommitAsync()
    {
        await _context.Database.CommitTransactionAsync();

        var actions = _afterCommit.ToList();
        _afterCommit.Clear();

        foreach (var action in actions)
            await action();
    }

    public async Task RollbackAsync()
    {
        _afterCommit.Clear();
        _context.ChangeTracker.Clear();

        if (_context.Database.CurrentTransaction != null)
            await _context.Database.RollbackTransactionAsync();
    }

    public Task RunAfterCommitAsync(Func<Task> action)
    {
        if (_context.Database.CurrentTransaction == null)
            return action();

        _afterCommit.Add(action);
        return Task.CompletedTask;
    }
}
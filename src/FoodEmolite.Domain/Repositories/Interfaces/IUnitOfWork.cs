using FoodEmolite.Domain.Entities;

namespace FoodEmolite.Domain.Interfaces;

public interface IUnitOfWork
{
    IRepository<T> GetRepository<T>() where T : class;
    Task<int> SaveChangesAsync();
    Task BeginTransactionAsync();
    Task CommitAsync();
    Task RollbackAsync();

    /// <summary>Đang có transaction thì đợi commit xong mới chạy, không có thì chạy ngay.</summary>
    Task RunAfterCommitAsync(Func<Task> action);
}

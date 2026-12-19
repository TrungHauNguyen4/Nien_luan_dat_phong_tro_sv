namespace TroSinhVien.Domain.Interfaces;

/// <summary>
/// Interface quản lý giao dịch CSDL (Unit of Work)
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task ExecuteSerializableAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default);
}

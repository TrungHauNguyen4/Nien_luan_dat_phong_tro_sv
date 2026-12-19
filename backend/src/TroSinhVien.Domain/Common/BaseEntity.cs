namespace TroSinhVien.Domain.Common;

/// <summary>
/// Lớp thực thể cơ sở định nghĩa khóa chính Id
/// </summary>
public abstract class BaseEntity
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
}

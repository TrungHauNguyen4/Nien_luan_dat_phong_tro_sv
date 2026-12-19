namespace TroSinhVien.Domain.Common;

/// <summary>
/// Lớp thực thể có lưu vết thời gian tạo, cập nhật và trạng thái xóa mềm
/// </summary>
public abstract class AuditableEntity : BaseEntity
{
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; } = false;
}

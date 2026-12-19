using TroSinhVien.Domain.Common;

namespace TroSinhVien.Domain.Entities;

/// <summary>
/// Thực thể quan hệ nhiều - nhiều giữa Phòng trọ và Tiện ích
/// </summary>
public class PhongTroTienIch : BaseEntity
{
    public string PhongTroId { get; set; } = string.Empty;
    public PhongTro? PhongTro { get; set; }

    public string TienIchId { get; set; } = string.Empty;
    public TienIch? TienIch { get; set; }
}

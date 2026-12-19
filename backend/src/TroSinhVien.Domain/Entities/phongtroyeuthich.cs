using TroSinhVien.Domain.Common;

namespace TroSinhVien.Domain.Entities;

/// <summary>
/// Thực thể phòng trọ yêu thích được lưu bởi sinh viên
/// </summary>
public class PhongTroYeuThich : BaseEntity
{
    public string SinhVienId { get; set; } = string.Empty;
    public NguoiDung? SinhVien { get; set; }

    public string PhongTroId { get; set; } = string.Empty;
    public PhongTro? PhongTro { get; set; }

    public DateTime NgayLuu { get; set; } = DateTime.UtcNow;
}

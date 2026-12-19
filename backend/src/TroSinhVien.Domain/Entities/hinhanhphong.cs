using TroSinhVien.Domain.Common;

namespace TroSinhVien.Domain.Entities;

/// <summary>
/// Thực thể hình ảnh phòng trọ
/// </summary>
public class HinhAnhPhong : BaseEntity
{
    public string PhongTroId { get; set; } = string.Empty;
    public PhongTro? PhongTro { get; set; }

    public string DuongDanAnh { get; set; } = string.Empty;
    public bool LaAnhChinh { get; set; } = false;
    public int ThuTuHienThi { get; set; } = 0;
}

using TroSinhVien.Domain.Common;

namespace TroSinhVien.Domain.Entities;

/// <summary>
/// Thực thể khu vực hành chính (Phường / Xã, Quận / Huyện, Thành phố)
/// </summary>
public class KhuVuc : BaseEntity
{
    public string TenPhuong { get; set; } = string.Empty;
    public string QuanHuyen { get; set; } = string.Empty;
    public string TinhThanh { get; set; } = "Cần Thơ";

    public ICollection<PhongTro> DanhSachPhongTro { get; set; } = new List<PhongTro>();
}

using TroSinhVien.Domain.Common;

namespace TroSinhVien.Domain.Entities;

/// <summary>
/// Thực thể bảng tin thông báo xóm trọ (cúp điện, cúp nước, nhắc nhở an ninh...)
/// </summary>
public class ThongBaoXomTro : AuditableEntity
{
    public string ChuTroId { get; set; } = string.Empty;
    public NguoiDung? ChuTro { get; set; }

    // NULL nếu gửi chung toàn bộ xóm trọ, hoặc gán ID nếu gửi riêng phòng
    public string? PhongTroId { get; set; }
    public PhongTro? PhongTro { get; set; }

    public string TieuDe { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
    public string? HinhAnh { get; set; }
    public string LoaiThongBao { get; set; } = "Chung"; // DienNuoc, AnNinh, VeSinh, ThuTien, Chung
    public string MucDoUuTien { get; set; } = "BinhThuong"; // BinhThuong, QuanTrong, KhanCap
    public bool GhimDauTrang { get; set; } = false;
    public DateTime? NgayHetHan { get; set; }
}

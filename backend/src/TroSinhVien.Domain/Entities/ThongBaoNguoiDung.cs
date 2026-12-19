using TroSinhVien.Domain.Common;

namespace TroSinhVien.Domain.Entities;

/// <summary>
/// Thông báo cá nhân theo từng người dùng (hợp đồng, lịch hẹn, phản ánh, bảng tin khẩn cấp...)
/// </summary>
public class ThongBaoNguoiDung : AuditableEntity
{
    public string NguoiNhanId { get; set; } = string.Empty;
    public NguoiDung? NguoiNhan { get; set; }

    public string Loai { get; set; } = "HeThong"; // HopDong, LichHen, PhanAnh, TinDang, XomTro, HeThong
    public string TieuDe { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
    public string? DuongDan { get; set; }
    public string? ThamChieuId { get; set; }

    public bool DaDoc { get; set; } = false;
    public DateTime? NgayDoc { get; set; }
}

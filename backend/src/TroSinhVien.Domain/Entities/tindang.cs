using TroSinhVien.Domain.Common;
using TroSinhVien.Domain.Enums;

namespace TroSinhVien.Domain.Entities;

/// <summary>
/// Thực thể tin đăng cho thuê phòng trọ (kiểm duyệt, thời hạn hiển thị, gia hạn)
/// </summary>
public class TinDang : AuditableEntity
{
    public string PhongTroId { get; set; } = string.Empty;
    public PhongTro? PhongTro { get; set; }

    public TrangThaiTinDang TrangThai { get; set; } = TrangThaiTinDang.ChoDuyet;
    public DateTime? NgayDang { get; set; }
    public DateTime? NgayHetHan { get; set; }
    public int SoNgayHienThi { get; set; } = 30;

    // Phục vụ quy trình kiểm duyệt (TC-C03)
    public string? LyDoTuChoi { get; set; }
    public string? GhiChuHuongDanSuaDoi { get; set; }
    public string? NguoiDuyetId { get; set; }
    public DateTime? NgayDuyet { get; set; }
}

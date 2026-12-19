using TroSinhVien.Domain.Common;

namespace TroSinhVien.Domain.Entities;

/// <summary>
/// Thực thể báo cáo vi phạm tin đăng / phòng trọ (gửi đến Quản trị viên)
/// </summary>
public class BaoCaoViPham : AuditableEntity
{
    public string PhongTroId { get; set; } = string.Empty;
    public PhongTro? PhongTro { get; set; }

    public string? NguoiBaoCaoId { get; set; }
    public NguoiDung? NguoiBaoCao { get; set; }

    public string LyDo { get; set; } = string.Empty;
    public string? MoTaChiTiet { get; set; }
    public bool DaXuLy { get; set; } = false;
    public string? KetQuaXuLy { get; set; }
}

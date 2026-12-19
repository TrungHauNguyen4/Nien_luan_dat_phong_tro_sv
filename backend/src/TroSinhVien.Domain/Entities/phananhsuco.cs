using TroSinhVien.Domain.Common;
using TroSinhVien.Domain.Enums;

namespace TroSinhVien.Domain.Entities;

/// <summary>
/// Thực thể phiếu phản ánh bất cập & sự cố xóm trọ (hỗ trợ trao đổi 2 chiều)
/// </summary>
public class PhanAnhSuCo : AuditableEntity
{
    public string MaPhieu { get; set; } = string.Empty; // Ví dụ: PA-801, PA-802

    public string PhongTroId { get; set; } = string.Empty;
    public PhongTro? PhongTro { get; set; }

    public string SinhVienId { get; set; } = string.Empty;
    public NguoiDung? SinhVien { get; set; }

    public string NoiTiepNhan { get; set; } = "Chủ trọ"; // Chủ trọ / Quản trị viên
    public string PhanLoai { get; set; } = "Cơ sở vật chất"; // Điện nước, An ninh, Tiếng ồn...
    public MucDoKhanCap MucDo { get; set; } = MucDoKhanCap.BinhThuong;
    public string TieuDe { get; set; } = string.Empty;
    public string MoTa { get; set; } = string.Empty;
    public string? AnhDinhKemUrl { get; set; }

    public TrangThaiPhanAnh TrangThai { get; set; } = TrangThaiPhanAnh.Moi;
    public int? DanhGiaHaiLongSao { get; set; } // 1 - 5 sao
    public string? PhanHoiGiaiQuyet { get; set; }

    /// <summary>
    /// Mốc thời gian hết hạn 24h tự động xóa cuộc trò chuyện và giải phóng bộ nhớ (UTC) sau khi trả phòng
    /// </summary>
    public DateTime? ThoiGianTuDongXoa { get; set; }

    public ICollection<BinhLuanPhanAnh> DanhSachBinhLuan { get; set; } = new List<BinhLuanPhanAnh>();
}

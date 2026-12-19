using TroSinhVien.Domain.Common;

namespace TroSinhVien.Domain.Entities;

/// <summary>
/// Thực thể bình luận / trao đổi trong phiếu phản ánh sự cố
/// </summary>
public class BinhLuanPhanAnh : AuditableEntity
{
    public string PhanAnhSuCoId { get; set; } = string.Empty;
    public PhanAnhSuCo? PhanAnhSuCo { get; set; }

    public string NguoiGuiId { get; set; } = string.Empty;
    public NguoiDung? NguoiGui { get; set; }

    public string NoiDung { get; set; } = string.Empty;
    public string? AnhDinhKemUrl { get; set; }
}

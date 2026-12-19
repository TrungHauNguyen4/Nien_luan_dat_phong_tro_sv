using TroSinhVien.Domain.Common;

namespace TroSinhVien.Domain.Entities;

/// <summary>
/// Thực thể đánh giá và nhận xét phòng trọ công khai của sinh viên
/// </summary>
public class DanhGiaPhongTro : AuditableEntity
{
    public string PhongTroId { get; set; } = string.Empty;
    public PhongTro? PhongTro { get; set; }

    public string SinhVienId { get; set; } = string.Empty;
    public NguoiDung? SinhVien { get; set; }

    public int SoSao { get; set; } = 5; // 1 đến 5 sao
    public string? TieuDe { get; set; }
    public string NoiDung { get; set; } = string.Empty;

    // Điểm đánh giá theo tiêu chí phụ (1-5 sao)
    public double DiemVeSinh { get; set; } = 5.0;
    public double DiemAnNinh { get; set; } = 5.0;
    public double DiemGiaCa { get; set; } = 5.0;
    public double DiemThaiDoChuTro { get; set; } = 5.0;

    // JSON danh sách URL hình ảnh đính kèm
    public string? HinhAnhDinhKemJson { get; set; }

    // Phản hồi từ chủ trọ
    public string? ChuTroPhanHoi { get; set; }
    public DateTime? NgayPhanHoi { get; set; }

    // Trạng thái kiểm duyệt
    public bool DaDuyet { get; set; } = true;
    public int LuotThichHuuIch { get; set; } = 0;
}

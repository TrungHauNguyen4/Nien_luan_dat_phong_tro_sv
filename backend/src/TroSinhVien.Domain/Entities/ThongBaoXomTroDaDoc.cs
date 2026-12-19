using TroSinhVien.Domain.Common;

namespace TroSinhVien.Domain.Entities;

/// <summary>
/// Lưu trạng thái đã đọc của từng sinh viên đối với mỗi thông báo xóm trọ
/// </summary>
public class ThongBaoXomTroDaDoc : BaseEntity
{
    public string ThongBaoId { get; set; } = string.Empty;
    public ThongBaoXomTro? ThongBao { get; set; }

    public string SinhVienId { get; set; } = string.Empty;
    public NguoiDung? SinhVien { get; set; }

    public DateTime NgayDoc { get; set; } = DateTime.UtcNow;
}

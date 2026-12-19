using TroSinhVien.Domain.Common;

namespace TroSinhVien.Domain.Entities;

/// <summary>
/// Cài đặt nhận thông báo của người dùng
/// </summary>
public class CaiDatThongBao : AuditableEntity
{
    public string NguoiDungId { get; set; } = string.Empty;
    public NguoiDung? NguoiDung { get; set; }

    public bool NhanThongBaoEmail { get; set; } = true;
    public bool NhanThongBaoSms { get; set; } = true;
    public bool NhanThongBaoDay { get; set; } = true;
    public bool ChiNhanTinKhanCap { get; set; } = false;
}

using TroSinhVien.Domain.Common;

namespace TroSinhVien.Domain.Entities;

/// <summary>
/// Bảng kê chi phí sinh hoạt phát sinh (điện, nước, internet, dịch vụ)
/// </summary>
public class ChiPhiPhong : BaseEntity
{
    public string PhongTroId { get; set; } = string.Empty;
    public PhongTro? PhongTro { get; set; }

    public decimal GiaDienKwh { get; set; } = 3500;        // VND/kWh
    public decimal GiaNuocKhoi { get; set; } = 20000;      // VND/m3
    public decimal PhiInternetThang { get; set; } = 0;     // VND/tháng
    public decimal PhiDichVuThang { get; set; } = 50000;   // VND/tháng (vệ sinh, rác, gửi xe)
}

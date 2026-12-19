using TroSinhVien.Domain.Common;

namespace TroSinhVien.Domain.Entities;

/// <summary>
/// Thực thể danh mục tiện ích phòng trọ (Wifi, Điều hòa, WC riêng, Máy giặt...)
/// </summary>
public class TienIch : BaseEntity
{
    public string MaTienIch { get; set; } = string.Empty; // wifi, ac, parking...
    public string TenTienIch { get; set; } = string.Empty; // "Wi-Fi", "Điều hòa"...
    public string IconName { get; set; } = string.Empty;   // "wifi", "air-vent"...

    public ICollection<PhongTroTienIch> DanhSachPhongTroTienIch { get; set; } = new List<PhongTroTienIch>();
}

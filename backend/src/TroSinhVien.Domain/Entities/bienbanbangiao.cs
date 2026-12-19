using TroSinhVien.Domain.Common;

namespace TroSinhVien.Domain.Entities;

/// <summary>
/// Thực thể biên bản bàn giao chỉ số điện nước ban đầu & trang thiết bị
/// </summary>
public class BienBanBanGiao : AuditableEntity
{
    public string HopDongThueId { get; set; } = string.Empty;
    public HopDongThue? HopDongThue { get; set; }

    public double ChiSoDienBanDau { get; set; } = 120.0;
    public double ChiSoNuocBanDau { get; set; } = 45.0;

    // Lưu danh sách trang thiết bị dạng JSON: [{ "name": "Điều hòa", "good": true }, ...]
    public string? DanhSachThietBiJson { get; set; }

    // Lưu danh sách URL ảnh biên bản bàn giao: ["assets/img/handover1.jpg", ...]
    public string? HinhAnhBanGiaoJson { get; set; }

    public string? GhiChuHienTrang { get; set; }
    public bool SinhVienDaKyXacNhan { get; set; } = false;
    public bool ChuTroDaKyXacNhan { get; set; } = false;
    public DateTime? NgayKyXacNhan { get; set; }
}

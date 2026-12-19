using TroSinhVien.Domain.Common;
using TroSinhVien.Domain.Enums;

namespace TroSinhVien.Domain.Entities;

/// <summary>
/// Thực thể yêu cầu liên hệ / đặt lịch hẹn xem phòng trọ
/// </summary>
public class YeuCauLienHe : AuditableEntity
{
    public string PhongTroId { get; set; } = string.Empty;
    public PhongTro? PhongTro { get; set; }

    public string? SinhVienId { get; set; }
    public NguoiDung? SinhVien { get; set; }

    public string HoTenNguoiLienHe { get; set; } = string.Empty;
    public string SoDienThoai { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? TruongHoacNgheNghiep { get; set; }
    public string? KhungGioLienHe { get; set; }      // Buổi sáng, Buổi chiều, Buổi tối, Bất kỳ lúc nào
    public DateTime? NgayDuKienDonVao { get; set; }
    public int SoNguoiO { get; set; } = 1;
    public string? LoiNhan { get; set; }

    public TrangThaiLienHe TrangThai { get; set; } = TrangThaiLienHe.Moi;
    public DateTime? ThoiGianHenChinhThuc { get; set; }
    public bool ChuTroDaXacNhanLich { get; set; } = false;
    public DateTime? ThoiGianChuTroXacNhan { get; set; }
    public bool SinhVienDaXacNhanLich { get; set; } = false;
    public DateTime? ThoiGianSinhVienXacNhan { get; set; }
    public string? GhiChuNoiBoChuTro { get; set; }
}

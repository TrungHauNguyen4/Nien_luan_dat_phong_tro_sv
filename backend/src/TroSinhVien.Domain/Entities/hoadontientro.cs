using TroSinhVien.Domain.Common;
using TroSinhVien.Domain.Enums;

namespace TroSinhVien.Domain.Entities;

/// <summary>
/// Thực thể hóa đơn tiền trọ và tiền điện nước phát sinh hàng tháng
/// </summary>
public class HoaDonTienTro : AuditableEntity
{
    public string MaHoaDon { get; set; } = string.Empty; // Ví dụ: HĐ-202610-P204

    public string HopDongThueId { get; set; } = string.Empty;
    public HopDongThue? HopDongThue { get; set; }

    public string PhongTroId { get; set; } = string.Empty;
    public PhongTro? PhongTro { get; set; }

    public string SinhVienId { get; set; } = string.Empty;
    public NguoiDung? SinhVien { get; set; }

    public int Thang { get; set; }
    public int Nam { get; set; }

    // Tiền thuê phòng cơ bản
    public decimal TienPhong { get; set; }

    // Chi phí điện
    public double SoDienCu { get; set; }
    public double SoDienMoi { get; set; }
    public double SoDienTieuThu => Math.Max(0, SoDienMoi - SoDienCu);
    public decimal DonGiaDien { get; set; } = 3500;
    public decimal TienDien { get; set; }

    // Chi phí nước
    public double SoNuocCu { get; set; }
    public double SoNuocMoi { get; set; }
    public double SoNuocTieuThu => Math.Max(0, SoNuocMoi - SoNuocCu);
    public decimal DonGiaNuoc { get; set; } = 20000;
    public decimal TienNuoc { get; set; }

    // Các khoản phụ phí định kỳ
    public decimal PhiInternet { get; set; } = 0;
    public decimal PhiDichVuRac { get; set; } = 0;
    public decimal ChiPhiPhatSinhKhac { get; set; } = 0;
    public string? GhiChuChiPhiPhatSinh { get; set; }

    // Tổng số tiền cần thanh toán
    public decimal TongTien { get; set; }

    // Kỳ hạn thanh toán & Trạng thái
    public DateTime HanDongTien { get; set; }
    public TrangThaiHoaDon TrangThai { get; set; } = TrangThaiHoaDon.ChuaThanhToan;
    public DateTime? NgayThanhToan { get; set; }
    public string? PhuongThucThanhToan { get; set; } // Chuyển khoản VietQR, Tiền mặt
    public string? GhiChuThanhToan { get; set; }
}

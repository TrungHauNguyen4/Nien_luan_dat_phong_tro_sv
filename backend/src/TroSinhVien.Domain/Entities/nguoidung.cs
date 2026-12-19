using TroSinhVien.Domain.Common;
using TroSinhVien.Domain.Enums;

namespace TroSinhVien.Domain.Entities;

/// <summary>
/// Thực thể người dùng hệ thống (Sinh viên, Chủ trọ, Quản trị viên)
/// </summary>
public class NguoiDung : AuditableEntity
{
    public string HoTen { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public string MatKhauHash { get; set; } = string.Empty;
    public VaiTroNguoiDung VaiTro { get; set; } = VaiTroNguoiDung.SinhVien;
    public bool TrangThaiHoatDong { get; set; } = true;
    public int TrangThaiTaiKhoan { get; set; } = 1; // 1: Hoạt động, 2: Chờ xác minh, 3: Đã khóa
    public string? AnhDaiDien { get; set; }
    public string? TenVietTat { get; set; }

    // Thông tin bổ sung cho Sinh viên & Cá nhân
    public string? TruongHoc { get; set; }
    public string? MaSoSinhVien { get; set; }
    public string? SoCccd { get; set; }
    public string? QueQuan { get; set; }
    public DateTime? NgaySinh { get; set; }
    public string? GioiTinh { get; set; }

    // Thông tin bổ sung cho Chủ trọ
    public string? TenNhaTro { get; set; }
    public string? SoTaiKhoanNganHang { get; set; }
    public string? TenNganHang { get; set; }
    public string? TenChuTaiKhoan { get; set; }

    // Quên mật khẩu qua OTP
    public string? MaOtpQuenMatKhau { get; set; }
    public DateTime? HanOtpQuenMatKhau { get; set; }

    // Danh sách điều hướng
    public ICollection<PhongTro> DanhSachPhongTro { get; set; } = new List<PhongTro>();
    public ICollection<PhongTroYeuThich> DanhSachPhongTroYeuThich { get; set; } = new List<PhongTroYeuThich>();
    public ICollection<YeuCauLienHe> DanhSachYeuCauLienHe { get; set; } = new List<YeuCauLienHe>();
    public ICollection<HopDongThue> DanhSachHopDongThue { get; set; } = new List<HopDongThue>();
    public ICollection<PhanAnhSuCo> DanhSachPhanAnhSuCo { get; set; } = new List<PhanAnhSuCo>();
    public ICollection<DanhGiaPhongTro> DanhSachDanhGia { get; set; } = new List<DanhGiaPhongTro>();
    public ICollection<HoaDonTienTro> DanhSachHoaDon { get; set; } = new List<HoaDonTienTro>();
    public ICollection<ThongBaoXomTro> DanhSachThongBao { get; set; } = new List<ThongBaoXomTro>();
}

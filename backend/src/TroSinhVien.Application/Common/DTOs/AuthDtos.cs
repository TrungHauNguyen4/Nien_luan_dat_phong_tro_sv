using System.ComponentModel.DataAnnotations;
using TroSinhVien.Domain.Enums;

namespace TroSinhVien.Application.Common.DTOs;

public class DangKyRequest
{
    [Required(ErrorMessage = "Họ tên là bắt buộc")]
    [MaxLength(150, ErrorMessage = "Họ tên tối đa 150 ký tự")]
    public string HoTen { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email là bắt buộc")]
    [EmailAddress(ErrorMessage = "Định dạng email không hợp lệ")]
    [MaxLength(150, ErrorMessage = "Email tối đa 150 ký tự")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
    [MaxLength(20, ErrorMessage = "Số điện thoại tối đa 20 ký tự")]
    public string? SoDienThoai { get; set; }

    [Required(ErrorMessage = "Mật khẩu là bắt buộc")]
    [MinLength(6, ErrorMessage = "Mật khẩu phải có ít nhất 6 ký tự")]
    public string MatKhau { get; set; } = string.Empty;

    public VaiTroNguoiDung VaiTro { get; set; } = VaiTroNguoiDung.SinhVien;
}

public class DangNhapRequest
{
    [Required(ErrorMessage = "Email là bắt buộc")]
    [EmailAddress(ErrorMessage = "Định dạng email không hợp lệ")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mật khẩu là bắt buộc")]
    public string MatKhau { get; set; } = string.Empty;
}

public class NguoiDungDto
{
    public string Id { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public string VaiTro { get; set; } = string.Empty;
    public int TrangThaiTaiKhoan { get; set; } = 1;
    public string? AnhDaiDien { get; set; }
    public string? TenVietTat { get; set; }
    public DateTime CreatedAt { get; set; }

    // Thông tin bổ sung Sinh viên
    public string? TruongHoc { get; set; }
    public string? MaSoSinhVien { get; set; }
    public string? SoCccd { get; set; }
    public string? QueQuan { get; set; }
    public DateTime? NgaySinh { get; set; }
    public string? GioiTinh { get; set; }

    // Thông tin bổ sung Chủ trọ
    public string? TenNhaTro { get; set; }
    public string? SoTaiKhoanNganHang { get; set; }
    public string? TenNganHang { get; set; }
    public string? TenChuTaiKhoan { get; set; }
}

public class AuthResponse
{
    public bool ThanhCong { get; set; }
    public string ThongBao { get; set; } = string.Empty;
    public string? Token { get; set; }
    public NguoiDungDto? NguoiDung { get; set; }
}

public class DoiMatKhauRequest
{
    [Required(ErrorMessage = "Mật khẩu hiện tại là bắt buộc")]
    public string MatKhauHienTai { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mật khẩu mới là bắt buộc")]
    [MinLength(6, ErrorMessage = "Mật khẩu mới phải có ít nhất 6 ký tự")]
    public string MatKhauMoi { get; set; } = string.Empty;
}

public class CapNhatProfileRequest
{
    [Required(ErrorMessage = "Họ tên là bắt buộc")]
    [MaxLength(150, ErrorMessage = "Họ tên tối đa 150 ký tự")]
    public string HoTen { get; set; } = string.Empty;

    [MaxLength(20, ErrorMessage = "Số điện thoại tối đa 20 ký tự")]
    public string? SoDienThoai { get; set; }

    public string? AnhDaiDien { get; set; }

    // Thông tin sinh viên
    public string? TruongHoc { get; set; }
    public string? MaSoSinhVien { get; set; }
    public string? SoCccd { get; set; }
    public string? QueQuan { get; set; }
    public DateTime? NgaySinh { get; set; }
    public string? GioiTinh { get; set; }

    // Thông tin chủ trọ
    public string? TenNhaTro { get; set; }
    public string? SoTaiKhoanNganHang { get; set; }
    public string? TenNganHang { get; set; }
    public string? TenChuTaiKhoan { get; set; }
}

public class YeuCauQuenMatKhauRequest
{
    [Required(ErrorMessage = "Email là bắt buộc")]
    [EmailAddress(ErrorMessage = "Định dạng email không hợp lệ")]
    public string Email { get; set; } = string.Empty;
}

public class XacNhanDatLaiMatKhauRequest
{
    [Required(ErrorMessage = "Email là bắt buộc")]
    [EmailAddress(ErrorMessage = "Định dạng email không hợp lệ")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mã OTP là bắt buộc")]
    [StringLength(6, MinimumLength = 6, ErrorMessage = "Mã OTP gồm đúng 6 chữ số")]
    public string MaOtp { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mật khẩu mới là bắt buộc")]
    [MinLength(6, ErrorMessage = "Mật khẩu mới phải có ít nhất 6 ký tự")]
    public string MatKhauMoi { get; set; } = string.Empty;
}

public class QuenMatKhauResponse
{
    public bool ThanhCong { get; set; }
    public string ThongBao { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? MaOtpDemo { get; set; }
    public int ThoiHanPhut { get; set; } = 10;
}


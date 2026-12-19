using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Features.Auth.Commands;
using TroSinhVien.Application.Features.Auth.Queries;

namespace TroSinhVien.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : BaseApiController
{
    /// <summary>Đăng ký tài khoản mới (Sinh viên hoặc Chủ trọ)</summary>
    [HttpPost("register")]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth")]
    public async Task<IActionResult> DangKy([FromBody] DangKyRequest request, CancellationToken ct)
        => Ok(await Mediator.Send(
            new DangKyCommand(request.HoTen, request.Email, request.SoDienThoai, request.MatKhau, request.VaiTro), ct));

    /// <summary>Đăng nhập bằng Email và Mật khẩu, sinh JWT Bearer Token</summary>
    [HttpPost("login")]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth")]
    public async Task<IActionResult> DangNhap([FromBody] DangNhapRequest request, CancellationToken ct)
        => Ok(await Mediator.Send(new DangNhapCommand(request.Email, request.MatKhau), ct));

    /// <summary>Lấy thông tin cá nhân của người dùng hiện tại</summary>
    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> LayThongTinCaNhan(CancellationToken ct)
        => Ok(new { ThanhCong = true, DuLieu = await Mediator.Send(new LayThongTinCaNhanQuery(), ct) });

    /// <summary>Cập nhật thông tin cá nhân (Họ tên, SĐT, Thông tin học tập / chủ trọ)</summary>
    [HttpPut("profile")]
    [Authorize]
    public async Task<IActionResult> CapNhatProfile([FromBody] CapNhatProfileRequest r, CancellationToken ct)
    {
        var dto = await Mediator.Send(new CapNhatProfileCommand(
            r.HoTen, r.SoDienThoai, r.AnhDaiDien,
            r.TruongHoc, r.MaSoSinhVien, r.SoCccd, r.QueQuan, r.NgaySinh, r.GioiTinh,
            r.TenNhaTro, r.SoTaiKhoanNganHang, r.TenNganHang, r.TenChuTaiKhoan), ct);

        return Ok(new { ThanhCong = true, ThongBao = "Cập nhật hồ sơ thành công!", DuLieu = dto });
    }

    /// <summary>Tải lên ảnh đại diện tài khoản</summary>
    [HttpPost("avatar")]
    [Authorize]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadAvatar(IFormFile file, CancellationToken ct)
    {
        await using var stream = file?.OpenReadStream();
        var result = await Mediator.Send(new UploadAvatarCommand(stream, file?.FileName, file?.Length ?? 0), ct);

        return Ok(new
        {
            ThanhCong = true,
            ThongBao = "Cập nhật ảnh đại diện thành công!",
            DuongDanAnh = result.DuongDanAnh,
            DuLieu = result.NguoiDung
        });
    }

    /// <summary>Yêu cầu cấp mã OTP khôi phục mật khẩu</summary>
    [HttpPost("forgot-password")]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth")]
    public async Task<IActionResult> QuenMatKhau([FromBody] YeuCauQuenMatKhauRequest request, [FromServices] IWebHostEnvironment env, CancellationToken ct)
    {
        var r = await Mediator.Send(new QuenMatKhauCommand(request.Email), ct);
        if (!env.IsDevelopment()) r.MaOtpDemo = null;
        return Ok(r);
    }

    /// <summary>Xác thực OTP và đặt lại mật khẩu mới</summary>
    [HttpPost("reset-password")]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth")]
    public async Task<IActionResult> DatLaiMatKhau([FromBody] XacNhanDatLaiMatKhauRequest request, CancellationToken ct)
    {
        await Mediator.Send(new DatLaiMatKhauCommand(request.Email, request.MaOtp, request.MatKhauMoi), ct);
        return Ok(new
        {
            ThanhCong = true,
            ThongBao = "Đặt lại mật khẩu thành công! Bạn có thể sử dụng mật khẩu mới để đăng nhập ngay bây giờ."
        });
    }

    /// <summary>Đổi mật khẩu tài khoản</summary>
    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> DoiMatKhau([FromBody] DoiMatKhauRequest request, CancellationToken ct)
    {
        await Mediator.Send(new DoiMatKhauCommand(request.MatKhauHienTai, request.MatKhauMoi), ct);
        return Ok(new { ThanhCong = true, ThongBao = "Đổi mật khẩu thành công!" });
    }

    /// <summary>Người dùng tự yêu cầu xóa tài khoản cá nhân (Soft Delete an toàn)</summary>
    [HttpDelete("account")]
    [Authorize]
    public async Task<IActionResult> XoaTaiKhoanCaNhan(CancellationToken ct)
    {
        await Mediator.Send(new XoaTaiKhoanCommand(), ct);
        return Ok(new
        {
            ThanhCong = true,
            ThongBao = "Tài khoản của bạn đã được xóa thành công khỏi hệ thống. Hẹn gặp lại bạn!"
        });
    }
}

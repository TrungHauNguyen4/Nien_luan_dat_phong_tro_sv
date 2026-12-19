using FluentValidation;
using MediatR;
using TroSinhVien.Application.Common.Behaviours;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;

namespace TroSinhVien.Application.Features.Auth.Commands;

public record DangKyCommand(string HoTen, string Email, string? SoDienThoai, string MatKhau, VaiTroNguoiDung VaiTro)
    : IRequest<AuthResponse>;

public sealed class DangKyValidator : AbstractValidator<DangKyCommand>
{
    public DangKyValidator()
    {
        RuleFor(x => x.HoTen).NotEmpty().WithMessage("Họ tên là bắt buộc")
            .MaximumLength(150).WithMessage("Họ tên tối đa 150 ký tự");
        RuleFor(x => x.Email).NotEmpty().WithMessage("Email là bắt buộc")
            .EmailAddress().WithMessage("Định dạng email không hợp lệ")
            .MaximumLength(150).WithMessage("Email tối đa 150 ký tự");
        RuleFor(x => x.SoDienThoai)
            .MaximumLength(20).WithMessage("Số điện thoại tối đa 20 ký tự")
            .Must(CommonValidationRules.BeValidPhoneOrEmpty).WithMessage("Số điện thoại không đúng định dạng Việt Nam (10–11 số)");
        RuleFor(x => x.MatKhau).NotEmpty().WithMessage("Mật khẩu là bắt buộc")
            .MinimumLength(6).WithMessage("Mật khẩu phải có ít nhất 6 ký tự");
        RuleFor(x => x.VaiTro).IsInEnum().WithMessage("Vai trò người dùng không hợp lệ");
    }
}

public sealed class DangKyHandler : IRequestHandler<DangKyCommand, AuthResponse>
{
    private readonly IRepository<NguoiDung> _nguoiDungs;
    private readonly IUnitOfWork _uow;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenGenerator _jwt;

    public DangKyHandler(IRepository<NguoiDung> nguoiDungs, IUnitOfWork uow, IPasswordHasher hasher, IJwtTokenGenerator jwt)
    {
        _nguoiDungs = nguoiDungs;
        _uow = uow;
        _hasher = hasher;
        _jwt = jwt;
    }

    public async Task<AuthResponse> Handle(DangKyCommand request, CancellationToken ct)
    {
        var emailLower = request.Email.Trim().ToLower();

        if (await _nguoiDungs.AnyAsync(new NguoiDungTheoEmailSpec(emailLower, chiChuaXoa: false, tracking: false), ct))
            throw new BadRequestException("Địa chỉ email này đã được sử dụng. Vui lòng chọn email khác hoặc đăng nhập.");

        // Không cho phép tự đăng ký tài khoản Quản trị viên
        var vaiTro = request.VaiTro == VaiTroNguoiDung.QuanTri ? VaiTroNguoiDung.SinhVien : request.VaiTro;
        var hoTen = request.HoTen.Trim();

        var nguoiDung = new NguoiDung
        {
            Id = "U" + Guid.NewGuid().ToString("N")[..8].ToUpper(),
            HoTen = hoTen,
            Email = emailLower,
            SoDienThoai = request.SoDienThoai?.Trim(),
            MatKhauHash = _hasher.HashPassword(request.MatKhau),
            VaiTro = vaiTro,
            TrangThaiHoatDong = true,
            TrangThaiTaiKhoan = 1,
            TenVietTat = AuthMapper.TaoTenVietTat(hoTen, "SV"),
            CreatedAt = DateTime.UtcNow
        };

        await _nguoiDungs.AddAsync(nguoiDung, ct);
        await _uow.SaveChangesAsync(ct);

        return new AuthResponse
        {
            ThanhCong = true,
            ThongBao = "Đăng ký tài khoản thành công!",
            Token = _jwt.GenerateToken(nguoiDung),
            NguoiDung = AuthMapper.ToDto(nguoiDung)
        };
    }
}


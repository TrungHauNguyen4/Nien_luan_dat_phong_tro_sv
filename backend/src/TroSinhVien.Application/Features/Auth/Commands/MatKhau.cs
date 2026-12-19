using System.Security.Cryptography;
using FluentValidation;
using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Interfaces;

namespace TroSinhVien.Application.Features.Auth.Commands;

// ---------- Quên mật khẩu: cấp OTP ----------
public record QuenMatKhauCommand(string Email) : IRequest<QuenMatKhauResponse>;

public sealed class QuenMatKhauValidator : AbstractValidator<QuenMatKhauCommand>
{
    public QuenMatKhauValidator()
    {
        RuleFor(x => x.Email).NotEmpty().WithMessage("Email là bắt buộc")
            .EmailAddress().WithMessage("Định dạng email không hợp lệ");
    }
}

public sealed class QuenMatKhauHandler : IRequestHandler<QuenMatKhauCommand, QuenMatKhauResponse>
{
    private readonly IRepository<NguoiDung> _nguoiDungs;
    private readonly IUnitOfWork _uow;

    public QuenMatKhauHandler(IRepository<NguoiDung> nguoiDungs, IUnitOfWork uow)
    {
        _nguoiDungs = nguoiDungs;
        _uow = uow;
    }

    public async Task<QuenMatKhauResponse> Handle(QuenMatKhauCommand request, CancellationToken ct)
    {
        var emailLower = request.Email.Trim().ToLower();
        var u = await _nguoiDungs.FirstOrDefaultAsync(new NguoiDungTheoEmailSpec(emailLower, chiChuaXoa: true, tracking: true), ct)
            ?? throw new BadRequestException("Không tìm thấy tài khoản tương ứng với địa chỉ email này.");

        if (!u.TrangThaiHoatDong || u.TrangThaiTaiKhoan == 3)
            throw new BadRequestException("Tài khoản của bạn đang bị khóa. Vui lòng liên hệ ban quản trị để được hỗ trợ.");

        var otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        u.MaOtpQuenMatKhau = otp;
        u.HanOtpQuenMatKhau = DateTime.UtcNow.AddMinutes(10);
        u.UpdatedAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync(ct);

        return new QuenMatKhauResponse
        {
            ThanhCong = true,
            ThongBao = "Mã xác thực OTP đã được tạo thành công!",
            Email = emailLower,
            MaOtpDemo = otp, // OTP demo phục vụ kiểm thử cục bộ (giữ nguyên hành vi cũ)
            ThoiHanPhut = 10
        };
    }
}

// ---------- Đặt lại mật khẩu bằng OTP ----------
public record DatLaiMatKhauCommand(string Email, string MaOtp, string MatKhauMoi) : IRequest;

public sealed class DatLaiMatKhauValidator : AbstractValidator<DatLaiMatKhauCommand>
{
    public DatLaiMatKhauValidator()
    {
        RuleFor(x => x.Email).NotEmpty().WithMessage("Email là bắt buộc")
            .EmailAddress().WithMessage("Định dạng email không hợp lệ");
        RuleFor(x => x.MaOtp).NotEmpty().WithMessage("Mã OTP là bắt buộc")
            .Length(6).WithMessage("Mã OTP gồm đúng 6 chữ số");
        RuleFor(x => x.MatKhauMoi).NotEmpty().WithMessage("Mật khẩu mới là bắt buộc")
            .MinimumLength(6).WithMessage("Mật khẩu mới phải có ít nhất 6 ký tự");
    }
}

public sealed class DatLaiMatKhauHandler : IRequestHandler<DatLaiMatKhauCommand>
{
    private readonly IRepository<NguoiDung> _nguoiDungs;
    private readonly IUnitOfWork _uow;
    private readonly IPasswordHasher _hasher;

    public DatLaiMatKhauHandler(IRepository<NguoiDung> nguoiDungs, IUnitOfWork uow, IPasswordHasher hasher)
    {
        _nguoiDungs = nguoiDungs;
        _uow = uow;
        _hasher = hasher;
    }

    public async Task Handle(DatLaiMatKhauCommand request, CancellationToken ct)
    {
        var emailLower = request.Email.Trim().ToLower();
        var u = await _nguoiDungs.FirstOrDefaultAsync(new NguoiDungTheoEmailSpec(emailLower, chiChuaXoa: true, tracking: true), ct)
            ?? throw new BadRequestException("Không tìm thấy tài khoản tương ứng với email này.");

        if (string.IsNullOrEmpty(u.MaOtpQuenMatKhau) || u.MaOtpQuenMatKhau != request.MaOtp.Trim())
            throw new BadRequestException("Mã xác thực OTP không chính xác. Vui lòng kiểm tra lại.");

        if (!u.HanOtpQuenMatKhau.HasValue || u.HanOtpQuenMatKhau.Value < DateTime.UtcNow)
            throw new BadRequestException("Mã xác thực OTP đã hết hạn sử dụng (quá 10 phút). Vui lòng yêu cầu mã mới.");

        u.MatKhauHash = _hasher.HashPassword(request.MatKhauMoi);
        u.MaOtpQuenMatKhau = null;
        u.HanOtpQuenMatKhau = null;
        u.UpdatedAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync(ct);
    }
}

// ---------- Đổi mật khẩu ----------
public record DoiMatKhauCommand(string MatKhauHienTai, string MatKhauMoi) : IRequest;

public sealed class DoiMatKhauValidator : AbstractValidator<DoiMatKhauCommand>
{
    public DoiMatKhauValidator()
    {
        RuleFor(x => x.MatKhauHienTai).NotEmpty().WithMessage("Mật khẩu hiện tại là bắt buộc");
        RuleFor(x => x.MatKhauMoi).NotEmpty().WithMessage("Mật khẩu mới là bắt buộc")
            .MinimumLength(6).WithMessage("Mật khẩu mới phải có ít nhất 6 ký tự");
    }
}

public sealed class DoiMatKhauHandler : IRequestHandler<DoiMatKhauCommand>
{
    private readonly IRepository<NguoiDung> _nguoiDungs;
    private readonly IUnitOfWork _uow;
    private readonly IPasswordHasher _hasher;
    private readonly ICurrentUserService _currentUser;

    public DoiMatKhauHandler(IRepository<NguoiDung> nguoiDungs, IUnitOfWork uow, IPasswordHasher hasher, ICurrentUserService currentUser)
    {
        _nguoiDungs = nguoiDungs;
        _uow = uow;
        _hasher = hasher;
        _currentUser = currentUser;
    }

    public async Task Handle(DoiMatKhauCommand request, CancellationToken ct)
    {
        var userId = AuthMapper.LayUserId(_currentUser);
        var u = await _nguoiDungs.FirstOrDefaultAsync(new NguoiDungTheoIdSpec(userId, chiChuaXoa: true, tracking: true), ct)
            ?? throw new NotFoundException("Không tìm thấy thông tin tài khoản.");

        if (!AuthMapper.MatKhauHopLe(_hasher, request.MatKhauHienTai, u.MatKhauHash))
            throw new BadRequestException("Mật khẩu hiện tại không chính xác.");

        u.MatKhauHash = _hasher.HashPassword(request.MatKhauMoi);
        u.UpdatedAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync(ct);
    }
}


using FluentValidation;
using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Interfaces;

namespace TroSinhVien.Application.Features.Auth.Commands;

public record DangNhapCommand(string Email, string MatKhau) : IRequest<AuthResponse>;

public sealed class DangNhapValidator : AbstractValidator<DangNhapCommand>
{
    public DangNhapValidator()
    {
        RuleFor(x => x.Email).NotEmpty().WithMessage("Email là bắt buộc")
            .EmailAddress().WithMessage("Định dạng email không hợp lệ");
        RuleFor(x => x.MatKhau).NotEmpty().WithMessage("Mật khẩu là bắt buộc");
    }
}

public sealed class DangNhapHandler : IRequestHandler<DangNhapCommand, AuthResponse>
{
    private const string LoiSaiThongTin = "Email hoặc mật khẩu không chính xác.";

    private readonly IRepository<NguoiDung> _nguoiDungs;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenGenerator _jwt;

    public DangNhapHandler(IRepository<NguoiDung> nguoiDungs, IPasswordHasher hasher, IJwtTokenGenerator jwt)
    {
        _nguoiDungs = nguoiDungs;
        _hasher = hasher;
        _jwt = jwt;
    }

    public async Task<AuthResponse> Handle(DangNhapCommand request, CancellationToken ct)
    {
        var emailLower = request.Email.Trim().ToLower();

        var nguoiDung = await _nguoiDungs.FirstOrDefaultAsync(new NguoiDungTheoEmailSpec(emailLower, false, false), ct)
            ?? throw new BadRequestException(LoiSaiThongTin);

        if (!nguoiDung.TrangThaiHoatDong || nguoiDung.TrangThaiTaiKhoan == 3)
            throw new ForbiddenException("Tài khoản của bạn đã bị khóa. Vui lòng liên hệ ban quản trị để được hỗ trợ.");

        if (!AuthMapper.MatKhauHopLe(_hasher, request.MatKhau, nguoiDung.MatKhauHash))
            throw new BadRequestException(LoiSaiThongTin);

        return new AuthResponse
        {
            ThanhCong = true,
            ThongBao = "Đăng nhập thành công!",
            Token = _jwt.GenerateToken(nguoiDung),
            NguoiDung = AuthMapper.ToDto(nguoiDung)
        };
    }
}


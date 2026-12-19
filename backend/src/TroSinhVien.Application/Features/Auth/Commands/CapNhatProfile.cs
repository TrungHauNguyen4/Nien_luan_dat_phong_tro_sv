using FluentValidation;
using MediatR;
using TroSinhVien.Application.Common.Behaviours;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Interfaces;

namespace TroSinhVien.Application.Features.Auth.Commands;

public record CapNhatProfileCommand(
    string HoTen, string? SoDienThoai, string? AnhDaiDien,
    string? TruongHoc, string? MaSoSinhVien, string? SoCccd, string? QueQuan, DateTime? NgaySinh, string? GioiTinh,
    string? TenNhaTro, string? SoTaiKhoanNganHang, string? TenNganHang, string? TenChuTaiKhoan)
    : IRequest<NguoiDungDto>;

public sealed class CapNhatProfileValidator : AbstractValidator<CapNhatProfileCommand>
{
    public CapNhatProfileValidator()
    {
        RuleFor(x => x.HoTen).NotEmpty().WithMessage("Họ tên là bắt buộc")
            .MaximumLength(150).WithMessage("Họ tên tối đa 150 ký tự");
        RuleFor(x => x.SoDienThoai)
            .MaximumLength(20).WithMessage("Số điện thoại tối đa 20 ký tự")
            .Must(CommonValidationRules.BeValidPhoneOrEmpty).WithMessage("Số điện thoại không đúng định dạng Việt Nam (10–11 số)");
        RuleFor(x => x.SoCccd)
            .MaximumLength(20).WithMessage("Số CCCD tối đa 20 ký tự")
            .Must(CommonValidationRules.BeValidCccdOrEmpty).WithMessage("Số CCCD phải gồm đúng 9 hoặc 12 chữ số");
        RuleFor(x => x.GioiTinh).MaximumLength(10).WithMessage("Giới tính tối đa 10 ký tự");
        RuleFor(x => x.TenNhaTro).MaximumLength(150).WithMessage("Tên nhà trọ tối đa 150 ký tự");
        RuleFor(x => x.SoTaiKhoanNganHang).MaximumLength(50).WithMessage("Số tài khoản ngân hàng tối đa 50 ký tự");
        RuleFor(x => x.TenNganHang).MaximumLength(100).WithMessage("Tên ngân hàng tối đa 100 ký tự");
        RuleFor(x => x.TenChuTaiKhoan).MaximumLength(150).WithMessage("Tên chủ tài khoản tối đa 150 ký tự");
    }
}

public sealed class CapNhatProfileHandler : IRequestHandler<CapNhatProfileCommand, NguoiDungDto>
{
    private readonly IRepository<NguoiDung> _nguoiDungs;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public CapNhatProfileHandler(IRepository<NguoiDung> nguoiDungs, IUnitOfWork uow, ICurrentUserService currentUser)
    {
        _nguoiDungs = nguoiDungs;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<NguoiDungDto> Handle(CapNhatProfileCommand r, CancellationToken ct)
    {
        var userId = AuthMapper.LayUserId(_currentUser);
        var u = await _nguoiDungs.FirstOrDefaultAsync(new NguoiDungTheoIdSpec(userId, chiChuaXoa: true, tracking: true), ct)
            ?? throw new NotFoundException("Không tìm thấy thông tin tài khoản.");

        u.HoTen = r.HoTen.Trim();
        u.SoDienThoai = r.SoDienThoai?.Trim();
        if (!string.IsNullOrEmpty(r.AnhDaiDien)) u.AnhDaiDien = r.AnhDaiDien;

        // Thông tin sinh viên & cá nhân
        if (!string.IsNullOrEmpty(r.TruongHoc)) u.TruongHoc = r.TruongHoc.Trim();
        if (!string.IsNullOrEmpty(r.MaSoSinhVien)) u.MaSoSinhVien = r.MaSoSinhVien.Trim();
        if (!string.IsNullOrEmpty(r.SoCccd)) u.SoCccd = r.SoCccd.Trim();
        if (!string.IsNullOrEmpty(r.QueQuan)) u.QueQuan = r.QueQuan.Trim();
        if (r.NgaySinh.HasValue) u.NgaySinh = r.NgaySinh.Value;
        if (!string.IsNullOrEmpty(r.GioiTinh)) u.GioiTinh = r.GioiTinh.Trim();

        // Thông tin chủ trọ
        if (!string.IsNullOrEmpty(r.TenNhaTro)) u.TenNhaTro = r.TenNhaTro.Trim();
        if (!string.IsNullOrEmpty(r.SoTaiKhoanNganHang)) u.SoTaiKhoanNganHang = r.SoTaiKhoanNganHang.Trim();
        if (!string.IsNullOrEmpty(r.TenNganHang)) u.TenNganHang = r.TenNganHang.Trim();
        if (!string.IsNullOrEmpty(r.TenChuTaiKhoan)) u.TenChuTaiKhoan = r.TenChuTaiKhoan.Trim();

        u.TenVietTat = AuthMapper.TaoTenVietTat(u.HoTen, "ND");
        u.UpdatedAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync(ct);

        return AuthMapper.ToDto(u);
    }
}


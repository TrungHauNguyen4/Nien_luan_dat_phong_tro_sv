using FluentValidation;
using TroSinhVien.Application.Common.Behaviours;

namespace TroSinhVien.Application.Features.Admin.NguoiDung;

public sealed class TaoNguoiDungAdminValidator : AbstractValidator<TaoNguoiDungAdminCommand>
{
    public TaoNguoiDungAdminValidator()
    {
        RuleFor(x => x.Dto.HoTen)
            .NotEmpty().WithMessage("Họ tên là bắt buộc.")
            .MaximumLength(150).WithMessage("Họ tên tối đa 150 ký tự.");

        RuleFor(x => x.Dto.Email)
            .NotEmpty().WithMessage("Email là bắt buộc.")
            .EmailAddress().WithMessage("Định dạng email không hợp lệ.")
            .MaximumLength(150).WithMessage("Email tối đa 150 ký tự.");

        RuleFor(x => x.Dto.SoDienThoai)
            .MaximumLength(20).WithMessage("Số điện thoại tối đa 20 ký tự.")
            .Must(CommonValidationRules.BeValidPhoneOrEmpty)
            .WithMessage("Số điện thoại không đúng định dạng Việt Nam (10–11 số).");

        RuleFor(x => x.Dto.MatKhau)
            .MinimumLength(6).When(x => !string.IsNullOrWhiteSpace(x.Dto.MatKhau))
            .WithMessage("Mật khẩu phải có ít nhất 6 ký tự.");

        RuleFor(x => x.Dto.VaiTro)
            .IsInEnum().WithMessage("Vai trò người dùng không hợp lệ.");
    }
}

public sealed class CapNhatNguoiDungAdminValidator : AbstractValidator<CapNhatNguoiDungAdminCommand>
{
    public CapNhatNguoiDungAdminValidator()
    {
        RuleFor(x => x.Dto.HoTen)
            .NotEmpty().WithMessage("Họ tên là bắt buộc.")
            .MaximumLength(150).WithMessage("Họ tên tối đa 150 ký tự.");

        RuleFor(x => x.Dto.Email)
            .NotEmpty().WithMessage("Email là bắt buộc.")
            .EmailAddress().WithMessage("Định dạng email không hợp lệ.")
            .MaximumLength(150).WithMessage("Email tối đa 150 ký tự.");

        RuleFor(x => x.Dto.SoDienThoai)
            .MaximumLength(20).WithMessage("Số điện thoại tối đa 20 ký tự.")
            .Must(CommonValidationRules.BeValidPhoneOrEmpty)
            .WithMessage("Số điện thoại không đúng định dạng Việt Nam (10–11 số).");

        RuleFor(x => x.Dto.MatKhauMoi)
            .MinimumLength(6).When(x => !string.IsNullOrWhiteSpace(x.Dto.MatKhauMoi))
            .WithMessage("Mật khẩu mới phải có ít nhất 6 ký tự.");
    }
}

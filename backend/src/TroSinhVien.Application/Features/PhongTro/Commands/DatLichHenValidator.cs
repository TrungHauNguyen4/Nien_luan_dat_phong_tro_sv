using FluentValidation;
using TroSinhVien.Application.Common.Behaviours;

namespace TroSinhVien.Application.Features.PhongTro.Commands;

public sealed class DatLichHenValidator : AbstractValidator<DatLichHenCommand>
{
    public DatLichHenValidator()
    {
        RuleFor(x => x.PhongTroId)
            .NotEmpty().WithMessage("Mã phòng trọ là bắt buộc.");

        RuleFor(x => x.HoTen)
            .MaximumLength(150).WithMessage("Họ tên người liên hệ tối đa 150 ký tự.");

        RuleFor(x => x.SoDienThoai)
            .MaximumLength(20).WithMessage("Số điện thoại tối đa 20 ký tự.")
            .Must(CommonValidationRules.BeValidPhoneOrEmpty)
            .WithMessage("Số điện thoại không đúng định dạng Việt Nam (10–11 số).");

        RuleFor(x => x.Email)
            .EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email))
            .WithMessage("Định dạng email không hợp lệ.")
            .MaximumLength(150).WithMessage("Email tối đa 150 ký tự.");

        RuleFor(x => x.SoNguoiO)
            .InclusiveBetween(1, 20).When(x => x.SoNguoiO.HasValue)
            .WithMessage("Số người ở phải từ 1 đến 20.");

        RuleFor(x => x.NgayHen)
            .Must(d => d == null || d.Value.Date >= DateTime.UtcNow.Date)
            .WithMessage("Ngày hẹn xem phòng không được ở trong quá khứ.");
    }
}

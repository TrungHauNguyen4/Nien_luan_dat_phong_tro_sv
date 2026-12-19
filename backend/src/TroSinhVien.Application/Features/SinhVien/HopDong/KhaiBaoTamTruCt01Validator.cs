using FluentValidation;
using TroSinhVien.Application.Common.Behaviours;

namespace TroSinhVien.Application.Features.SinhVien.HopDong;

public sealed class KhaiBaoTamTruCt01Validator : AbstractValidator<KhaiBaoTamTruCt01Command>
{
    public KhaiBaoTamTruCt01Validator()
    {
        RuleFor(x => x.Dto.HoTenKhaiBao)
            .NotEmpty().WithMessage("Họ tên khai báo tạm trú không được để trống.")
            .MaximumLength(150).WithMessage("Họ tên khai báo tối đa 150 ký tự.");

        RuleFor(x => x.Dto.SoCCCD)
            .NotEmpty().WithMessage("Số CCCD không được để trống.")
            .Must(CommonValidationRules.BeValidCccdRequired)
            .WithMessage("Số CCCD phải gồm đúng 9 hoặc 12 chữ số.");

        RuleFor(x => x.Dto.NgaySinh)
            .Must(CommonValidationRules.BeValidCalendarDateOrEmpty)
            .WithMessage("Ngày sinh không hợp lệ (định dạng chuẩn dd/MM/yyyy hoặc yyyy-MM-dd).");

        RuleFor(x => x.Dto.GioiTinh)
            .MaximumLength(10).WithMessage("Giới tính tối đa 10 ký tự.");

        RuleFor(x => x.Dto.HoKhauThuongTru)
            .NotEmpty().WithMessage("Hộ khẩu thường trú không được để trống.")
            .MaximumLength(300).WithMessage("Hộ khẩu thường trú tối đa 300 ký tự.");

        RuleFor(x => x.Dto.SdtPhuHuynh)
            .MaximumLength(20).WithMessage("Số điện thoại phụ huynh tối đa 20 ký tự.")
            .Must(CommonValidationRules.BeValidPhoneOrEmpty)
            .WithMessage("Số điện thoại phụ huynh không đúng định dạng Việt Nam.");
    }
}

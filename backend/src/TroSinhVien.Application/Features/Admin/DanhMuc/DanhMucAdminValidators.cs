using FluentValidation;

namespace TroSinhVien.Application.Features.Admin.DanhMuc;

public sealed class TaoTruongHocValidator : AbstractValidator<TaoTruongHocCommand>
{
    public TaoTruongHocValidator()
    {
        RuleFor(x => x.Dto.TenTruong)
            .NotEmpty().WithMessage("Tên trường học là bắt buộc.")
            .MaximumLength(200).WithMessage("Tên trường học tối đa 200 ký tự.");

        RuleFor(x => x.Dto.TenVietTat)
            .NotEmpty().WithMessage("Tên viết tắt là bắt buộc.")
            .MaximumLength(50).WithMessage("Tên viết tắt tối đa 50 ký tự.");

        RuleFor(x => x.Dto.KinhDo)
            .InclusiveBetween(-180.0, 180.0).WithMessage("Kinh độ phải nằm trong [-180, 180].");

        RuleFor(x => x.Dto.ViDo)
            .InclusiveBetween(-90.0, 90.0).WithMessage("Vĩ độ phải nằm trong [-90, 90].");
    }
}

public sealed class CapNhatTruongHocValidator : AbstractValidator<CapNhatTruongHocCommand>
{
    public CapNhatTruongHocValidator()
    {
        RuleFor(x => x.Dto.TenTruong)
            .NotEmpty().WithMessage("Tên trường học là bắt buộc.")
            .MaximumLength(200).WithMessage("Tên trường học tối đa 200 ký tự.");

        RuleFor(x => x.Dto.TenVietTat)
            .NotEmpty().WithMessage("Tên viết tắt là bắt buộc.")
            .MaximumLength(50).WithMessage("Tên viết tắt tối đa 50 ký tự.");

        RuleFor(x => x.Dto.KinhDo)
            .InclusiveBetween(-180.0, 180.0).WithMessage("Kinh độ phải nằm trong [-180, 180].");

        RuleFor(x => x.Dto.ViDo)
            .InclusiveBetween(-90.0, 90.0).WithMessage("Vĩ độ phải nằm trong [-90, 90].");
    }
}

public sealed class TaoTienIchValidator : AbstractValidator<TaoTienIchCommand>
{
    public TaoTienIchValidator()
    {
        RuleFor(x => x.Dto.TenTienIch)
            .NotEmpty().WithMessage("Tên tiện ích là bắt buộc.")
            .MaximumLength(100).WithMessage("Tên tiện ích tối đa 100 ký tự.");

        RuleFor(x => x.Dto.MaTienIch)
            .MaximumLength(50).WithMessage("Mã tiện ích tối đa 50 ký tự.");
    }
}

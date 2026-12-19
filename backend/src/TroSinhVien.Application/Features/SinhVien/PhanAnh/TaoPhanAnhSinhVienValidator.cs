using FluentValidation;

namespace TroSinhVien.Application.Features.SinhVien.PhanAnh;

public sealed class TaoPhanAnhSinhVienValidator : AbstractValidator<TaoPhanAnhSinhVienCommand>
{
    public TaoPhanAnhSinhVienValidator()
    {
        RuleFor(x => x.Dto.TieuDe)
            .NotEmpty().WithMessage("Tiêu đề phản ánh không được để trống.")
            .MaximumLength(250).WithMessage("Tiêu đề phản ánh tối đa 250 ký tự.");

        RuleFor(x => x.Dto.MoTa)
            .NotEmpty().WithMessage("Nội dung mô tả sự cố không được để trống.")
            .MaximumLength(2000).WithMessage("Mô tả sự cố tối đa 2000 ký tự.");
    }
}

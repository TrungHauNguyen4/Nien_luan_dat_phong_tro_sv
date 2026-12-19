using FluentValidation;

namespace TroSinhVien.Application.Features.SinhVien.DanhGia;

public sealed class TaoDanhGiaSinhVienValidator : AbstractValidator<TaoDanhGiaSinhVienCommand>
{
    public TaoDanhGiaSinhVienValidator()
    {
        RuleFor(x => x.Dto.PhongTroId)
            .NotEmpty().WithMessage("Mã phòng trọ là bắt buộc.");

        RuleFor(x => x.Dto.SoSao)
            .InclusiveBetween(1, 5).WithMessage("Số sao đánh giá phải từ 1 đến 5.");

        RuleFor(x => x.Dto.TieuDe)
            .MaximumLength(250).WithMessage("Tiêu đề đánh giá tối đa 250 ký tự.");

        RuleFor(x => x.Dto.NoiDung)
            .NotEmpty().WithMessage("Nội dung đánh giá không được để trống.")
            .MaximumLength(1500).WithMessage("Nội dung đánh giá tối đa 1500 ký tự.");

        RuleFor(x => x.Dto.DiemVeSinh).InclusiveBetween(1.0, 5.0).WithMessage("Điểm vệ sinh phải từ 1 đến 5.");
        RuleFor(x => x.Dto.DiemAnNinh).InclusiveBetween(1.0, 5.0).WithMessage("Điểm an ninh phải từ 1 đến 5.");
        RuleFor(x => x.Dto.DiemGiaCa).InclusiveBetween(1.0, 5.0).WithMessage("Điểm giá cả phải từ 1 đến 5.");
        RuleFor(x => x.Dto.DiemThaiDoChuTro).InclusiveBetween(1.0, 5.0).WithMessage("Điểm thái độ chủ trọ phải từ 1 đến 5.");
    }
}

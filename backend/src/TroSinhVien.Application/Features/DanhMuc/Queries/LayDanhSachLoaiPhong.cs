using MediatR;

namespace TroSinhVien.Application.Features.DanhMuc.Queries;

public record LayDanhSachLoaiPhongQuery : IRequest<IReadOnlyList<string>>;

public sealed class LayDanhSachLoaiPhongHandler : IRequestHandler<LayDanhSachLoaiPhongQuery, IReadOnlyList<string>>
{
    private static readonly string[] LoaiPhongs =
    {
        "Phòng trọ khép kín",
        "Phòng trọ chung chủ",
        "Căn hộ mini",
        "Ký túc xá tư nhân",
        "Nhà nguyên căn"
    };

    public Task<IReadOnlyList<string>> Handle(LayDanhSachLoaiPhongQuery request, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<string>>(LoaiPhongs);
}


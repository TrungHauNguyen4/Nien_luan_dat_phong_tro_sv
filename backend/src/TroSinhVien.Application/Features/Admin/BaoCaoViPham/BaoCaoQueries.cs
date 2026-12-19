using MediatR;
using TroSinhVien.Domain.Interfaces;
using BaoCaoViPhamEntity = TroSinhVien.Domain.Entities.BaoCaoViPham;

namespace TroSinhVien.Application.Features.Admin.BaoCaoViPham;

public record LayDanhSachBaoCaoViPhamQuery(bool? DaXuLy) : IRequest<DanhSachBaoCaoViPhamResultDto>;

public class LayDanhSachBaoCaoViPhamQueryHandler : IRequestHandler<LayDanhSachBaoCaoViPhamQuery, DanhSachBaoCaoViPhamResultDto>
{
    private readonly IRepository<BaoCaoViPhamEntity> _baoCaoRepo;

    public LayDanhSachBaoCaoViPhamQueryHandler(IRepository<BaoCaoViPhamEntity> baoCaoRepo)
    {
        _baoCaoRepo = baoCaoRepo;
    }

    public async Task<DanhSachBaoCaoViPhamResultDto> Handle(LayDanhSachBaoCaoViPhamQuery request, CancellationToken cancellationToken)
    {
        var list = await _baoCaoRepo.ListAsync(new BaoCaoViPhamAdminListSpec(request.DaXuLy), cancellationToken);
        var dtos = list.Select(AdminCommon.MapToBaoCaoDto).ToList();

        return new DanhSachBaoCaoViPhamResultDto(
            "Lấy danh sách báo cáo vi phạm thành công!",
            dtos.Count,
            dtos
        );
    }
}


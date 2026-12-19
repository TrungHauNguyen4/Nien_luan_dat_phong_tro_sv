using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Domain.Interfaces;
using TinDangEntity = TroSinhVien.Domain.Entities.TinDang;

namespace TroSinhVien.Application.Features.Admin.TinDang;

public record LayDanhSachTinKiemDuyetQuery(
    string? TrangThai,
    string? TuKhoa,
    int PageNumber = 1,
    int PageSize = 10
) : IRequest<DanhSachTinDangKiemDuyetResultDto>;

public class LayDanhSachTinKiemDuyetQueryHandler : IRequestHandler<LayDanhSachTinKiemDuyetQuery, DanhSachTinDangKiemDuyetResultDto>
{
    private readonly IRepository<TinDangEntity> _tinDangRepo;

    public LayDanhSachTinKiemDuyetQueryHandler(IRepository<TinDangEntity> tinDangRepo)
    {
        _tinDangRepo = tinDangRepo;
    }

    public async Task<DanhSachTinDangKiemDuyetResultDto> Handle(LayDanhSachTinKiemDuyetQuery request, CancellationToken cancellationToken)
    {
        int pageNumber = request.PageNumber > 0 ? request.PageNumber : 1;
        int pageSize = request.PageSize > 0 ? request.PageSize : 10;
        int skip = (pageNumber - 1) * pageSize;

        var countSpec = new TinDangKiemDuyetCountSpec(request.TrangThai, request.TuKhoa);
        var total = await _tinDangRepo.CountAsync(countSpec, cancellationToken);

        var listSpec = new TinDangKiemDuyetSpec(request.TrangThai, request.TuKhoa, skip, pageSize);
        var list = await _tinDangRepo.ListAsync(listSpec, cancellationToken);

        var dtos = list.Select(AdminCommon.MapToTinDangDto).ToList();

        return new DanhSachTinDangKiemDuyetResultDto(
            "Lấy hàng đợi kiểm duyệt tin đăng thành công!",
            total,
            pageNumber,
            pageSize,
            dtos
        );
    }
}

public record LayChiTietTinKiemDuyetQuery(string Id) : IRequest<TinDangKiemDuyetDto>;

public class LayChiTietTinKiemDuyetQueryHandler : IRequestHandler<LayChiTietTinKiemDuyetQuery, TinDangKiemDuyetDto>
{
    private readonly IRepository<TinDangEntity> _tinDangRepo;

    public LayChiTietTinKiemDuyetQueryHandler(IRepository<TinDangEntity> tinDangRepo)
    {
        _tinDangRepo = tinDangRepo;
    }

    public async Task<TinDangKiemDuyetDto> Handle(LayChiTietTinKiemDuyetQuery request, CancellationToken cancellationToken)
    {
        var spec = new TinDangKiemDuyetChiTietSpec(request.Id);
        var tin = await _tinDangRepo.FirstOrDefaultAsync(spec, cancellationToken);
        if (tin == null)
            throw new NotFoundException("Không tìm thấy tin đăng yêu cầu.");

        return AdminCommon.MapToTinDangDto(tin);
    }
}


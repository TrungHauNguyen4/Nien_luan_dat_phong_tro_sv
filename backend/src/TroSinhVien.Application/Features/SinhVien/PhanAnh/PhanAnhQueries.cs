using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;

namespace TroSinhVien.Application.Features.SinhVien.PhanAnh;

public record LayDanhSachPhanAnhSinhVienQuery(string? TrangThai) : IRequest<DanhSachPhanAnhResultDto>;

public class LayDanhSachPhanAnhSinhVienQueryHandler : IRequestHandler<LayDanhSachPhanAnhSinhVienQuery, DanhSachPhanAnhResultDto>
{
    private readonly IRepository<PhanAnhSuCo> _phanAnhRepo;
    private readonly IRepository<BinhLuanPhanAnh> _binhLuanRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public LayDanhSachPhanAnhSinhVienQueryHandler(
        IRepository<PhanAnhSuCo> phanAnhRepo,
        IRepository<BinhLuanPhanAnh> binhLuanRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _phanAnhRepo = phanAnhRepo;
        _binhLuanRepo = binhLuanRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<DanhSachPhanAnhResultDto> Handle(LayDanhSachPhanAnhSinhVienQuery request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);

        await SinhVienCommon.KiemTraVaXoaTinNhanHetHan24hAsync(_phanAnhRepo, _binhLuanRepo, _uow, cancellationToken);

        TrangThaiPhanAnh? statusEnum = null;
        if (!string.IsNullOrWhiteSpace(request.TrangThai) && request.TrangThai != "TatCa")
        {
            if (Enum.TryParse<TrangThaiPhanAnh>(request.TrangThai, true, out var parsed))
            {
                statusEnum = parsed;
            }
        }

        var spec = new PhanAnhSinhVienListSpec(sinhVienId, statusEnum);
        var list = await _phanAnhRepo.ListAsync(spec, cancellationToken);
        var dtos = list.Select(SinhVienCommon.MapToPhanAnhDto).ToList();

        return new DanhSachPhanAnhResultDto(
            "Lấy danh sách phiếu phản ánh thành công!",
            dtos.Count,
            dtos
        );
    }
}

public record LayChiTietPhanAnhSinhVienQuery(string Id) : IRequest<PhanAnhSuCoDto>;

public class LayChiTietPhanAnhSinhVienQueryHandler : IRequestHandler<LayChiTietPhanAnhSinhVienQuery, PhanAnhSuCoDto>
{
    private readonly IRepository<PhanAnhSuCo> _phanAnhRepo;
    private readonly ICurrentUserService _currentUser;

    public LayChiTietPhanAnhSinhVienQueryHandler(
        IRepository<PhanAnhSuCo> phanAnhRepo,
        ICurrentUserService currentUser)
    {
        _phanAnhRepo = phanAnhRepo;
        _currentUser = currentUser;
    }

    public async Task<PhanAnhSuCoDto> Handle(LayChiTietPhanAnhSinhVienQuery request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);

        var spec = new PhanAnhSinhVienChiTietSpec(request.Id, sinhVienId);
        var ticket = await _phanAnhRepo.FirstOrDefaultAsync(spec, cancellationToken);
        if (ticket == null)
            throw new NotFoundException("Không tìm thấy phiếu phản ánh yêu cầu.");

        return SinhVienCommon.MapToPhanAnhDto(ticket);
    }
}


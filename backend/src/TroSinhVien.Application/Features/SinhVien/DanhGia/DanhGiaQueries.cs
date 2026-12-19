using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Interfaces;

namespace TroSinhVien.Application.Features.SinhVien.DanhGia;

public record LayDanhGiaCuaSinhVienQuery : IRequest<IReadOnlyList<DanhGiaPhongTroDto>>;

public class LayDanhGiaCuaSinhVienQueryHandler : IRequestHandler<LayDanhGiaCuaSinhVienQuery, IReadOnlyList<DanhGiaPhongTroDto>>
{
    private readonly IRepository<DanhGiaPhongTro> _danhGiaRepo;
    private readonly ICurrentUserService _currentUser;

    public LayDanhGiaCuaSinhVienQueryHandler(
        IRepository<DanhGiaPhongTro> danhGiaRepo,
        ICurrentUserService currentUser)
    {
        _danhGiaRepo = danhGiaRepo;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<DanhGiaPhongTroDto>> Handle(LayDanhGiaCuaSinhVienQuery request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);

        var list = await _danhGiaRepo.ListAsync(new DanhGiaSinhVienListSpec(sinhVienId), cancellationToken);

        return list.Select(d => new DanhGiaPhongTroDto
        {
            Id = d.Id,
            PhongTroId = d.PhongTroId,
            TieuDePhong = d.PhongTro != null ? d.PhongTro.TieuDe : "Phòng trọ",
            SinhVienId = d.SinhVienId,
            HoTenSinhVien = d.SinhVien != null ? d.SinhVien.HoTen : "Sinh viên",
            AnhDaiDienSinhVien = d.SinhVien != null ? d.SinhVien.AnhDaiDien : null,
            SoSao = d.SoSao,
            TieuDe = d.TieuDe,
            NoiDung = d.NoiDung,
            DiemVeSinh = d.DiemVeSinh,
            DiemAnNinh = d.DiemAnNinh,
            DiemGiaCa = d.DiemGiaCa,
            DiemThaiDoChuTro = d.DiemThaiDoChuTro,
            HinhAnhDinhKemJson = d.HinhAnhDinhKemJson,
            ChuTroPhanHoi = d.ChuTroPhanHoi,
            NgayPhanHoi = d.NgayPhanHoi,
            LuotThichHuuIch = d.LuotThichHuuIch,
            CreatedAt = d.CreatedAt
        }).ToList();
    }
}


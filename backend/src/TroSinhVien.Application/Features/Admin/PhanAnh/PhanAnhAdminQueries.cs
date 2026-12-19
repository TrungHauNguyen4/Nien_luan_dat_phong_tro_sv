using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Interfaces;

namespace TroSinhVien.Application.Features.Admin.PhanAnh;

public record LayDanhSachPhanAnhAdminQuery : IRequest<DanhSachPhanAnhAdminResultDto>;

public class LayDanhSachPhanAnhAdminQueryHandler : IRequestHandler<LayDanhSachPhanAnhAdminQuery, DanhSachPhanAnhAdminResultDto>
{
    private readonly IRepository<PhanAnhSuCo> _phanAnhRepo;

    public LayDanhSachPhanAnhAdminQueryHandler(IRepository<PhanAnhSuCo> phanAnhRepo)
    {
        _phanAnhRepo = phanAnhRepo;
    }

    public async Task<DanhSachPhanAnhAdminResultDto> Handle(LayDanhSachPhanAnhAdminQuery request, CancellationToken cancellationToken)
    {
        var list = await _phanAnhRepo.ListAsync(new PhanAnhQuanTriListSpec(), cancellationToken);

        var dtos = list.Select(p => new PhanAnhSuCoDto
        {
            Id = p.Id,
            MaPhieu = p.MaPhieu,
            PhongTroId = p.PhongTroId,
            TieuDePhong = p.PhongTro?.TieuDe ?? "Phòng trọ",
            DiaChiPhong = p.PhongTro?.DiaChiChiTiet,
            SinhVienId = p.SinhVienId,
            HoTenSinhVien = p.SinhVien?.HoTen ?? "Sinh viên",
            NoiTiepNhan = p.NoiTiepNhan,
            PhanLoai = p.PhanLoai,
            MucDo = p.MucDo.ToString(),
            TieuDe = p.TieuDe,
            MoTa = p.MoTa,
            AnhDinhKemUrl = p.AnhDinhKemUrl,
            TrangThai = p.TrangThai.ToString(),
            DanhGiaHaiLongSao = p.DanhGiaHaiLongSao,
            PhanHoiGiaiQuyet = p.PhanHoiGiaiQuyet,
            CreatedAt = p.CreatedAt,
            DanhSachBinhLuan = p.DanhSachBinhLuan != null
                ? p.DanhSachBinhLuan
                    .OrderBy(b => b.CreatedAt)
                    .Select(b => new BinhLuanPhanAnhDto
                    {
                        Id = b.Id,
                        NguoiGuiId = b.NguoiGuiId,
                        HoTenNguoiGui = b.NguoiGui?.HoTen ?? "Người dùng",
                        VaiTroNguoiGui = b.NguoiGui?.VaiTro.ToString() ?? "QuanTri",
                        AnhDaiDien = b.NguoiGui?.AnhDaiDien,
                        NoiDung = b.NoiDung,
                        CreatedAt = b.CreatedAt
                    }).ToList()
                : new List<BinhLuanPhanAnhDto>()
        }).ToList();

        return new DanhSachPhanAnhAdminResultDto(
            "Lấy danh sách phản ánh gửi Quản trị viên thành công!",
            dtos.Count,
            dtos
        );
    }
}


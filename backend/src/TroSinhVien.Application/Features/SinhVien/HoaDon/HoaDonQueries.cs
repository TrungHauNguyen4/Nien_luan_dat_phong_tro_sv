using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Interfaces;

namespace TroSinhVien.Application.Features.SinhVien.HoaDon;

public record LayDanhSachHoaDonSinhVienQuery : IRequest<IReadOnlyList<HoaDonTienTroDto>>;

public class LayDanhSachHoaDonSinhVienQueryHandler : IRequestHandler<LayDanhSachHoaDonSinhVienQuery, IReadOnlyList<HoaDonTienTroDto>>
{
    private readonly IRepository<HoaDonTienTro> _hoaDonRepo;
    private readonly ICurrentUserService _currentUser;

    public LayDanhSachHoaDonSinhVienQueryHandler(
        IRepository<HoaDonTienTro> hoaDonRepo,
        ICurrentUserService currentUser)
    {
        _hoaDonRepo = hoaDonRepo;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<HoaDonTienTroDto>> Handle(LayDanhSachHoaDonSinhVienQuery request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);

        var list = await _hoaDonRepo.ListAsync(new HoaDonSinhVienListSpec(sinhVienId), cancellationToken);

        return list.Select(h => new HoaDonTienTroDto
        {
            Id = h.Id,
            MaHoaDon = h.MaHoaDon,
            HopDongThueId = h.HopDongThueId,
            PhongTroId = h.PhongTroId,
            TieuDePhong = h.PhongTro != null ? h.PhongTro.TieuDe : "Phòng trọ",
            DiaChiPhong = h.PhongTro != null ? h.PhongTro.DiaChiChiTiet : "",
            SinhVienId = h.SinhVienId,
            HoTenSinhVien = h.SinhVien != null ? h.SinhVien.HoTen : "Sinh viên",
            Thang = h.Thang,
            Nam = h.Nam,
            TienPhong = h.TienPhong,
            SoDienCu = h.SoDienCu,
            SoDienMoi = h.SoDienMoi,
            SoDienTieuThu = h.SoDienTieuThu,
            DonGiaDien = h.DonGiaDien,
            TienDien = h.TienDien,
            SoNuocCu = h.SoNuocCu,
            SoNuocMoi = h.SoNuocMoi,
            SoNuocTieuThu = h.SoNuocTieuThu,
            DonGiaNuoc = h.DonGiaNuoc,
            TienNuoc = h.TienNuoc,
            PhiInternet = h.PhiInternet,
            PhiDichVuRac = h.PhiDichVuRac,
            ChiPhiPhatSinhKhac = h.ChiPhiPhatSinhKhac,
            GhiChuChiPhiPhatSinh = h.GhiChuChiPhiPhatSinh,
            TongTien = h.TongTien,
            HanDongTien = h.HanDongTien,
            TrangThai = h.TrangThai.ToString(),
            NgayThanhToan = h.NgayThanhToan,
            PhuongThucThanhToan = h.PhuongThucThanhToan,
            GhiChuThanhToan = h.GhiChuThanhToan,
            CreatedAt = h.CreatedAt
        }).ToList();
    }
}

public record LayChiTietHoaDonSinhVienQuery(string Id) : IRequest<HoaDonTienTroDto>;

public class LayChiTietHoaDonSinhVienQueryHandler : IRequestHandler<LayChiTietHoaDonSinhVienQuery, HoaDonTienTroDto>
{
    private readonly IRepository<HoaDonTienTro> _hoaDonRepo;
    private readonly ICurrentUserService _currentUser;

    public LayChiTietHoaDonSinhVienQueryHandler(
        IRepository<HoaDonTienTro> hoaDonRepo,
        ICurrentUserService currentUser)
    {
        _hoaDonRepo = hoaDonRepo;
        _currentUser = currentUser;
    }

    public async Task<HoaDonTienTroDto> Handle(LayChiTietHoaDonSinhVienQuery request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);

        var h = await _hoaDonRepo.FirstOrDefaultAsync(new HoaDonSinhVienChiTietSpec(request.Id, sinhVienId), cancellationToken);
        if (h == null)
            throw new NotFoundException("Không tìm thấy hóa đơn này.");

        return new HoaDonTienTroDto
        {
            Id = h.Id,
            MaHoaDon = h.MaHoaDon,
            HopDongThueId = h.HopDongThueId,
            PhongTroId = h.PhongTroId,
            TieuDePhong = h.PhongTro?.TieuDe ?? "Phòng trọ",
            DiaChiPhong = h.PhongTro?.DiaChiChiTiet,
            SinhVienId = h.SinhVienId,
            HoTenSinhVien = h.SinhVien?.HoTen ?? "Sinh viên",
            Thang = h.Thang,
            Nam = h.Nam,
            TienPhong = h.TienPhong,
            SoDienCu = h.SoDienCu,
            SoDienMoi = h.SoDienMoi,
            SoDienTieuThu = h.SoDienTieuThu,
            DonGiaDien = h.DonGiaDien,
            TienDien = h.TienDien,
            SoNuocCu = h.SoNuocCu,
            SoNuocMoi = h.SoNuocMoi,
            SoNuocTieuThu = h.SoNuocTieuThu,
            DonGiaNuoc = h.DonGiaNuoc,
            TienNuoc = h.TienNuoc,
            PhiInternet = h.PhiInternet,
            PhiDichVuRac = h.PhiDichVuRac,
            ChiPhiPhatSinhKhac = h.ChiPhiPhatSinhKhac,
            GhiChuChiPhiPhatSinh = h.GhiChuChiPhiPhatSinh,
            TongTien = h.TongTien,
            HanDongTien = h.HanDongTien,
            TrangThai = h.TrangThai.ToString(),
            NgayThanhToan = h.NgayThanhToan,
            PhuongThucThanhToan = h.PhuongThucThanhToan,
            GhiChuThanhToan = h.GhiChuThanhToan,
            CreatedAt = h.CreatedAt
        };
    }
}


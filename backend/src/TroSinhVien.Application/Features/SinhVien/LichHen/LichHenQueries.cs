using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Interfaces;

namespace TroSinhVien.Application.Features.SinhVien.LichHen;

public record LayDanhSachLichHenSinhVienQuery : IRequest<DanhSachLichHenResultDto>;

public class LayDanhSachLichHenSinhVienQueryHandler : IRequestHandler<LayDanhSachLichHenSinhVienQuery, DanhSachLichHenResultDto>
{
    private readonly IRepository<YeuCauLienHe> _yeuCauRepo;
    private readonly ICurrentUserService _currentUser;

    public LayDanhSachLichHenSinhVienQueryHandler(
        IRepository<YeuCauLienHe> yeuCauRepo,
        ICurrentUserService currentUser)
    {
        _yeuCauRepo = yeuCauRepo;
        _currentUser = currentUser;
    }

    public async Task<DanhSachLichHenResultDto> Handle(LayDanhSachLichHenSinhVienQuery request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);

        var inquiries = await _yeuCauRepo.ListAsync(new LichHenSinhVienListSpec(sinhVienId), cancellationToken);

        var dtos = inquiries.Select(y => new LichHenSinhVienDto
        {
            Id = y.Id,
            PhongTroId = y.PhongTroId,
            TieuDePhong = y.PhongTro?.TieuDe ?? "Phòng trọ",
            GiaThue = y.PhongTro?.GiaThue ?? 0,
            DiaChiChiTiet = y.PhongTro?.DiaChiChiTiet,
            HoTenChuTro = y.PhongTro?.ChuTro?.HoTen,
            SoDienThoaiChuTro = y.PhongTro?.ChuTro?.SoDienThoai,
            HinhAnhPhong = y.PhongTro?.DanhSachHinhAnh?.FirstOrDefault(h => h.LaAnhChinh)?.DuongDanAnh 
                ?? y.PhongTro?.DanhSachHinhAnh?.FirstOrDefault()?.DuongDanAnh,
            KhungGioLienHe = y.KhungGioLienHe,
            NgayDuKienDonVao = y.NgayDuKienDonVao,
            SoNguoiO = y.SoNguoiO,
            LoiNhan = y.LoiNhan,
            TrangThai = y.TrangThai.ToString(),
            ThoiGianHenChinhThuc = y.ThoiGianHenChinhThuc,
            ChuTroDaXacNhanLich = y.ChuTroDaXacNhanLich,
            SinhVienDaXacNhanLich = y.SinhVienDaXacNhanLich,
            ThoiGianSinhVienXacNhan = y.ThoiGianSinhVienXacNhan,
            NgayGui = y.CreatedAt
        }).ToList();

        return new DanhSachLichHenResultDto(
            "Lấy danh sách lịch hẹn thành công!",
            dtos.Count,
            dtos
        );
    }
}


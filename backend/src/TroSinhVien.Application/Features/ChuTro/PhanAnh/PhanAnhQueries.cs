using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Application.Features.ChuTro.HopDong;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Interfaces;

namespace TroSinhVien.Application.Features.ChuTro.PhanAnh;

public record LayDanhSachPhanAnhChuTroQuery(string? PhongTroId = null, string? TrangThai = null) : IRequest<DanhSachPhanAnhChuTroResultDto>;

public class LayDanhSachPhanAnhChuTroQueryHandler : IRequestHandler<LayDanhSachPhanAnhChuTroQuery, DanhSachPhanAnhChuTroResultDto>
{
    private readonly IRepository<PhanAnhSuCo> _phanAnhRepo;
    private readonly IRepository<BinhLuanPhanAnh> _binhLuanRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public LayDanhSachPhanAnhChuTroQueryHandler(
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

    public async Task<DanhSachPhanAnhChuTroResultDto> Handle(LayDanhSachPhanAnhChuTroQuery request, CancellationToken cancellationToken)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);

        // 1. Tự động dọn dẹp tin nhắn và phản ánh hết hạn 24h
        var nowUtc = DateTime.UtcNow;
        var expiredTickets = await _phanAnhRepo.ListAsync(new PhanAnhHetHan24hSpec(nowUtc), cancellationToken);
        if (expiredTickets.Count > 0)
        {
            foreach (var t in expiredTickets)
            {
                if (t.DanhSachBinhLuan != null && t.DanhSachBinhLuan.Count > 0)
                {
                    _binhLuanRepo.DeleteRange(t.DanhSachBinhLuan);
                }
                t.IsDeleted = true;
                t.UpdatedAt = nowUtc;
                _phanAnhRepo.Update(t);
            }
            await _uow.SaveChangesAsync(cancellationToken);
        }

        var spec = new PhanAnhChuTroListSpec(chuTroId, request.PhongTroId, request.TrangThai);
        var list = await _phanAnhRepo.ListAsync(spec, cancellationToken);
        var dtos = list.Select(PhanAnhCommonHelper.MapToPhanAnhChuTroDto).ToList();

        return new DanhSachPhanAnhChuTroResultDto(
            dtos.Count,
            dtos.Count(x => x.TrangThai != "DaGiaiQuyet"),
            dtos
        );
    }
}

public record LayChiTietPhanAnhChuTroQuery(string Id) : IRequest<PhanAnhSuCoDto>;

public class LayChiTietPhanAnhChuTroQueryHandler : IRequestHandler<LayChiTietPhanAnhChuTroQuery, PhanAnhSuCoDto>
{
    private readonly IRepository<PhanAnhSuCo> _phanAnhRepo;
    private readonly ICurrentUserService _currentUser;

    public LayChiTietPhanAnhChuTroQueryHandler(
        IRepository<PhanAnhSuCo> phanAnhRepo,
        ICurrentUserService currentUser)
    {
        _phanAnhRepo = phanAnhRepo;
        _currentUser = currentUser;
    }

    public async Task<PhanAnhSuCoDto> Handle(LayChiTietPhanAnhChuTroQuery request, CancellationToken cancellationToken)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var spec = new PhanAnhChuTroChiTietSpec(request.Id, chuTroId);
        var ticket = await _phanAnhRepo.FirstOrDefaultAsync(spec, cancellationToken);

        if (ticket == null)
            throw new NotFoundException("Không tìm thấy cuộc trò chuyện hoặc phiếu phản ánh.");

        return PhanAnhCommonHelper.MapToPhanAnhChuTroDto(ticket);
    }
}

internal static class PhanAnhCommonHelper
{
    public static PhanAnhSuCoDto MapToPhanAnhChuTroDto(PhanAnhSuCo p)
    {
        return new PhanAnhSuCoDto
        {
            Id = p.Id,
            MaPhieu = p.MaPhieu,
            PhongTroId = p.PhongTroId,
            TieuDePhong = p.PhongTro?.TieuDe ?? p.PhongTroId,
            DiaChiPhong = p.PhongTro?.DiaChiChiTiet,
            SinhVienId = p.SinhVienId,
            HoTenSinhVien = p.SinhVien?.HoTen ?? "Người thuê",
            SoDienThoaiSinhVien = p.SinhVien?.SoDienThoai,
            ChuTroId = p.PhongTro?.ChuTroId,
            HoTenChuTro = p.PhongTro?.ChuTro?.HoTen ?? "Chủ trọ",
            SoDienThoaiChuTro = p.PhongTro?.ChuTro?.SoDienThoai,
            NoiTiepNhan = p.NoiTiepNhan,
            PhanLoai = p.PhanLoai,
            MucDo = p.MucDo.ToString(),
            TieuDe = p.TieuDe,
            MoTa = p.MoTa,
            AnhDinhKemUrl = p.AnhDinhKemUrl,
            TrangThai = p.TrangThai.ToString(),
            DanhGiaHaiLongSao = p.DanhGiaHaiLongSao,
            PhanHoiGiaiQuyet = p.PhanHoiGiaiQuyet,
            ThoiGianTuDongXoa = p.ThoiGianTuDongXoa.HasValue ? DateTime.SpecifyKind(p.ThoiGianTuDongXoa.Value, DateTimeKind.Utc) : null,
            SoGiayConLai = p.ThoiGianTuDongXoa.HasValue ? Math.Max(0, (DateTime.SpecifyKind(p.ThoiGianTuDongXoa.Value, DateTimeKind.Utc) - DateTime.UtcNow).TotalSeconds) : null,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt,
            DanhSachBinhLuan = p.DanhSachBinhLuan != null
                ? p.DanhSachBinhLuan
                    .OrderBy(b => b.CreatedAt)
                    .Select(b => new BinhLuanPhanAnhDto
                    {
                        Id = b.Id,
                        NguoiGuiId = b.NguoiGuiId,
                        HoTenNguoiGui = b.NguoiGui?.HoTen ?? "Người dùng",
                        VaiTroNguoiGui = b.NguoiGui?.VaiTro.ToString() ?? "SinhVien",
                        AnhDaiDien = b.NguoiGui?.AnhDaiDien,
                        NoiDung = b.NoiDung,
                        AnhDinhKemUrl = b.AnhDinhKemUrl,
                        CreatedAt = b.CreatedAt
                    }).ToList()
                : new List<BinhLuanPhanAnhDto>()
        };
    }
}


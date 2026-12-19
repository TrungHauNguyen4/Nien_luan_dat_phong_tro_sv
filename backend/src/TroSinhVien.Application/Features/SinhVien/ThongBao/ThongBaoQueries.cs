using MediatR;
using Microsoft.EntityFrameworkCore;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Interfaces;

namespace TroSinhVien.Application.Features.SinhVien.ThongBao;

public record LayThongBaoXomTroSinhVienQuery(
    string? LoaiThongBao = null,
    string? MucDoUuTien = null,
    string? PhamVi = null,
    string? TuKhoa = null
) : IRequest<IReadOnlyList<ThongBaoXomTroChiTietDto>>;

public class LayThongBaoXomTroSinhVienQueryHandler : IRequestHandler<LayThongBaoXomTroSinhVienQuery, IReadOnlyList<ThongBaoXomTroChiTietDto>>
{
    private readonly IRepository<ThongBaoXomTro> _thongBaoRepo;
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public LayThongBaoXomTroSinhVienQueryHandler(
        IRepository<ThongBaoXomTro> thongBaoRepo,
        IRepository<HopDongThue> hopDongRepo,
        IApplicationDbContext db,
        ICurrentUserService currentUser)
    {
        _thongBaoRepo = thongBaoRepo;
        _hopDongRepo = hopDongRepo;
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<ThongBaoXomTroChiTietDto>> Handle(LayThongBaoXomTroSinhVienQuery request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);

        var contract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongDangHieuLucThongBaoSpec(sinhVienId), cancellationToken);
        if (contract == null)
        {
            return new List<ThongBaoXomTroChiTietDto>();
        }

        var nowUtc = DateTime.UtcNow;
        var spec = new ThongBaoXomTroSinhVienSpec(
            contract.ChuTroId,
            contract.PhongTroId,
            nowUtc,
            request.LoaiThongBao,
            request.MucDoUuTien,
            request.PhamVi,
            request.TuKhoa
        );

        var rawList = await _thongBaoRepo.ListAsync(spec, cancellationToken);
        var noticeIds = rawList.Select(t => t.Id).ToList();
        var readSet = noticeIds.Count == 0
            ? new HashSet<string>()
            : (await _db.ThongBaoXomTroDaDocs
                .AsNoTracking()
                .Where(r => r.SinhVienId == sinhVienId && noticeIds.Contains(r.ThongBaoId))
                .Select(r => r.ThongBaoId)
                .ToListAsync(cancellationToken))
                .ToHashSet();

        return rawList.Select(t => new ThongBaoXomTroChiTietDto
        {
            Id = t.Id,
            ChuTroId = t.ChuTroId,
            HoTenChuTro = t.ChuTro?.HoTen ?? "Chủ trọ",
            PhongTroId = t.PhongTroId,
            MaPhong = t.PhongTro?.MaPhong,
            TieuDePhong = t.PhongTro?.TieuDe ?? "Toàn xóm trọ",
            TieuDe = t.TieuDe,
            NoiDung = t.NoiDung,
            HinhAnh = t.HinhAnh,
            LoaiThongBao = t.LoaiThongBao,
            MucDoUuTien = t.MucDoUuTien,
            GhimDauTrang = t.GhimDauTrang,
            DaDoc = readSet.Contains(t.Id),
            NgayHetHan = t.NgayHetHan.HasValue ? DateTime.SpecifyKind(t.NgayHetHan.Value, DateTimeKind.Utc) : null,
            CreatedAt = DateTime.SpecifyKind(t.CreatedAt, DateTimeKind.Utc)
        }).ToList();
    }
}

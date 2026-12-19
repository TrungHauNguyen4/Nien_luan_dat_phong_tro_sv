using MediatR;
using Microsoft.EntityFrameworkCore;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;

namespace TroSinhVien.Application.Features.ThongBao;

// ---------- DTOs ----------
public record ThongBaoCaNhanDto(
    string Id,
    string Loai,
    string TieuDe,
    string NoiDung,
    string? DuongDan,
    string? ThamChieuId,
    bool DaDoc,
    DateTime? NgayDoc,
    DateTime CreatedAt);

public record DanhSachThongBaoCaNhanResult(
    IReadOnlyList<ThongBaoCaNhanDto> DuLieu,
    int SoChuaDoc,
    int TongSo);

public record CaiDatThongBaoDto(
    bool NhanThongBaoEmail,
    bool NhanThongBaoSms,
    bool NhanThongBaoDay,
    bool ChiNhanTinKhanCap);

public class CapNhatCaiDatThongBaoRequest
{
    public bool NhanThongBaoEmail { get; set; } = true;
    public bool NhanThongBaoSms { get; set; } = true;
    public bool NhanThongBaoDay { get; set; } = true;
    public bool ChiNhanTinKhanCap { get; set; } = false;
}

// ---------- 1. Danh sách thông báo cá nhân ----------
public record LayDanhSachThongBaoCaNhanQuery(bool ChuaDoc = false, int Page = 1, int PageSize = 10) : IRequest<DanhSachThongBaoCaNhanResult>;

public sealed class LayDanhSachThongBaoCaNhanHandler : IRequestHandler<LayDanhSachThongBaoCaNhanQuery, DanhSachThongBaoCaNhanResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public LayDanhSachThongBaoCaNhanHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<DanhSachThongBaoCaNhanResult> Handle(LayDanhSachThongBaoCaNhanQuery request, CancellationToken ct)
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedException("Phiên đăng nhập không hợp lệ.");

        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 50);

        var baseQuery = _db.ThongBaoNguoiDungs
            .AsNoTracking()
            .Where(t => t.NguoiNhanId == userId && !t.IsDeleted);

        var soChuaDoc = await baseQuery.CountAsync(t => !t.DaDoc, ct);
        var filtered = request.ChuaDoc ? baseQuery.Where(t => !t.DaDoc) : baseQuery;
        var tongSo = await filtered.CountAsync(ct);

        var items = await filtered
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new ThongBaoCaNhanDto(
                t.Id,
                t.Loai,
                t.TieuDe,
                t.NoiDung,
                t.DuongDan,
                t.ThamChieuId,
                t.DaDoc,
                t.NgayDoc.HasValue ? DateTime.SpecifyKind(t.NgayDoc.Value, DateTimeKind.Utc) : null,
                DateTime.SpecifyKind(t.CreatedAt, DateTimeKind.Utc)))
            .ToListAsync(ct);

        return new DanhSachThongBaoCaNhanResult(items, soChuaDoc, tongSo);
    }
}

// ---------- 2. Đếm thông báo chưa đọc ----------
public record DemThongBaoChuaDocQuery : IRequest<int>;

public sealed class DemThongBaoChuaDocHandler : IRequestHandler<DemThongBaoChuaDocQuery, int>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public DemThongBaoChuaDocHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<int> Handle(DemThongBaoChuaDocQuery request, CancellationToken ct)
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedException("Phiên đăng nhập không hợp lệ.");

        return await _db.ThongBaoNguoiDungs
            .AsNoTracking()
            .CountAsync(t => t.NguoiNhanId == userId && !t.IsDeleted && !t.DaDoc, ct);
    }
}

// ---------- 3. Đánh dấu đã đọc 1 thông báo ----------
public record DanhDauDaDocThongBaoCommand(string Id) : IRequest;

public sealed class DanhDauDaDocThongBaoHandler : IRequestHandler<DanhDauDaDocThongBaoCommand>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public DanhDauDaDocThongBaoHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task Handle(DanhDauDaDocThongBaoCommand request, CancellationToken ct)
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedException("Phiên đăng nhập không hợp lệ.");

        var item = await _db.ThongBaoNguoiDungs
            .FirstOrDefaultAsync(t => t.Id == request.Id && t.NguoiNhanId == userId && !t.IsDeleted, ct)
            ?? throw new NotFoundException("Không tìm thấy thông báo.");

        if (!item.DaDoc)
        {
            item.DaDoc = true;
            item.NgayDoc = DateTime.UtcNow;
            item.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
        }
    }
}

// ---------- 4. Đánh dấu đọc tất cả ----------
public record DanhDauDocTatCaThongBaoCommand : IRequest<int>;

public sealed class DanhDauDocTatCaThongBaoHandler : IRequestHandler<DanhDauDocTatCaThongBaoCommand, int>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public DanhDauDocTatCaThongBaoHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<int> Handle(DanhDauDocTatCaThongBaoCommand request, CancellationToken ct)
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedException("Phiên đăng nhập không hợp lệ.");

        var nowUtc = DateTime.UtcNow;
        var unread = await _db.ThongBaoNguoiDungs
            .Where(t => t.NguoiNhanId == userId && !t.IsDeleted && !t.DaDoc)
            .ToListAsync(ct);

        foreach (var item in unread)
        {
            item.DaDoc = true;
            item.NgayDoc = nowUtc;
            item.UpdatedAt = nowUtc;
        }

        if (unread.Count > 0)
            await _db.SaveChangesAsync(ct);

        return unread.Count;
    }
}

// ---------- 5. Đánh dấu đã đọc thông báo xóm trọ (Sinh viên) ----------
public record DanhDauDaDocThongBaoXomTroCommand(string ThongBaoId) : IRequest;

public sealed class DanhDauDaDocThongBaoXomTroHandler : IRequestHandler<DanhDauDaDocThongBaoXomTroCommand>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public DanhDauDaDocThongBaoXomTroHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task Handle(DanhDauDaDocThongBaoXomTroCommand request, CancellationToken ct)
    {
        var sinhVienId = _currentUser.UserId;
        if (string.IsNullOrWhiteSpace(sinhVienId))
            throw new UnauthorizedException("Phiên đăng nhập không hợp lệ.");

        var contract = await _db.HopDongThues
            .AsNoTracking()
            .Where(h => h.SinhVienId == sinhVienId && h.TrangThai == TrangThaiHopDong.DaKy && !h.IsDeleted)
            .OrderByDescending(h => h.CreatedAt)
            .Select(h => new { h.ChuTroId, h.PhongTroId })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("Bạn chưa có hợp đồng thuê phòng hiệu lực.");

        var noticeExists = await _db.ThongBaoXomTros
            .AsNoTracking()
            .AnyAsync(t => t.Id == request.ThongBaoId
                        && t.ChuTroId == contract.ChuTroId
                        && (t.PhongTroId == null || t.PhongTroId == contract.PhongTroId)
                        && !t.IsDeleted, ct);

        if (!noticeExists)
            throw new NotFoundException("Không tìm thấy thông báo xóm trọ.");

        var alreadyRead = await _db.ThongBaoXomTroDaDocs
            .AsNoTracking()
            .AnyAsync(r => r.ThongBaoId == request.ThongBaoId && r.SinhVienId == sinhVienId, ct);

        if (!alreadyRead)
        {
            await _db.ThongBaoXomTroDaDocs.AddAsync(new ThongBaoXomTroDaDoc
            {
                Id = "tbd-" + Guid.NewGuid().ToString("N")[..8],
                ThongBaoId = request.ThongBaoId,
                SinhVienId = sinhVienId,
                NgayDoc = DateTime.UtcNow
            }, ct);
            await _db.SaveChangesAsync(ct);
        }
    }
}

// ---------- 6. Cài đặt thông báo cá nhân ----------
public record LayCaiDatThongBaoQuery : IRequest<CaiDatThongBaoDto>;

public sealed class LayCaiDatThongBaoHandler : IRequestHandler<LayCaiDatThongBaoQuery, CaiDatThongBaoDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public LayCaiDatThongBaoHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<CaiDatThongBaoDto> Handle(LayCaiDatThongBaoQuery request, CancellationToken ct)
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedException("Phiên đăng nhập không hợp lệ.");

        var cfg = await _db.CaiDatThongBaos
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.NguoiDungId == userId, ct);

        return cfg == null
            ? new CaiDatThongBaoDto(true, true, true, false)
            : new CaiDatThongBaoDto(cfg.NhanThongBaoEmail, cfg.NhanThongBaoSms, cfg.NhanThongBaoDay, cfg.ChiNhanTinKhanCap);
    }
}

public record CapNhatCaiDatThongBaoCommand(CapNhatCaiDatThongBaoRequest Request) : IRequest<CaiDatThongBaoDto>;

public sealed class CapNhatCaiDatThongBaoHandler : IRequestHandler<CapNhatCaiDatThongBaoCommand, CaiDatThongBaoDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CapNhatCaiDatThongBaoHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<CaiDatThongBaoDto> Handle(CapNhatCaiDatThongBaoCommand command, CancellationToken ct)
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedException("Phiên đăng nhập không hợp lệ.");

        var req = command.Request;
        var cfg = await _db.CaiDatThongBaos.FirstOrDefaultAsync(c => c.NguoiDungId == userId, ct);
        var nowUtc = DateTime.UtcNow;

        if (cfg == null)
        {
            cfg = new CaiDatThongBao
            {
                Id = "cdtb-" + Guid.NewGuid().ToString("N")[..8],
                NguoiDungId = userId,
                NhanThongBaoEmail = req.NhanThongBaoEmail,
                NhanThongBaoSms = req.NhanThongBaoSms,
                NhanThongBaoDay = req.NhanThongBaoDay,
                ChiNhanTinKhanCap = req.ChiNhanTinKhanCap,
                CreatedAt = nowUtc,
                UpdatedAt = nowUtc,
                CreatedBy = userId
            };
            await _db.CaiDatThongBaos.AddAsync(cfg, ct);
        }
        else
        {
            cfg.NhanThongBaoEmail = req.NhanThongBaoEmail;
            cfg.NhanThongBaoSms = req.NhanThongBaoSms;
            cfg.NhanThongBaoDay = req.NhanThongBaoDay;
            cfg.ChiNhanTinKhanCap = req.ChiNhanTinKhanCap;
            cfg.UpdatedAt = nowUtc;
            cfg.UpdatedBy = userId;
        }

        await _db.SaveChangesAsync(ct);
        return new CaiDatThongBaoDto(cfg.NhanThongBaoEmail, cfg.NhanThongBaoSms, cfg.NhanThongBaoDay, cfg.ChiNhanTinKhanCap);
    }
}

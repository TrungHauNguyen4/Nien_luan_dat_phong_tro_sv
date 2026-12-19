using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;
using TroSinhVien.Domain.Specifications;
using PhongTroEntity = TroSinhVien.Domain.Entities.PhongTro;

namespace TroSinhVien.Application.Features.ChuTro.ThongBao;

// ---------- DTOs / Results ----------
public record DanhSachThongBaoChuTroResult(ThongKeThongBaoXomTroDto ThongKe, IReadOnlyList<ThongBaoXomTroItemDto> DuLieu);
public record TaoThongBaoResult(string Id, string TieuDe);
public record GhimThongBaoResult(bool GhimDauTrang, string ThongBao);

// ---------- Specifications ----------
internal sealed class ThongBaoChuTroSpec : BaseSpecification<ThongBaoXomTro>
{
    public ThongBaoChuTroSpec(string chuTroId)
    {
        Where(t => t.ChuTroId == chuTroId && !t.IsDeleted);
    }
}

internal sealed class ThongBaoChuTroLocSpec : BaseSpecification<ThongBaoXomTro>
{
    public ThongBaoChuTroLocSpec(string chuTroId, string? tuKhoa, string? loaiThongBao, string? mucDoUuTien, string? phongTroId, string? trangThai)
    {
        EnableSplitQuery();
        Where(t => t.ChuTroId == chuTroId && !t.IsDeleted);

        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var tk = tuKhoa.Trim();
            Where(t => t.TieuDe.Contains(tk) || t.NoiDung.Contains(tk));
        }

        if (!string.IsNullOrWhiteSpace(loaiThongBao) && loaiThongBao != "TatCa")
        {
            Where(t => t.LoaiThongBao == loaiThongBao);
        }

        if (!string.IsNullOrWhiteSpace(mucDoUuTien) && mucDoUuTien != "TatCa")
        {
            Where(t => t.MucDoUuTien == mucDoUuTien);
        }

        if (!string.IsNullOrWhiteSpace(phongTroId) && phongTroId != "TatCa")
        {
            if (phongTroId == "Chung")
                Where(t => t.PhongTroId == null);
            else
                Where(t => t.PhongTroId == phongTroId);
        }

        var nowUtc = DateTime.UtcNow;
        if (trangThai == "con-han")
        {
            Where(t => t.NgayHetHan == null || t.NgayHetHan >= nowUtc);
        }
        else if (trangThai == "het-han")
        {
            Where(t => t.NgayHetHan != null && t.NgayHetHan < nowUtc);
        }

        Include("ChuTro");
        Include("PhongTro");
        OrderByDescending(t => t.GhimDauTrang);
        OrderByDescending(t => t.CreatedAt);
    }
}

internal sealed class ThongBaoChuTroTheoIdSpec : BaseSpecification<ThongBaoXomTro>
{
    public ThongBaoChuTroTheoIdSpec(string id, string chuTroId, bool tracking = false)
    {
        if (tracking) EnableTracking();
        Where(t => t.Id == id && t.ChuTroId == chuTroId && !t.IsDeleted);
        Include("ChuTro");
        Include("PhongTro");
    }
}

internal sealed class PhongCuaChuTroSpec : BaseSpecification<PhongTroEntity>
{
    public PhongCuaChuTroSpec(string phongTroId, string chuTroId)
    {
        Where(p => p.Id == phongTroId && p.ChuTroId == chuTroId && !p.IsDeleted);
    }
}

internal sealed class ThongBaoChuTroDangGhimSpec : BaseSpecification<ThongBaoXomTro>
{
    public ThongBaoChuTroDangGhimSpec(string chuTroId)
    {
        Where(t => t.ChuTroId == chuTroId && !t.IsDeleted && t.GhimDauTrang);
    }
}

internal sealed class ThongBaoChuTroKhanCapConHanSpec : BaseSpecification<ThongBaoXomTro>
{
    public ThongBaoChuTroKhanCapConHanSpec(string chuTroId, DateTime nowUtc)
    {
        Where(t => t.ChuTroId == chuTroId
                   && !t.IsDeleted
                   && (t.MucDoUuTien == "KhanCap" || t.MucDoUuTien == "QuanTrong")
                   && (t.NgayHetHan == null || t.NgayHetHan >= nowUtc));
    }
}

internal sealed class ThongBaoChuTroHetHanSpec : BaseSpecification<ThongBaoXomTro>
{
    public ThongBaoChuTroHetHanSpec(string chuTroId, DateTime nowUtc)
    {
        Where(t => t.ChuTroId == chuTroId && !t.IsDeleted && t.NgayHetHan != null && t.NgayHetHan < nowUtc);
    }
}

// ---------- 1. Danh sách thông báo ----------
public record LayDanhSachThongBaoChuTroQuery(
    string? TuKhoa,
    string? LoaiThongBao,
    string? MucDoUuTien,
    string? PhongTroId,
    string? TrangThai) : IRequest<DanhSachThongBaoChuTroResult>;

public sealed class LayDanhSachThongBaoChuTroHandler : IRequestHandler<LayDanhSachThongBaoChuTroQuery, DanhSachThongBaoChuTroResult>
{
    private readonly IRepository<ThongBaoXomTro> _thongBaoRepo;
    private readonly ICurrentUserService _currentUser;

    public LayDanhSachThongBaoChuTroHandler(IRepository<ThongBaoXomTro> thongBaoRepo, ICurrentUserService currentUser)
    {
        _thongBaoRepo = thongBaoRepo;
        _currentUser = currentUser;
    }

    public async Task<DanhSachThongBaoChuTroResult> Handle(LayDanhSachThongBaoChuTroQuery request, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var nowUtc = DateTime.UtcNow;

        var thongKe = new ThongKeThongBaoXomTroDto
        {
            TongSo = await _thongBaoRepo.CountAsync(new ThongBaoChuTroSpec(chuTroId), ct),
            DangGhim = await _thongBaoRepo.CountAsync(new ThongBaoChuTroDangGhimSpec(chuTroId), ct),
            KhanCapQuanTrong = await _thongBaoRepo.CountAsync(new ThongBaoChuTroKhanCapConHanSpec(chuTroId, nowUtc), ct),
            DaHetHan = await _thongBaoRepo.CountAsync(new ThongBaoChuTroHetHanSpec(chuTroId, nowUtc), ct)
        };

        var filtered = await _thongBaoRepo.ListAsync(
            new ThongBaoChuTroLocSpec(chuTroId, request.TuKhoa, request.LoaiThongBao, request.MucDoUuTien, request.PhongTroId, request.TrangThai), ct);

        var list = filtered.Select(t => new ThongBaoXomTroItemDto
        {
            Id = t.Id,
            ChuTroId = t.ChuTroId,
            TenChuTro = t.ChuTro != null ? t.ChuTro.HoTen : "Chủ trọ",
            PhongTroId = t.PhongTroId,
            MaPhong = t.PhongTro?.MaPhong,
            TieuDePhong = t.PhongTro != null ? t.PhongTro.TieuDe : "Toàn xóm trọ",
            TieuDe = t.TieuDe,
            NoiDung = t.NoiDung,
            HinhAnh = t.HinhAnh,
            LoaiThongBao = t.LoaiThongBao,
            MucDoUuTien = t.MucDoUuTien,
            GhimDauTrang = t.GhimDauTrang,
            NgayHetHan = t.NgayHetHan.HasValue ? DateTime.SpecifyKind(t.NgayHetHan.Value, DateTimeKind.Utc) : null,
            CreatedAt = DateTime.SpecifyKind(t.CreatedAt, DateTimeKind.Utc)
        }).ToList();

        return new DanhSachThongBaoChuTroResult(thongKe, list);
    }
}

// ---------- 2. Chi tiết thông báo ----------
public record LayChiTietThongBaoChuTroQuery(string Id) : IRequest<ThongBaoXomTroItemDto>;

public sealed class LayChiTietThongBaoChuTroHandler : IRequestHandler<LayChiTietThongBaoChuTroQuery, ThongBaoXomTroItemDto>
{
    private readonly IRepository<ThongBaoXomTro> _thongBaoRepo;
    private readonly ICurrentUserService _currentUser;

    public LayChiTietThongBaoChuTroHandler(IRepository<ThongBaoXomTro> thongBaoRepo, ICurrentUserService currentUser)
    {
        _thongBaoRepo = thongBaoRepo;
        _currentUser = currentUser;
    }

    public async Task<ThongBaoXomTroItemDto> Handle(LayChiTietThongBaoChuTroQuery request, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var item = await _thongBaoRepo.FirstOrDefaultAsync(new ThongBaoChuTroTheoIdSpec(request.Id, chuTroId), ct)
            ?? throw new NotFoundException("Không tìm thấy thông báo hoặc đã bị xóa.");

        return new ThongBaoXomTroItemDto
        {
            Id = item.Id,
            ChuTroId = item.ChuTroId,
            TenChuTro = item.ChuTro != null ? item.ChuTro.HoTen : "Chủ trọ",
            PhongTroId = item.PhongTroId,
            MaPhong = item.PhongTro?.MaPhong,
            TieuDePhong = item.PhongTro != null ? item.PhongTro.TieuDe : "Toàn xóm trọ",
            TieuDe = item.TieuDe,
            NoiDung = item.NoiDung,
            HinhAnh = item.HinhAnh,
            LoaiThongBao = item.LoaiThongBao,
            MucDoUuTien = item.MucDoUuTien,
            GhimDauTrang = item.GhimDauTrang,
            NgayHetHan = item.NgayHetHan.HasValue ? DateTime.SpecifyKind(item.NgayHetHan.Value, DateTimeKind.Utc) : null,
            CreatedAt = DateTime.SpecifyKind(item.CreatedAt, DateTimeKind.Utc)
        };
    }
}

internal static class ThongBaoValidationRules
{
    public static readonly string[] AllowedLoaiThongBao = { "Chung", "DienNuoc", "AnNinh", "VeSinh", "ThuTien" };
    public static readonly string[] AllowedMucDoUuTien = { "BinhThuong", "QuanTrong", "KhanCap" };

    public static bool IsValidNoticeImagePath(string? path)
        => string.IsNullOrWhiteSpace(path) || path.Trim().StartsWith("/uploads/notices/", StringComparison.OrdinalIgnoreCase);

    public static async Task<string?> ResolvePhongTroIdAsync(
        IRepository<PhongTroEntity> phongRepo,
        string? requestedPhongTroId,
        string chuTroId,
        CancellationToken ct)
    {
        if (requestedPhongTroId is null) return null;

        var trimmed = requestedPhongTroId.Trim();
        if (string.IsNullOrEmpty(trimmed))
            throw new BadRequestException("Phạm vi phòng trọ không hợp lệ.");

        if (trimmed == "Chung" || trimmed == "all")
            return null;

        var phong = await phongRepo.FirstOrDefaultAsync(new PhongCuaChuTroSpec(trimmed, chuTroId), ct);
        if (phong == null)
            throw new BadRequestException("Phòng trọ được chọn không tồn tại hoặc không thuộc quyền quản lý của bạn.");

        return phong.Id;
    }
}

// ---------- 3. Đăng thông báo mới ----------
public record TaoThongBaoChuTroCommand(TaoThongBaoXomTroRequest Request) : IRequest<TaoThongBaoResult>;

public sealed class TaoThongBaoChuTroValidator : AbstractValidator<TaoThongBaoChuTroCommand>
{
    public TaoThongBaoChuTroValidator()
    {
        RuleFor(x => x.Request.TieuDe)
            .NotEmpty().WithMessage("Tiêu đề thông báo không được để trống.")
            .MaximumLength(250).WithMessage("Tiêu đề thông báo tối đa 250 ký tự.");
        RuleFor(x => x.Request.NoiDung)
            .NotEmpty().WithMessage("Nội dung thông báo không được để trống.")
            .MaximumLength(4000).WithMessage("Nội dung thông báo tối đa 4000 ký tự.");
        RuleFor(x => x.Request.HinhAnh)
            .MaximumLength(1000).WithMessage("Đường dẫn hình ảnh tối đa 1000 ký tự.")
            .Must(ThongBaoValidationRules.IsValidNoticeImagePath)
            .WithMessage("Đường dẫn hình ảnh thông báo không hợp lệ.");
        RuleFor(x => x.Request.LoaiThongBao)
            .Must(v => string.IsNullOrWhiteSpace(v) || ThongBaoValidationRules.AllowedLoaiThongBao.Contains(v))
            .WithMessage("Loại thông báo không hợp lệ.");
        RuleFor(x => x.Request.MucDoUuTien)
            .Must(v => string.IsNullOrWhiteSpace(v) || ThongBaoValidationRules.AllowedMucDoUuTien.Contains(v))
            .WithMessage("Mức độ ưu tiên không hợp lệ.");
        RuleFor(x => x.Request.NgayHetHan)
            .Must(d => d == null || d.Value.ToUniversalTime() > DateTime.UtcNow)
            .WithMessage("Thời hạn hiển thị phải ở tương lai.");
    }
}

public sealed class TaoThongBaoChuTroHandler : IRequestHandler<TaoThongBaoChuTroCommand, TaoThongBaoResult>
{
    private readonly IRepository<ThongBaoXomTro> _thongBaoRepo;
    private readonly IRepository<PhongTroEntity> _phongRepo;
    private readonly IApplicationDbContext _db;
    private readonly INotificationService _notificationService;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public TaoThongBaoChuTroHandler(
        IRepository<ThongBaoXomTro> thongBaoRepo,
        IRepository<PhongTroEntity> phongRepo,
        IApplicationDbContext db,
        INotificationService notificationService,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _thongBaoRepo = thongBaoRepo;
        _phongRepo = phongRepo;
        _db = db;
        _notificationService = notificationService;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<TaoThongBaoResult> Handle(TaoThongBaoChuTroCommand command, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var request = command.Request;

        var phongTroId = await ThongBaoValidationRules.ResolvePhongTroIdAsync(_phongRepo, request.PhongTroId, chuTroId, ct);

        var nowUtc = DateTime.UtcNow;
        var entity = new ThongBaoXomTro
        {
            Id = "tb-" + Guid.NewGuid().ToString("N")[..8],
            ChuTroId = chuTroId,
            PhongTroId = phongTroId,
            TieuDe = request.TieuDe.Trim(),
            NoiDung = request.NoiDung.Trim(),
            HinhAnh = !string.IsNullOrWhiteSpace(request.HinhAnh) ? request.HinhAnh.Trim() : null,
            LoaiThongBao = string.IsNullOrWhiteSpace(request.LoaiThongBao) ? "Chung" : request.LoaiThongBao,
            MucDoUuTien = string.IsNullOrWhiteSpace(request.MucDoUuTien) ? "BinhThuong" : request.MucDoUuTien,
            GhimDauTrang = request.GhimDauTrang,
            NgayHetHan = request.NgayHetHan.HasValue ? DateTime.SpecifyKind(request.NgayHetHan.Value.ToUniversalTime(), DateTimeKind.Utc) : null,
            CreatedAt = nowUtc,
            UpdatedAt = nowUtc,
            CreatedBy = chuTroId,
            IsDeleted = false
        };

        await _thongBaoRepo.AddAsync(entity, ct);
        await _uow.SaveChangesAsync(ct);

        if (entity.MucDoUuTien == "KhanCap" || entity.MucDoUuTien == "QuanTrong")
        {
            var studentIds = await _db.HopDongThues
                .AsNoTracking()
                .Where(h => h.ChuTroId == chuTroId
                            && h.TrangThai == TrangThaiHopDong.DaKy
                            && !h.IsDeleted
                            && (phongTroId == null || h.PhongTroId == phongTroId))
                .Select(h => h.SinhVienId)
                .Distinct()
                .ToListAsync(ct);

            if (studentIds.Count > 0)
            {
                var prefix = entity.MucDoUuTien == "KhanCap" ? "[Khẩn cấp] " : "[Quan trọng] ";
                await _notificationService.TaoThongBaoNhieuNguoiAsync(
                    studentIds,
                    "XomTro",
                    prefix + entity.TieuDe,
                    entity.NoiDung,
                    "student-notices.html",
                    entity.Id,
                    ct);
            }
        }

        return new TaoThongBaoResult(entity.Id, entity.TieuDe);
    }
}

// ---------- 4. Cập nhật thông báo ----------
public record CapNhatThongBaoChuTroCommand(string Id, CapNhatThongBaoXomTroRequest Request) : IRequest;

public sealed class CapNhatThongBaoChuTroValidator : AbstractValidator<CapNhatThongBaoChuTroCommand>
{
    public CapNhatThongBaoChuTroValidator()
    {
        RuleFor(x => x.Request.TieuDe)
            .NotEmpty().WithMessage("Tiêu đề thông báo không được để trống.")
            .MaximumLength(250).WithMessage("Tiêu đề thông báo tối đa 250 ký tự.");
        RuleFor(x => x.Request.NoiDung)
            .NotEmpty().WithMessage("Nội dung thông báo không được để trống.")
            .MaximumLength(4000).WithMessage("Nội dung thông báo tối đa 4000 ký tự.");
        RuleFor(x => x.Request.HinhAnh)
            .MaximumLength(1000).WithMessage("Đường dẫn hình ảnh tối đa 1000 ký tự.")
            .Must(ThongBaoValidationRules.IsValidNoticeImagePath)
            .WithMessage("Đường dẫn hình ảnh thông báo không hợp lệ.");
        RuleFor(x => x.Request.LoaiThongBao)
            .Must(v => string.IsNullOrWhiteSpace(v) || ThongBaoValidationRules.AllowedLoaiThongBao.Contains(v))
            .WithMessage("Loại thông báo không hợp lệ.");
        RuleFor(x => x.Request.MucDoUuTien)
            .Must(v => string.IsNullOrWhiteSpace(v) || ThongBaoValidationRules.AllowedMucDoUuTien.Contains(v))
            .WithMessage("Mức độ ưu tiên không hợp lệ.");
        RuleFor(x => x.Request.NgayHetHan)
            .Must(d => d == null || d.Value.ToUniversalTime() > DateTime.UtcNow)
            .WithMessage("Thời hạn hiển thị phải ở tương lai.");
    }
}

public sealed class CapNhatThongBaoChuTroHandler : IRequestHandler<CapNhatThongBaoChuTroCommand>
{
    private readonly IRepository<ThongBaoXomTro> _thongBaoRepo;
    private readonly IRepository<PhongTroEntity> _phongRepo;
    private readonly IFileStorageService _fileStorage;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public CapNhatThongBaoChuTroHandler(
        IRepository<ThongBaoXomTro> thongBaoRepo,
        IRepository<PhongTroEntity> phongRepo,
        IFileStorageService fileStorage,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _thongBaoRepo = thongBaoRepo;
        _phongRepo = phongRepo;
        _fileStorage = fileStorage;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task Handle(CapNhatThongBaoChuTroCommand command, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var request = command.Request;

        var item = await _thongBaoRepo.FirstOrDefaultAsync(new ThongBaoChuTroTheoIdSpec(command.Id, chuTroId, tracking: true), ct)
            ?? throw new NotFoundException("Không tìm thấy thông báo để cập nhật.");

        var phongTroId = await ThongBaoValidationRules.ResolvePhongTroIdAsync(_phongRepo, request.PhongTroId, chuTroId, ct);
        var oldImage = item.HinhAnh;
        var newImage = !string.IsNullOrWhiteSpace(request.HinhAnh) ? request.HinhAnh.Trim() : null;

        item.TieuDe = request.TieuDe.Trim();
        item.NoiDung = request.NoiDung.Trim();
        item.HinhAnh = newImage;
        item.LoaiThongBao = string.IsNullOrWhiteSpace(request.LoaiThongBao) ? "Chung" : request.LoaiThongBao;
        item.MucDoUuTien = string.IsNullOrWhiteSpace(request.MucDoUuTien) ? "BinhThuong" : request.MucDoUuTien;
        item.GhimDauTrang = request.GhimDauTrang;
        item.PhongTroId = phongTroId;
        item.NgayHetHan = request.NgayHetHan.HasValue ? DateTime.SpecifyKind(request.NgayHetHan.Value.ToUniversalTime(), DateTimeKind.Utc) : null;
        item.UpdatedAt = DateTime.UtcNow;
        item.UpdatedBy = chuTroId;

        await _uow.SaveChangesAsync(ct);

        if (!string.IsNullOrWhiteSpace(oldImage) &&
            !string.Equals(oldImage, newImage, StringComparison.OrdinalIgnoreCase) &&
            oldImage.StartsWith("/uploads/notices/", StringComparison.OrdinalIgnoreCase))
        {
            await _fileStorage.DeleteAsync(oldImage, ct);
        }
    }
}

// ---------- 5. Ghim / Bỏ ghim thông báo ----------
public record GhimThongBaoChuTroCommand(string Id) : IRequest<GhimThongBaoResult>;

public sealed class GhimThongBaoChuTroHandler : IRequestHandler<GhimThongBaoChuTroCommand, GhimThongBaoResult>
{
    private readonly IRepository<ThongBaoXomTro> _thongBaoRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public GhimThongBaoChuTroHandler(IRepository<ThongBaoXomTro> thongBaoRepo, IUnitOfWork uow, ICurrentUserService currentUser)
    {
        _thongBaoRepo = thongBaoRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<GhimThongBaoResult> Handle(GhimThongBaoChuTroCommand command, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var item = await _thongBaoRepo.FirstOrDefaultAsync(new ThongBaoChuTroTheoIdSpec(command.Id, chuTroId, tracking: true), ct)
            ?? throw new NotFoundException("Không tìm thấy thông báo.");

        item.GhimDauTrang = !item.GhimDauTrang;
        item.UpdatedAt = DateTime.UtcNow;
        item.UpdatedBy = chuTroId;

        await _uow.SaveChangesAsync(ct);

        var msg = item.GhimDauTrang ? "Đã ghim thông báo lên đầu bảng tin!" : "Đã bỏ ghim thông báo.";
        return new GhimThongBaoResult(item.GhimDauTrang, msg);
    }
}

// ---------- 6. Xóa thông báo (Soft delete) ----------
public record XoaThongBaoChuTroCommand(string Id) : IRequest;

public sealed class XoaThongBaoChuTroHandler : IRequestHandler<XoaThongBaoChuTroCommand>
{
    private readonly IRepository<ThongBaoXomTro> _thongBaoRepo;
    private readonly IFileStorageService _fileStorage;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public XoaThongBaoChuTroHandler(
        IRepository<ThongBaoXomTro> thongBaoRepo,
        IFileStorageService fileStorage,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _thongBaoRepo = thongBaoRepo;
        _fileStorage = fileStorage;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task Handle(XoaThongBaoChuTroCommand command, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var item = await _thongBaoRepo.FirstOrDefaultAsync(new ThongBaoChuTroTheoIdSpec(command.Id, chuTroId, tracking: true), ct)
            ?? throw new NotFoundException("Không tìm thấy thông báo để xóa.");

        var oldImage = item.HinhAnh;
        item.IsDeleted = true;
        item.UpdatedAt = DateTime.UtcNow;
        item.UpdatedBy = chuTroId;

        await _uow.SaveChangesAsync(ct);

        if (!string.IsNullOrWhiteSpace(oldImage) && oldImage.StartsWith("/uploads/notices/", StringComparison.OrdinalIgnoreCase))
        {
            await _fileStorage.DeleteAsync(oldImage, ct);
        }
    }
}

// ---------- 7. Upload ảnh thông báo ----------
public record UploadAnhThongBaoCommand(Stream? Content, string? FileName, long Length, string? ContentType = null) : IRequest<string>;

public sealed class UploadAnhThongBaoHandler : IRequestHandler<UploadAnhThongBaoCommand, string>
{
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private static readonly string[] AllowedContentTypes = { "image/jpeg", "image/jpg", "image/png", "image/webp" };
    private readonly IFileStorageService _fileStorage;
    private readonly ICurrentUserService _currentUser;

    public UploadAnhThongBaoHandler(IFileStorageService fileStorage, ICurrentUserService currentUser)
    {
        _fileStorage = fileStorage;
        _currentUser = currentUser;
    }

    public async Task<string> Handle(UploadAnhThongBaoCommand request, CancellationToken ct)
    {
        _ = ChuTroCommon.LayChuTroId(_currentUser);

        if (request.Content == null || request.Length == 0)
            throw new BadRequestException("Vui lòng chọn 1 tệp ảnh để tải lên.");

        if (request.Length > 5 * 1024 * 1024)
            throw new BadRequestException("Kích thước ảnh tối đa cho phép là 5MB.");

        var ext = Path.GetExtension(request.FileName ?? "").ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
            throw new BadRequestException("Chỉ chấp nhận các định dạng ảnh: .jpg, .jpeg, .png, .webp.");

        if (!string.IsNullOrWhiteSpace(request.ContentType) &&
            !AllowedContentTypes.Contains(request.ContentType.Trim().ToLowerInvariant()))
        {
            throw new BadRequestException("Loại tệp MIME không hợp lệ. Chỉ chấp nhận ảnh JPEG, PNG hoặc WebP.");
        }

        await using var buffer = new MemoryStream();
        await request.Content.CopyToAsync(buffer, ct);
        var bytes = buffer.ToArray();
        if (!IsValidImageMagicBytes(bytes, ext))
            throw new BadRequestException("Nội dung tệp không phải là ảnh hợp lệ (.jpg, .png, .webp).");

        buffer.Position = 0;
        var fileName = $"tb_{DateTime.UtcNow:yyyyMMdd}_{Guid.NewGuid().ToString("N")[..8]}{ext}";
        return await _fileStorage.SaveAsync(buffer, "notices", fileName, ct);
    }

    private static bool IsValidImageMagicBytes(byte[] data, string ext)
    {
        if (data.Length < 12) return false;

        return ext switch
        {
            ".jpg" or ".jpeg" => data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF,
            ".png" => data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47
                      && data[4] == 0x0D && data[5] == 0x0A && data[6] == 0x1A && data[7] == 0x0A,
            ".webp" => data[0] == 'R' && data[1] == 'I' && data[2] == 'F' && data[3] == 'F'
                       && data[8] == 'W' && data[9] == 'E' && data[10] == 'B' && data[11] == 'P',
            _ => false
        };
    }
}


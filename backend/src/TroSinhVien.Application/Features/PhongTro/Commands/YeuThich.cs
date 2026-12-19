using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Interfaces;
using TroSinhVien.Domain.Specifications;
using PhongTroEntity = TroSinhVien.Domain.Entities.PhongTro;

namespace TroSinhVien.Application.Features.PhongTro.YeuThich;

// ---------- Specifications ----------
internal sealed class YeuThichCuaSinhVienSpec : BaseSpecification<PhongTroYeuThich>
{
    public YeuThichCuaSinhVienSpec(string userId, bool kemPhong)
    {
        if (kemPhong)
        {
            EnableSplitQuery();
            Include("PhongTro.ChiPhi");
            Include("PhongTro.KhuVuc");
            Include("PhongTro.TruongHoc");
            Include("PhongTro.DanhSachHinhAnh");
            Include("PhongTro.DanhSachTinDang");
            Include("PhongTro.DanhSachTienIch.TienIch");
            Include("PhongTro.DanhSachHopDongThue");
            Include("PhongTro.ChuTro");
            Where(y => y.SinhVienId == userId && y.PhongTro != null && !y.PhongTro.IsDeleted);
        }
        else
        {
            Where(y => y.SinhVienId == userId);
        }
        OrderByDescending(y => y.NgayLuu);
    }
}

internal sealed class YeuThichTheoPhongSpec : BaseSpecification<PhongTroYeuThich>
{
    public YeuThichTheoPhongSpec(string userId, string phongTroId, bool tracking)
    {
        Where(y => y.SinhVienId == userId && y.PhongTroId == phongTroId);
        if (tracking) EnableTracking();
    }
}

internal sealed class PhongTheoIdSpec : BaseSpecification<PhongTroEntity>
{
    public PhongTheoIdSpec(string id) => Where(p => p.Id == id && !p.IsDeleted);
}

// ---------- Danh sách yêu thích (khách → rỗng) ----------
public record LayDanhSachYeuThichQuery : IRequest<IReadOnlyList<YeuThichItemDto>>;

public sealed class LayDanhSachYeuThichHandler : IRequestHandler<LayDanhSachYeuThichQuery, IReadOnlyList<YeuThichItemDto>>
{
    private readonly IRepository<PhongTroYeuThich> _yeuThichs;
    private readonly ICurrentUserService _currentUser;

    public LayDanhSachYeuThichHandler(IRepository<PhongTroYeuThich> yeuThichs, ICurrentUserService currentUser)
    {
        _yeuThichs = yeuThichs;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<YeuThichItemDto>> Handle(LayDanhSachYeuThichQuery request, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(_currentUser.UserId))
            return Array.Empty<YeuThichItemDto>();

        var list = await _yeuThichs.ListAsync(new YeuThichCuaSinhVienSpec(_currentUser.UserId, kemPhong: true), ct);
        return list.Select(y => new YeuThichItemDto(y.Id, y.PhongTroId, y.NgayLuu, PhongTroMapper.ToSummaryDto(y.PhongTro!, null))).ToList();
    }
}

// ---------- Danh sách Id yêu thích ----------
public record LayDanhSachIdYeuThichQuery : IRequest<IReadOnlyList<string>>;

public sealed class LayDanhSachIdYeuThichHandler : IRequestHandler<LayDanhSachIdYeuThichQuery, IReadOnlyList<string>>
{
    private readonly IRepository<PhongTroYeuThich> _yeuThichs;
    private readonly ICurrentUserService _currentUser;

    public LayDanhSachIdYeuThichHandler(IRepository<PhongTroYeuThich> yeuThichs, ICurrentUserService currentUser)
    {
        _yeuThichs = yeuThichs;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<string>> Handle(LayDanhSachIdYeuThichQuery request, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(_currentUser.UserId))
            throw new UnauthorizedException("Chưa đăng nhập.");

        var list = await _yeuThichs.ListAsync(new YeuThichCuaSinhVienSpec(_currentUser.UserId, kemPhong: false), ct);
        return list.Select(y => y.PhongTroId).ToList();
    }
}

// ---------- Thêm yêu thích ----------
public record ThemYeuThichCommand(string PhongTroId) : IRequest<string>;

public sealed class ThemYeuThichHandler : IRequestHandler<ThemYeuThichCommand, string>
{
    private readonly IRepository<PhongTroYeuThich> _yeuThichs;
    private readonly IRepository<PhongTroEntity> _phongTros;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public ThemYeuThichHandler(
        IRepository<PhongTroYeuThich> yeuThichs, IRepository<PhongTroEntity> phongTros,
        IUnitOfWork uow, ICurrentUserService currentUser)
    {
        _yeuThichs = yeuThichs;
        _phongTros = phongTros;
        _uow = uow;
        _currentUser = currentUser;
    }

    /// <returns>Thông báo kết quả (đã lưu mới hoặc đã tồn tại).</returns>
    public async Task<string> Handle(ThemYeuThichCommand request, CancellationToken ct)
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            throw new UnauthorizedException("Vui lòng đăng nhập để lưu phòng yêu thích.");

        if (!await _phongTros.AnyAsync(new PhongTheoIdSpec(request.PhongTroId), ct))
            throw new NotFoundException($"Không tìm thấy phòng trọ có mã {request.PhongTroId}");

        if (await _yeuThichs.AnyAsync(new YeuThichTheoPhongSpec(userId, request.PhongTroId, tracking: false), ct))
            return "Phòng trọ đã có trong danh sách yêu thích của bạn.";

        await _yeuThichs.AddAsync(new PhongTroYeuThich
        {
            Id = "YT-" + Guid.NewGuid().ToString("N")[..8].ToUpper(),
            SinhVienId = userId,
            PhongTroId = request.PhongTroId,
            NgayLuu = DateTime.UtcNow
        }, ct);
        await _uow.SaveChangesAsync(ct);

        return "Đã lưu phòng vào danh sách yêu thích!";
    }
}

// ---------- Xóa yêu thích ----------
public record XoaYeuThichCommand(string PhongTroId) : IRequest;

public sealed class XoaYeuThichHandler : IRequestHandler<XoaYeuThichCommand>
{
    private readonly IRepository<PhongTroYeuThich> _yeuThichs;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public XoaYeuThichHandler(IRepository<PhongTroYeuThich> yeuThichs, IUnitOfWork uow, ICurrentUserService currentUser)
    {
        _yeuThichs = yeuThichs;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task Handle(XoaYeuThichCommand request, CancellationToken ct)
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            throw new UnauthorizedException("Chưa đăng nhập.");

        var yeuThich = await _yeuThichs.FirstOrDefaultAsync(new YeuThichTheoPhongSpec(userId, request.PhongTroId, tracking: true), ct)
            ?? throw new NotFoundException("Phòng này chưa có trong danh sách yêu thích.");

        _yeuThichs.Delete(yeuThich);
        await _uow.SaveChangesAsync(ct);
    }
}


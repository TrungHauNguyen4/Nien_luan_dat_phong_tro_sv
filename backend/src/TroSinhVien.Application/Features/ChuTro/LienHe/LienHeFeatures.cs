using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;
using TroSinhVien.Domain.Specifications;

namespace TroSinhVien.Application.Features.ChuTro.LienHe;

// ---------- Specifications ----------
internal sealed class DanhSachYeuCauLienHeChuTroSpec : BaseSpecification<YeuCauLienHe>
{
    public DanhSachYeuCauLienHeChuTroSpec(string chuTroId, TrangThaiLienHe? trangThai)
    {
        EnableSplitQuery();
        Where(y => !y.IsDeleted && y.PhongTro != null && !y.PhongTro.IsDeleted && y.PhongTro.ChuTroId == chuTroId);

        if (trangThai.HasValue)
        {
            var tt = trangThai.Value;
            Where(y => y.TrangThai == tt);
        }

        Include("PhongTro.DanhSachHinhAnh");
        OrderByDescending(y => y.CreatedAt);
    }
}

internal sealed class YeuCauLienHeChuTroTheoIdSpec : BaseSpecification<YeuCauLienHe>
{
    public YeuCauLienHeChuTroTheoIdSpec(string id, string chuTroId)
    {
        EnableTracking();
        Where(y => y.Id == id && !y.IsDeleted && y.PhongTro != null && y.PhongTro.ChuTroId == chuTroId);
        Include("PhongTro");
    }
}

internal sealed class CuocHenDaDongChuTroSpec : BaseSpecification<YeuCauLienHe>
{
    public CuocHenDaDongChuTroSpec(string chuTroId)
    {
        EnableTracking();
        Where(x => !x.IsDeleted && x.PhongTro != null && x.PhongTro.ChuTroId == chuTroId && x.TrangThai == TrangThaiLienHe.DaDong);
        Include("PhongTro");
    }
}

// ---------- 1. Lấy danh sách yêu cầu liên hệ ----------
public record LayDanhSachYeuCauLienHeChuTroQuery(TrangThaiLienHe? TrangThai) : IRequest<IReadOnlyList<YeuCauLienHeChuTroDto>>;

public sealed class LayDanhSachYeuCauLienHeChuTroHandler : IRequestHandler<LayDanhSachYeuCauLienHeChuTroQuery, IReadOnlyList<YeuCauLienHeChuTroDto>>
{
    private readonly IRepository<YeuCauLienHe> _yeuCauRepo;
    private readonly ICurrentUserService _currentUser;

    public LayDanhSachYeuCauLienHeChuTroHandler(IRepository<YeuCauLienHe> yeuCauRepo, ICurrentUserService currentUser)
    {
        _yeuCauRepo = yeuCauRepo;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<YeuCauLienHeChuTroDto>> Handle(LayDanhSachYeuCauLienHeChuTroQuery request, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var entities = await _yeuCauRepo.ListAsync(new DanhSachYeuCauLienHeChuTroSpec(chuTroId, request.TrangThai), ct);

        return entities.Select(y => new YeuCauLienHeChuTroDto
        {
            Id = y.Id,
            PhongTroId = y.PhongTroId,
            TieuDePhong = y.PhongTro != null ? y.PhongTro.TieuDe : "",
            HinhAnhPhong = y.PhongTro != null
                ? y.PhongTro.DanhSachHinhAnh.OrderByDescending(h => h.LaAnhChinh).ThenBy(h => h.ThuTuHienThi).Select(h => h.DuongDanAnh).FirstOrDefault()
                : null,
            HoTenNguoiLienHe = y.HoTenNguoiLienHe,
            SoDienThoai = y.SoDienThoai,
            Email = y.Email,
            TruongHoacNgheNghiep = y.TruongHoacNgheNghiep,
            KhungGioLienHe = y.KhungGioLienHe,
            NgayDuKienDonVao = y.NgayDuKienDonVao,
            SoNguoiO = y.SoNguoiO,
            LoiNhan = y.LoiNhan,
            TrangThai = y.TrangThai,
            ThoiGianHenChinhThuc = y.ThoiGianHenChinhThuc,
            ChuTroDaXacNhanLich = y.ChuTroDaXacNhanLich,
            SinhVienDaXacNhanLich = y.SinhVienDaXacNhanLich,
            ThoiGianSinhVienXacNhan = y.ThoiGianSinhVienXacNhan,
            GhiChuNoiBoChuTro = y.GhiChuNoiBoChuTro,
            NgayGui = y.CreatedAt
        }).ToList();
    }
}

// ---------- 2. Cập nhật yêu cầu liên hệ ----------
public record CapNhatYeuCauLienHeChuTroCommand(string Id, CapNhatYeuCauLienHeRequest Request) : IRequest;

public sealed class CapNhatYeuCauLienHeChuTroHandler : IRequestHandler<CapNhatYeuCauLienHeChuTroCommand>
{
    private readonly IRepository<YeuCauLienHe> _yeuCauRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public CapNhatYeuCauLienHeChuTroHandler(IRepository<YeuCauLienHe> yeuCauRepo, IUnitOfWork uow, ICurrentUserService currentUser)
    {
        _yeuCauRepo = yeuCauRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task Handle(CapNhatYeuCauLienHeChuTroCommand command, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var y = await _yeuCauRepo.FirstOrDefaultAsync(new YeuCauLienHeChuTroTheoIdSpec(command.Id, chuTroId), ct)
            ?? throw new NotFoundException("Không tìm thấy yêu cầu liên hệ.");

        var request = command.Request;
        if (request.TrangThai.HasValue) y.TrangThai = request.TrangThai.Value;
        if (request.ThoiGianHenChinhThuc.HasValue) y.ThoiGianHenChinhThuc = request.ThoiGianHenChinhThuc.Value;
        if (request.ChuTroDaXacNhanLich.HasValue)
        {
            y.ChuTroDaXacNhanLich = request.ChuTroDaXacNhanLich.Value;
            if (y.ChuTroDaXacNhanLich && !y.ThoiGianChuTroXacNhan.HasValue)
            {
                y.ThoiGianChuTroXacNhan = DateTime.UtcNow;
            }
        }
        if (request.GhiChuNoiBoChuTro != null) y.GhiChuNoiBoChuTro = request.GhiChuNoiBoChuTro;

        y.UpdatedAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync(ct);
    }
}

// ---------- 3. Xóa yêu cầu liên hệ ----------
public record XoaYeuCauLienHeChuTroCommand(string Id) : IRequest;

public sealed class XoaYeuCauLienHeChuTroHandler : IRequestHandler<XoaYeuCauLienHeChuTroCommand>
{
    private readonly IRepository<YeuCauLienHe> _yeuCauRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public XoaYeuCauLienHeChuTroHandler(IRepository<YeuCauLienHe> yeuCauRepo, IUnitOfWork uow, ICurrentUserService currentUser)
    {
        _yeuCauRepo = yeuCauRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task Handle(XoaYeuCauLienHeChuTroCommand command, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var y = await _yeuCauRepo.FirstOrDefaultAsync(new YeuCauLienHeChuTroTheoIdSpec(command.Id, chuTroId), ct)
            ?? throw new NotFoundException("Không tìm thấy yêu cầu liên hệ.");

        y.IsDeleted = true;
        y.UpdatedAt = DateTime.UtcNow;
        _yeuCauRepo.Update(y);
        await _uow.SaveChangesAsync(ct);
    }
}

// ---------- 4. Dọn dẹp các cuộc hẹn đã đóng ----------
public record DonDepCacCuocHenDaDongCommand : IRequest<int>;

public sealed class DonDepCacCuocHenDaDongHandler : IRequestHandler<DonDepCacCuocHenDaDongCommand, int>
{
    private readonly IRepository<YeuCauLienHe> _yeuCauRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public DonDepCacCuocHenDaDongHandler(IRepository<YeuCauLienHe> yeuCauRepo, IUnitOfWork uow, ICurrentUserService currentUser)
    {
        _yeuCauRepo = yeuCauRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<int> Handle(DonDepCacCuocHenDaDongCommand request, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var closedList = (await _yeuCauRepo.ListAsync(new CuocHenDaDongChuTroSpec(chuTroId), ct)).ToList();

        if (closedList.Count == 0)
            return 0;

        var nowUtc = DateTime.UtcNow;
        foreach (var yc in closedList)
        {
            yc.IsDeleted = true;
            yc.UpdatedAt = nowUtc;
            _yeuCauRepo.Update(yc);
        }
        await _uow.SaveChangesAsync(ct);
        return closedList.Count;
    }
}


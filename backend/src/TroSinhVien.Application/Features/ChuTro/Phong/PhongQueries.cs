using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;
using TroSinhVien.Domain.Specifications;

namespace TroSinhVien.Application.Features.ChuTro.Phong;

// ---------- 1. Danh sách phòng trọ của chủ trọ ----------
public record LayDanhSachPhongTroChuTroQuery(
    string? TuKhoa,
    TrangThaiPhong? TrangThai,
    int Trang = 1,
    int SoLuong = 10) : IRequest<DanhSachPhongTroChuTroResult>;

public record DanhSachPhongTroChuTroResult(
    int TongSoLuong,
    int TrangHienTai,
    int TongSoTrang,
    IReadOnlyList<PhongTroChuTroSummaryDto> DuLieu);

internal sealed class DanhSachPhongTroChuTroSpec : BaseSpecification<Domain.Entities.PhongTro>
{
    public DanhSachPhongTroChuTroSpec(string chuTroId, string? tuKhoa, TrangThaiPhong? trangThai, int trang, int soLuong, bool phanTrang)
    {
        EnableSplitQuery();
        Where(p => !p.IsDeleted && p.ChuTroId == chuTroId);

        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var kw = tuKhoa.Trim().ToLower();
            Where(p =>
                p.MaPhong.ToLower().Contains(kw) ||
                p.Id.ToLower().Contains(kw) ||
                p.TieuDe.ToLower().Contains(kw) ||
                (p.DiaChiChiTiet != null && p.DiaChiChiTiet.ToLower().Contains(kw)));
        }

        if (trangThai.HasValue)
        {
            if (trangThai.Value == TrangThaiPhong.DaChoThue)
            {
                Where(p => p.TrangThai == TrangThaiPhong.DaChoThue || p.DanhSachHopDongThue.Any(h => !h.IsDeleted && h.TrangThai == TrangThaiHopDong.DaKy && h.ChuTroDaKy && h.NgayKetThuc >= DateTime.UtcNow));
            }
            else if (trangThai.Value == TrangThaiPhong.ConPhong)
            {
                Where(p => p.TrangThai == TrangThaiPhong.ConPhong && !p.DanhSachHopDongThue.Any(h => !h.IsDeleted && h.TrangThai == TrangThaiHopDong.DaKy && h.ChuTroDaKy && h.NgayKetThuc >= DateTime.UtcNow));
            }
            else
            {
                var ttVal = trangThai.Value;
                Where(p => p.TrangThai == ttVal);
            }
        }

        if (phanTrang)
        {
            Include("KhuVuc");
            Include("DanhSachHinhAnh");
            Include("DanhSachTinDang");
            Include("DanhSachHopDongThue");
            OrderByDescending(p => p.CreatedAt);
            ApplyPaging((trang - 1) * soLuong, soLuong);
        }
    }
}

public sealed class LayDanhSachPhongTroChuTroHandler : IRequestHandler<LayDanhSachPhongTroChuTroQuery, DanhSachPhongTroChuTroResult>
{
    private readonly IRepository<Domain.Entities.PhongTro> _phongRepo;
    private readonly ICurrentUserService _currentUser;

    public LayDanhSachPhongTroChuTroHandler(IRepository<Domain.Entities.PhongTro> phongRepo, ICurrentUserService currentUser)
    {
        _phongRepo = phongRepo;
        _currentUser = currentUser;
    }

    public async Task<DanhSachPhongTroChuTroResult> Handle(LayDanhSachPhongTroChuTroQuery request, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);

        var page = Math.Max(1, request.Trang);
        var pageSize = Math.Clamp(request.SoLuong, 1, 50);

        var countSpec = new DanhSachPhongTroChuTroSpec(chuTroId, request.TuKhoa, request.TrangThai, page, pageSize, phanTrang: false);
        var tongSoLuong = await _phongRepo.CountAsync(countSpec, ct);
        var tongSoTrang = (int)Math.Ceiling((double)tongSoLuong / pageSize);

        var listSpec = new DanhSachPhongTroChuTroSpec(chuTroId, request.TuKhoa, request.TrangThai, page, pageSize, phanTrang: true);
        var entities = await _phongRepo.ListAsync(listSpec, ct);

        var list = entities.Select(p => new PhongTroChuTroSummaryDto
        {
            Id = p.Id,
            MaPhong = p.MaPhong,
            TieuDe = p.TieuDe,
            LoaiPhong = p.LoaiPhong,
            GiaThue = p.GiaThue,
            DienTich = p.DienTich,
            DiaChiChiTiet = p.DiaChiChiTiet,
            TenPhuong = p.KhuVuc != null ? p.KhuVuc.TenPhuong : null,
            QuanHuyen = p.KhuVuc != null ? p.KhuVuc.QuanHuyen : null,
            TrangThaiPhong = (p.TrangThai == TrangThaiPhong.DaChoThue || p.DanhSachHopDongThue.Any(h => !h.IsDeleted && h.TrangThai == TrangThaiHopDong.DaKy && h.ChuTroDaKy && h.NgayKetThuc >= DateTime.UtcNow))
                ? TrangThaiPhong.DaChoThue
                : p.TrangThai,
            TrangThaiTinDang = p.DanhSachTinDang.OrderByDescending(t => t.CreatedAt).Select(t => (TrangThaiTinDang?)t.TrangThai).FirstOrDefault(),
            LuotXem = p.LuotXem,
            HinhAnhChinh = p.DanhSachHinhAnh.Where(h => h.LaAnhChinh).Select(h => h.DuongDanAnh).FirstOrDefault(),
            NgayTao = p.CreatedAt,
            NgayHetHanTin = p.DanhSachTinDang.OrderByDescending(t => t.CreatedAt).Select(t => t.NgayHetHan).FirstOrDefault()
        }).ToList();

        return new DanhSachPhongTroChuTroResult(tongSoLuong, page, tongSoTrang, list);
    }
}

// ---------- 2. Chi tiết phòng trọ của chủ trọ ----------
public record LayChiTietPhongTroChuTroQuery(string Id) : IRequest<ChiTietPhongTroChuTroDto>;

internal sealed class ChiTietPhongTroChuTroSpec : BaseSpecification<Domain.Entities.PhongTro>
{
    public ChiTietPhongTroChuTroSpec(string id, string chuTroId)
    {
        EnableSplitQuery();
        Where(x => x.Id == id && !x.IsDeleted && x.ChuTroId == chuTroId);
        Include("ChiPhi");
        Include("KhuVuc");
        Include("TruongHoc");
        Include("DanhSachHinhAnh");
        Include("DanhSachTienIch.TienIch");
        Include("DanhSachTinDang");
        Include("DanhSachHopDongThue");
    }
}

public sealed class LayChiTietPhongTroChuTroHandler : IRequestHandler<LayChiTietPhongTroChuTroQuery, ChiTietPhongTroChuTroDto>
{
    private readonly IRepository<Domain.Entities.PhongTro> _phongRepo;
    private readonly ICurrentUserService _currentUser;

    public LayChiTietPhongTroChuTroHandler(IRepository<Domain.Entities.PhongTro> phongRepo, ICurrentUserService currentUser)
    {
        _phongRepo = phongRepo;
        _currentUser = currentUser;
    }

    public async Task<ChiTietPhongTroChuTroDto> Handle(LayChiTietPhongTroChuTroQuery request, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var p = await _phongRepo.FirstOrDefaultAsync(new ChiTietPhongTroChuTroSpec(request.Id, chuTroId), ct)
            ?? throw new NotFoundException($"Không tìm thấy phòng trọ có mã {request.Id}");

        var tinDang = p.DanhSachTinDang.OrderByDescending(t => t.CreatedAt).FirstOrDefault();

        return new ChiTietPhongTroChuTroDto
        {
            Id = p.Id,
            MaPhong = p.MaPhong,
            TieuDe = p.TieuDe,
            LoaiPhong = p.LoaiPhong,
            SucChuaToiDa = p.SucChuaToiDa,
            TangLau = p.TangLau,
            GiaThue = p.GiaThue,
            DienTich = p.DienTich,
            TienCoc = p.TienCoc,
            GiaDienKwh = p.ChiPhi?.GiaDienKwh ?? 3500,
            GiaNuocKhoi = p.ChiPhi?.GiaNuocKhoi ?? 20000,
            PhiInternetThang = p.ChiPhi?.PhiInternetThang ?? 0,
            PhiDichVuThang = p.ChiPhi?.PhiDichVuThang ?? 50000,
            KhuVucId = p.KhuVucId,
            TenPhuong = p.KhuVuc?.TenPhuong,
            QuanHuyen = p.KhuVuc?.QuanHuyen,
            DiaChiChiTiet = p.DiaChiChiTiet,
            TruongHocId = p.TruongHocId,
            TenTruongHoc = p.TruongHoc?.TenTruong,
            KhoangCachTruongKm = p.KhoangCachTruongKm,
            KinhDo = p.KinhDo,
            ViDo = p.ViDo,
            BanDoX = p.BanDoX,
            BanDoY = p.BanDoY,
            DanhSachTienIchIds = p.DanhSachTienIch.Select(t => t.TienIchId).ToList(),
            DanhSachTienIch = p.DanhSachTienIch.Where(t => t.TienIch != null).Select(t => new TienIchDto
            {
                Id = t.TienIch!.Id,
                MaTienIch = t.TienIch.MaTienIch,
                TenTienIch = t.TienIch.TenTienIch,
                IconName = t.TienIch.IconName
            }).ToList(),
            DanhSachHinhAnh = p.DanhSachHinhAnh.OrderBy(h => h.ThuTuHienThi).Select(h => new HinhAnhPhongDto
            {
                Id = h.Id,
                DuongDanAnh = h.DuongDanAnh,
                LaAnhChinh = h.LaAnhChinh,
                ThuTuHienThi = h.ThuTuHienThi
            }).ToList(),
            MoTa = p.MoTa,
            ThoiHanHopDongToiThieuThang = p.ThoiHanHopDongToiThieuThang,
            QuyDinhGioGiac = p.QuyDinhGioGiac,
            TrangThaiPhong = (p.TrangThai == TrangThaiPhong.DaChoThue || p.DanhSachHopDongThue.Any(h => !h.IsDeleted && h.TrangThai == TrangThaiHopDong.DaKy && h.ChuTroDaKy && h.NgayKetThuc >= DateTime.UtcNow))
                ? TrangThaiPhong.DaChoThue
                : p.TrangThai,
            TrangThaiTinDang = tinDang?.TrangThai,
            NgayDang = tinDang?.NgayDang,
            NgayHetHan = tinDang?.NgayHetHan,
            SoNgayHienThi = tinDang?.SoNgayHienThi ?? 30,
            LyDoTuChoi = tinDang?.LyDoTuChoi,
            GhiChuHuongDanSuaDoi = tinDang?.GhiChuHuongDanSuaDoi
        };
    }
}

// ---------- 3. Lấy mã phòng tiếp theo ----------
public record LayMaPhongTiepTheoQuery : IRequest<string>;

public sealed class LayMaPhongTiepTheoHandler : IRequestHandler<LayMaPhongTiepTheoQuery, string>
{
    private readonly IRepository<Domain.Entities.PhongTro> _phongRepo;
    private readonly ICurrentUserService _currentUser;

    public LayMaPhongTiepTheoHandler(IRepository<Domain.Entities.PhongTro> phongRepo, ICurrentUserService currentUser)
    {
        _phongRepo = phongRepo;
        _currentUser = currentUser;
    }

    public async Task<string> Handle(LayMaPhongTiepTheoQuery request, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        return await ChuTroCommon.SinhMaPhongHopLeAsync(_phongRepo, chuTroId, ct);
    }
}

// ---------- 4. Kiểm tra mã phòng ----------
public record KiemTraMaPhongQuery(string Ma) : IRequest<KiemTraMaPhongResult>;

public record KiemTraMaPhongResult(bool HopLe, string ThongBao, string? MaGoiY);

public sealed class KiemTraMaPhongHandler : IRequestHandler<KiemTraMaPhongQuery, KiemTraMaPhongResult>
{
    private readonly IRepository<Domain.Entities.PhongTro> _phongRepo;
    private readonly ICurrentUserService _currentUser;

    public KiemTraMaPhongHandler(IRepository<Domain.Entities.PhongTro> phongRepo, ICurrentUserService currentUser)
    {
        _phongRepo = phongRepo;
        _currentUser = currentUser;
    }

    public async Task<KiemTraMaPhongResult> Handle(KiemTraMaPhongQuery request, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        if (string.IsNullOrWhiteSpace(request.Ma))
            throw new BadRequestException("Mã phòng không được để trống.");

        var trimmed = request.Ma.Trim();
        var tonTai = await _phongRepo.AnyAsync(new PhongTroChuTroTheoMaSpec(chuTroId, trimmed), ct);
        if (tonTai)
        {
            var maGoiY = await ChuTroCommon.SinhMaPhongHopLeAsync(_phongRepo, chuTroId, ct);
            return new KiemTraMaPhongResult(false, $"Mã phòng '{trimmed}' đã tồn tại trong danh sách phòng của bạn.", maGoiY);
        }

        return new KiemTraMaPhongResult(true, $"Mã phòng '{trimmed}' hợp lệ và sẵn sàng sử dụng.", null);
    }
}

// ---------- 5. Thùng rác phòng trọ ----------
public record LayDanhSachThungRacQuery : IRequest<IReadOnlyList<PhongTroChuTroSummaryDto>>;

internal sealed class ThungRacPhongTroSpec : BaseSpecification<Domain.Entities.PhongTro>
{
    public ThungRacPhongTroSpec(string chuTroId)
    {
        EnableSplitQuery();
        Where(p => p.IsDeleted && p.ChuTroId == chuTroId);
        Include("KhuVuc");
        Include("DanhSachHinhAnh");
        Include("DanhSachTinDang");
        OrderByDescending(p => p.UpdatedAt ?? p.CreatedAt);
    }
}

public sealed class LayDanhSachThungRacHandler : IRequestHandler<LayDanhSachThungRacQuery, IReadOnlyList<PhongTroChuTroSummaryDto>>
{
    private readonly IRepository<Domain.Entities.PhongTro> _phongRepo;
    private readonly ICurrentUserService _currentUser;

    public LayDanhSachThungRacHandler(IRepository<Domain.Entities.PhongTro> phongRepo, ICurrentUserService currentUser)
    {
        _phongRepo = phongRepo;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<PhongTroChuTroSummaryDto>> Handle(LayDanhSachThungRacQuery request, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var list = await _phongRepo.ListAsync(new ThungRacPhongTroSpec(chuTroId), ct);

        return list.Select(p => new PhongTroChuTroSummaryDto
        {
            Id = p.Id,
            MaPhong = p.MaPhong,
            TieuDe = p.TieuDe,
            LoaiPhong = p.LoaiPhong,
            GiaThue = p.GiaThue,
            DienTich = p.DienTich,
            DiaChiChiTiet = p.DiaChiChiTiet,
            TenPhuong = p.KhuVuc?.TenPhuong,
            QuanHuyen = p.KhuVuc?.QuanHuyen,
            TrangThaiPhong = p.TrangThai,
            TrangThaiTinDang = p.DanhSachTinDang.OrderByDescending(t => t.CreatedAt).Select(t => (TrangThaiTinDang?)t.TrangThai).FirstOrDefault(),
            LuotXem = p.LuotXem,
            HinhAnhChinh = p.DanhSachHinhAnh.Where(h => h.LaAnhChinh).Select(h => h.DuongDanAnh).FirstOrDefault(),
            NgayTao = p.CreatedAt,
            NgayHetHanTin = p.UpdatedAt
        }).ToList();
    }
}


using FluentValidation;
using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;
using TroSinhVien.Domain.Specifications;
using PhongTroEntity = TroSinhVien.Domain.Entities.PhongTro;

namespace TroSinhVien.Application.Features.PhongTro.Queries;

// ---------- Chi tiết phòng (có tăng lượt xem) ----------
public record LayChiTietPhongTroQuery(string Id) : IRequest<ChiTietPhongTroResult>;

internal sealed class PhongTuongTuSpec : BaseSpecification<PhongTroEntity>
{
    public PhongTuongTuSpec(string id, string? khuVucId, decimal giaThue)
    {
        Include("DanhSachHinhAnh");
        Include("KhuVuc");
        Where(p => p.Id != id && !p.IsDeleted
                   && p.DanhSachTinDang.Any(t => !t.IsDeleted && t.TrangThai == TrangThaiTinDang.DangHienThi)
                   && (p.KhuVucId == khuVucId || Math.Abs((double)(p.GiaThue - giaThue)) <= 500000));
        OrderByDescending(p => p.CreatedAt);
        Limit(3);
    }
}

public sealed class LayChiTietPhongTroHandler : IRequestHandler<LayChiTietPhongTroQuery, ChiTietPhongTroResult>
{
    private readonly IRepository<PhongTroEntity> _phongTros;
    private readonly IUnitOfWork _uow;

    public LayChiTietPhongTroHandler(IRepository<PhongTroEntity> phongTros, IUnitOfWork uow)
    {
        _phongTros = phongTros;
        _uow = uow;
    }

    public async Task<ChiTietPhongTroResult> Handle(LayChiTietPhongTroQuery request, CancellationToken ct)
    {
        // Ưu tiên theo Id, dự phòng theo MaPhong
        var phong = await _phongTros.FirstOrDefaultAsync(new PhongTroChiTietSpec(request.Id, theoMaPhong: false, tracking: true), ct)
            ?? await _phongTros.FirstOrDefaultAsync(new PhongTroChiTietSpec(request.Id, theoMaPhong: true, tracking: true), ct)
            ?? throw new NotFoundException($"Không tìm thấy phòng trọ có mã {request.Id}");

        phong.LuotXem += 1;
        await _uow.SaveChangesAsync(ct);

        var dto = PhongTroMapper.ToSummaryDto(phong, null);

        var tuongTu = await _phongTros.ListAsync(new PhongTuongTuSpec(phong.Id, phong.KhuVucId, phong.GiaThue), ct);
        var tuongTuDtos = tuongTu.Select(p =>
        {
            var anh = p.DanhSachHinhAnh.OrderBy(h => h.ThuTuHienThi).Select(h => h.DuongDanAnh).FirstOrDefault();
            return new PhongTuongTuDto(p.Id, p.TieuDe, p.GiaThue, p.DienTich, p.DiaChiChiTiet, anh);
        }).ToList();

        return new ChiTietPhongTroResult(dto, tuongTuDtos);
    }
}

// ---------- So sánh 1–4 phòng ----------
public record SoSanhPhongTroQuery(string? Ids, List<string>? DanhSachId) : IRequest<SoSanhResult>;

internal sealed class PhongTroSoSanhTheoIdSpec : BaseSpecification<PhongTroEntity>
{
    public PhongTroSoSanhTheoIdSpec(List<string> ids)
    {
        Common();
        Where(p => !p.IsDeleted && ids.Contains(p.Id));
    }

    /// <summary>Tra theo MaPhong, loại trừ các Id đã tìm thấy.</summary>
    public PhongTroSoSanhTheoIdSpec(List<string> maPhongs, List<string> idDaCo)
    {
        Common();
        Where(p => !p.IsDeleted && p.MaPhong != null && maPhongs.Contains(p.MaPhong) && !idDaCo.Contains(p.Id));
    }

    private void Common()
    {
        EnableSplitQuery();
        Include("ChiPhi");
        Include("KhuVuc");
        Include("TruongHoc");
        Include("ChuTro");
        Include("DanhSachHinhAnh");
        Include("DanhSachTinDang");
        Include("DanhSachHopDongThue");
        Include("DanhSachTienIch.TienIch");
    }
}

internal sealed class TatCaTienIchSpec : BaseSpecification<TienIch>
{
    public TatCaTienIchSpec() => OrderBy(t => t.TenTienIch);
}

public sealed class SoSanhPhongTroHandler : IRequestHandler<SoSanhPhongTroQuery, SoSanhResult>
{
    private readonly IRepository<PhongTroEntity> _phongTros;
    private readonly IRepository<TienIch> _tienIchs;

    public SoSanhPhongTroHandler(IRepository<PhongTroEntity> phongTros, IRepository<TienIch> tienIchs)
    {
        _phongTros = phongTros;
        _tienIchs = tienIchs;
    }

    public async Task<SoSanhResult> Handle(SoSanhPhongTroQuery request, CancellationToken ct)
    {
        var idList = new List<string>();
        if (!string.IsNullOrWhiteSpace(request.Ids))
            idList.AddRange(request.Ids.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        if (request.DanhSachId is { Count: > 0 })
            idList.AddRange(request.DanhSachId.Where(x => !string.IsNullOrWhiteSpace(x)));

        idList = idList.Distinct().Take(4).ToList();

        if (idList.Count == 0)
            throw new BadRequestException("Vui lòng cung cấp ít nhất 1 mã phòng để so sánh.");

        var phongs = (await _phongTros.ListAsync(new PhongTroSoSanhTheoIdSpec(idList), ct)).ToList();

        if (phongs.Count < idList.Count)
        {
            var timThay = phongs.Select(p => p.Id).ToList();
            var missingIds = idList.Where(id => !timThay.Contains(id)).ToList();
            phongs.AddRange(await _phongTros.ListAsync(new PhongTroSoSanhTheoIdSpec(missingIds, timThay), ct));
        }

        if (phongs.Count == 0)
            throw new NotFoundException("Không tìm thấy phòng trọ hợp lệ theo danh sách mã cung cấp.");

        var tatCaTienIch = await _tienIchs.ListAsync(new TatCaTienIchSpec(), ct);

        var maTran = tatCaTienIch.Select(ti => new TienIchSoSanhRowDto
        {
            TienIch = new TienIchDto { Id = ti.Id, MaTienIch = ti.MaTienIch, TenTienIch = ti.TenTienIch, IconName = ti.IconName },
            CoTienIch = phongs.ToDictionary(
                p => p.Id,
                p => p.DanhSachTienIch.Any(pti => pti.TienIchId == ti.Id || (pti.TienIch != null && pti.TienIch.MaTienIch == ti.MaTienIch)))
        }).ToList();

        var ketQua = new SoSanhPhongTroDto
        {
            DanhSachPhong = phongs.Select(p => PhongTroMapper.ToSummaryDto(p, null)).ToList(),
            MaTranTienIch = maTran
        };

        return new SoSanhResult(phongs.Count, ketQua);
    }
}

// ---------- Phòng gần trường (không gian) ----------
public record TimPhongGanTruongQuery(string TruongHocId, double BanKinhKm) : IRequest<GanTruongResult>;

public sealed class TimPhongGanTruongValidator : AbstractValidator<TimPhongGanTruongQuery>
{
    public TimPhongGanTruongValidator()
    {
        RuleFor(x => x.TruongHocId).NotEmpty().WithMessage("Mã trường học là bắt buộc");
        RuleFor(x => x.BanKinhKm).InclusiveBetween(0.1, 50).WithMessage("Bán kính tìm kiếm phải từ 0.1 đến 50 km");
    }
}

internal sealed class PhongGanTruongSpec : PhongTroCongKhaiSpecBase
{
    public PhongGanTruongSpec(NetTopologySuite.Geometries.Point toaDoTruong, double maxMet)
    {
        Where(p => p.ToaDo != null && p.ToaDo.Distance(toaDoTruong) <= maxMet);
        OrderByCustom(q => q.OrderBy(p => p.ToaDo!.Distance(toaDoTruong)));
    }
}

public sealed class TimPhongGanTruongHandler : IRequestHandler<TimPhongGanTruongQuery, GanTruongResult>
{
    private readonly IRepository<PhongTroEntity> _phongTros;
    private readonly IRepository<TruongHoc> _truongHocs;

    public TimPhongGanTruongHandler(IRepository<PhongTroEntity> phongTros, IRepository<TruongHoc> truongHocs)
    {
        _phongTros = phongTros;
        _truongHocs = truongHocs;
    }

    public async Task<GanTruongResult> Handle(TimPhongGanTruongQuery request, CancellationToken ct)
    {
        var truong = await _truongHocs.FirstOrDefaultAsync(new TruongHocTheoIdSpec(request.TruongHocId), ct);
        if (truong == null || truong.ToaDo == null)
            throw new NotFoundException("Không tìm thấy trường học hoặc trường chưa có tọa độ GPS");

        var items = await _phongTros.ListAsync(new PhongGanTruongSpec(truong.ToaDo, request.BanKinhKm * 1000.0), ct);
        var dtos = items.Select(p => PhongTroMapper.ToSummaryDto(p, truong.ToaDo)).ToList();

        return new GanTruongResult(truong.TenTruong, request.BanKinhKm, dtos);
    }
}

// ---------- Thống kê trang chủ ----------
public record LayThongKeTrangChuQuery : IRequest<ThongKeTrangChuDto>;

internal sealed class PhongChuaXoaSpec : BaseSpecification<PhongTroEntity>
{
    public PhongChuaXoaSpec() => Where(p => !p.IsDeleted);
}

internal sealed class PhongDaThueSpec : BaseSpecification<PhongTroEntity>
{
    public PhongDaThueSpec()
        => Where(p => !p.IsDeleted && (p.TrangThai == TrangThaiPhong.DaChoThue
            || (p.DanhSachHopDongThue != null && p.DanhSachHopDongThue.Any(h =>
                !h.IsDeleted && h.TrangThai == TrangThaiHopDong.DaKy && h.ChuTroDaKy))));
}

internal sealed class TinDangDangHienThiSpec : BaseSpecification<TinDang>
{
    public TinDangDangHienThiSpec() => Where(t => !t.IsDeleted && t.TrangThai == TrangThaiTinDang.DangHienThi);
}

internal sealed class TatCaTruongHocSpec : BaseSpecification<TruongHoc> { }
internal sealed class TatCaKhuVucSpec : BaseSpecification<KhuVuc> { }

public sealed class LayThongKeTrangChuHandler : IRequestHandler<LayThongKeTrangChuQuery, ThongKeTrangChuDto>
{
    private readonly IRepository<PhongTroEntity> _phongTros;
    private readonly IRepository<TinDang> _tinDangs;
    private readonly IRepository<TruongHoc> _truongHocs;
    private readonly IRepository<KhuVuc> _khuVucs;

    public LayThongKeTrangChuHandler(
        IRepository<PhongTroEntity> phongTros, IRepository<TinDang> tinDangs,
        IRepository<TruongHoc> truongHocs, IRepository<KhuVuc> khuVucs)
    {
        _phongTros = phongTros;
        _tinDangs = tinDangs;
        _truongHocs = truongHocs;
        _khuVucs = khuVucs;
    }

    public async Task<ThongKeTrangChuDto> Handle(LayThongKeTrangChuQuery request, CancellationToken ct)
    {
        var tongPhong = await _phongTros.CountAsync(new PhongChuaXoaSpec(), ct);
        var daThue = await _phongTros.CountAsync(new PhongDaThueSpec(), ct);

        return new ThongKeTrangChuDto
        {
            TongPhong = tongPhong,
            PhongTrong = Math.Max(0, tongPhong - daThue),
            DaChoThue = daThue,
            TyLeDaChoThue = tongPhong > 0 ? (int)Math.Round((double)daThue / tongPhong * 100) : 0,
            TongTinDang = await _tinDangs.CountAsync(new TinDangDangHienThiSpec(), ct),
            TongTruongHoc = await _truongHocs.CountAsync(new TatCaTruongHocSpec(), ct),
            TongKhuVuc = await _khuVucs.CountAsync(new TatCaKhuVucSpec(), ct)
        };
    }
}

// ---------- Đánh giá công khai ----------
public record LayDanhGiaPhongTroQuery(string PhongTroId) : IRequest<IReadOnlyList<DanhGiaCongKhaiDto>>;

internal sealed class DanhGiaCongKhaiSpec : BaseSpecification<DanhGiaPhongTro>
{
    public DanhGiaCongKhaiSpec(string phongTroId)
    {
        Include("SinhVien");
        Where(d => d.PhongTroId == phongTroId && d.DaDuyet && !d.IsDeleted);
        OrderByDescending(d => d.CreatedAt);
    }
}

public sealed class LayDanhGiaPhongTroHandler : IRequestHandler<LayDanhGiaPhongTroQuery, IReadOnlyList<DanhGiaCongKhaiDto>>
{
    private readonly IRepository<DanhGiaPhongTro> _danhGias;

    public LayDanhGiaPhongTroHandler(IRepository<DanhGiaPhongTro> danhGias) => _danhGias = danhGias;

    public async Task<IReadOnlyList<DanhGiaCongKhaiDto>> Handle(LayDanhGiaPhongTroQuery request, CancellationToken ct)
    {
        var list = await _danhGias.ListAsync(new DanhGiaCongKhaiSpec(request.PhongTroId), ct);
        return list.Select(d => new DanhGiaCongKhaiDto(
            d.Id, d.PhongTroId, d.SinhVienId,
            d.SinhVien != null ? d.SinhVien.HoTen : "Sinh viên",
            d.SinhVien?.AnhDaiDien,
            d.SoSao, d.TieuDe, d.NoiDung,
            d.DiemVeSinh, d.DiemAnNinh, d.DiemGiaCa, d.DiemThaiDoChuTro,
            d.HinhAnhDinhKemJson, d.ChuTroPhanHoi, d.NgayPhanHoi, d.LuotThichHuuIch, d.CreatedAt)).ToList();
    }
}


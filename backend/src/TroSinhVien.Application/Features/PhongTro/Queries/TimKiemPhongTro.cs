using FluentValidation;
using MediatR;
using NetTopologySuite.Geometries;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Interfaces;
using TroSinhVien.Domain.Specifications;
using PhongTroEntity = TroSinhVien.Domain.Entities.PhongTro;

namespace TroSinhVien.Application.Features.PhongTro.Queries;

// ---------- Danh sách phòng trang chủ ----------
public record LayDanhSachPhongTroQuery : IRequest<IReadOnlyList<PhongTroSummaryDto>>;

public sealed class LayDanhSachPhongTroHandler : IRequestHandler<LayDanhSachPhongTroQuery, IReadOnlyList<PhongTroSummaryDto>>
{
    private readonly IRepository<PhongTroEntity> _phongTros;

    public LayDanhSachPhongTroHandler(IRepository<PhongTroEntity> phongTros) => _phongTros = phongTros;

    public async Task<IReadOnlyList<PhongTroSummaryDto>> Handle(LayDanhSachPhongTroQuery request, CancellationToken ct)
    {
        var items = await _phongTros.ListAsync(new PhongTroMoiNhatSpec(20), ct);
        return items.Select(p => PhongTroMapper.ToSummaryDto(p, null)).ToList();
    }
}

// ---------- Tìm kiếm đa tiêu chí ----------
public record TimKiemPhongTroQuery(TimKiemPhongTroRequest Request) : IRequest<KetQuaTimKiemPhongTroDto>;

public sealed class TimKiemPhongTroValidator : AbstractValidator<TimKiemPhongTroQuery>
{
    public TimKiemPhongTroValidator()
    {
        RuleFor(x => x.Request.BanKinhKm)
            .InclusiveBetween(0.1, 50).When(x => x.Request.BanKinhKm.HasValue)
            .WithMessage("Bán kính tìm kiếm phải từ 0.1 đến 50 km");
        RuleFor(x => x.Request.GiaTu)
            .GreaterThanOrEqualTo(0).When(x => x.Request.GiaTu.HasValue)
            .WithMessage("Giá từ không được âm");
        RuleFor(x => x.Request.GiaDen)
            .GreaterThanOrEqualTo(0).When(x => x.Request.GiaDen.HasValue)
            .WithMessage("Giá đến không được âm");
    }
}

internal sealed class TimKiemPhongTroSpec : PhongTroCongKhaiSpecBase
{
    public TimKiemPhongTroSpec(TimKiemPhongTroRequest request, Point? toaDoTruong, bool locTheoBanKinh, int trang, int soLuong, bool phanTrang)
    {
        // 1. Từ khóa
        if (!string.IsNullOrWhiteSpace(request.TuKhoa))
        {
            var kw = request.TuKhoa.Trim();
            Where(p =>
                p.TieuDe.Contains(kw) ||
                (p.MoTa != null && p.MoTa.Contains(kw)) ||
                (p.DiaChiChiTiet != null && p.DiaChiChiTiet.Contains(kw)));
        }

        // 2. Khoảng giá
        if (request.GiaTu.HasValue) { var v = request.GiaTu.Value; Where(p => p.GiaThue >= v); }
        if (request.GiaDen.HasValue) { var v = request.GiaDen.Value; Where(p => p.GiaThue <= v); }

        // 3. Diện tích
        if (request.DienTichTu.HasValue) { var v = request.DienTichTu.Value; Where(p => p.DienTich >= v); }
        if (request.DienTichDen.HasValue) { var v = request.DienTichDen.Value; Where(p => p.DienTich <= v); }

        // 4. Loại phòng
        if (!string.IsNullOrWhiteSpace(request.LoaiPhong))
        {
            var lp = request.LoaiPhong.Trim();
            Where(p => p.LoaiPhong.Contains(lp));
        }

        // 5. Khu vực
        if (!string.IsNullOrWhiteSpace(request.QuanHuyen))
        {
            var qh = request.QuanHuyen.Trim();
            Where(p => p.KhuVuc != null && p.KhuVuc.QuanHuyen.Contains(qh));
        }
        if (!string.IsNullOrWhiteSpace(request.KhuVucId))
        {
            var kvId = request.KhuVucId;
            Where(p => p.KhuVucId == kvId);
        }

        // 6. Bán kính quanh trường (STDistance) khi có BanKinhKm, hoặc lọc đúng trường đã gắn trên tin
        if (!string.IsNullOrWhiteSpace(request.TruongHocId))
        {
            var truongId = request.TruongHocId;
            if (locTheoBanKinh && toaDoTruong != null)
            {
                var banKinhMet = request.BanKinhKm!.Value * 1000.0;
                Where(p => p.ToaDo != null && p.ToaDo.Distance(toaDoTruong) <= banKinhMet);
            }
            else
            {
                Where(p => p.TruongHocId == truongId);
            }
        }

        // 7. Tiện ích
        if (!string.IsNullOrWhiteSpace(request.TienIchIds))
        {
            var arr = request.TienIchIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var ti in arr)
            {
                var tiId = ti;
                var tiLower = ti.ToLower();
                Where(p => p.DanhSachTienIch.Any(pti =>
                    pti.TienIch != null && (pti.TienIch.Id == tiId || pti.TienIch.MaTienIch.ToLower() == tiLower)));
            }
        }

        // 8. Sắp xếp
        var sapXep = request.SapXep?.ToLower();
        OrderByCustom(q => sapXep switch
        {
            "gia_tang" => q.OrderBy(p => p.GiaThue),
            "gia_giam" => q.OrderByDescending(p => p.GiaThue),
            "dien_tich_giam" => q.OrderByDescending(p => p.DienTich),
            "xem_nhieu" => q.OrderByDescending(p => p.LuotXem),
            "khoang_cach_tang" => toaDoTruong != null
                ? q.OrderBy(p => p.ToaDo != null ? p.ToaDo.Distance(toaDoTruong) : 999999)
                : q.OrderBy(p => p.KhoangCachTruongKm),
            _ => q.OrderByDescending(p => p.CreatedAt)
        });

        // 9. Phân trang
        if (phanTrang) ApplyPaging((trang - 1) * soLuong, soLuong);
    }
}

public sealed class TimKiemPhongTroHandler : IRequestHandler<TimKiemPhongTroQuery, KetQuaTimKiemPhongTroDto>
{
    private readonly IRepository<PhongTroEntity> _phongTros;
    private readonly IRepository<TruongHoc> _truongHocs;

    public TimKiemPhongTroHandler(IRepository<PhongTroEntity> phongTros, IRepository<TruongHoc> truongHocs)
    {
        _phongTros = phongTros;
        _truongHocs = truongHocs;
    }

    public async Task<KetQuaTimKiemPhongTroDto> Handle(TimKiemPhongTroQuery query, CancellationToken ct)
    {
        var request = query.Request;

        Point? toaDoTruong = null;
        var locTheoBanKinh = false;
        if (!string.IsNullOrWhiteSpace(request.TruongHocId))
        {
            var truong = await _truongHocs.FirstOrDefaultAsync(new TruongHocTheoIdSpec(request.TruongHocId), ct);
            if (truong != null && truong.ToaDo != null)
            {
                toaDoTruong = truong.ToaDo;
                locTheoBanKinh = request.BanKinhKm.HasValue && request.BanKinhKm.Value > 0;
            }
        }

        var trang = Math.Max(1, request.Trang);
        var soLuong = Math.Clamp(request.SoLuong, 1, 50);

        var tong = await _phongTros.CountAsync(
            new TimKiemPhongTroSpec(request, toaDoTruong, locTheoBanKinh, trang, soLuong, phanTrang: false), ct);
        var items = await _phongTros.ListAsync(
            new TimKiemPhongTroSpec(request, toaDoTruong, locTheoBanKinh, trang, soLuong, phanTrang: true), ct);

        return new KetQuaTimKiemPhongTroDto
        {
            TongSoLuong = tong,
            TrangHienTai = trang,
            TongSoTrang = (int)Math.Ceiling((double)tong / soLuong),
            SoLuongMoiTrang = soLuong,
            DanhSach = items.Select(p => PhongTroMapper.ToSummaryDto(p, toaDoTruong)).ToList()
        };
    }
}

internal sealed class TruongHocTheoIdSpec : BaseSpecification<TruongHoc>
{
    public TruongHocTheoIdSpec(string id) => Where(t => t.Id == id);
}


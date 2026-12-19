using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Specifications;

namespace TroSinhVien.Application.Features.Admin.TinDang;

public sealed class TinDangKiemDuyetSpec : BaseSpecification<Domain.Entities.TinDang>
{
    public TinDangKiemDuyetSpec(string? trangThai, string? tuKhoa, int skip, int take)
    {
        EnableSplitQuery();
        Where(t => !t.IsDeleted);

        if (!string.IsNullOrWhiteSpace(trangThai) && trangThai != "TatCa")
        {
            if (Enum.TryParse<TrangThaiTinDang>(trangThai, true, out var enumStatus) && Enum.IsDefined(typeof(TrangThaiTinDang), enumStatus))
            {
                Where(t => t.TrangThai == enumStatus);
            }
            else
            {
                Where(t => false);
            }
        }
        else if (string.IsNullOrWhiteSpace(trangThai))
        {
            Where(t => t.TrangThai == TrangThaiTinDang.ChoDuyet);
        }

        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var kw = tuKhoa.Trim().ToLower();
            Where(t => t.PhongTro != null && (
                t.PhongTro.TieuDe.ToLower().Contains(kw) ||
                (t.PhongTro.ChuTro != null && t.PhongTro.ChuTro.HoTen.ToLower().Contains(kw)) ||
                (t.PhongTro.DiaChiChiTiet != null && t.PhongTro.DiaChiChiTiet.ToLower().Contains(kw))
            ));
        }

        Include(t => t.PhongTro!);
        Include("PhongTro.ChuTro");
        Include("PhongTro.KhuVuc");
        Include("PhongTro.TruongHoc");
        Include("PhongTro.DanhSachHinhAnh");
        Include("PhongTro.DanhSachTienIch");
        Include("PhongTro.DanhSachTienIch.TienIch");

        OrderByDescending(t => t.CreatedAt);
        ApplyPaging(skip, take);
    }
}

public sealed class TinDangKiemDuyetCountSpec : BaseSpecification<Domain.Entities.TinDang>
{
    public TinDangKiemDuyetCountSpec(string? trangThai, string? tuKhoa)
    {
        Where(t => !t.IsDeleted);

        if (!string.IsNullOrWhiteSpace(trangThai) && trangThai != "TatCa")
        {
            if (Enum.TryParse<TrangThaiTinDang>(trangThai, true, out var enumStatus) && Enum.IsDefined(typeof(TrangThaiTinDang), enumStatus))
            {
                Where(t => t.TrangThai == enumStatus);
            }
            else
            {
                Where(t => false);
            }
        }
        else if (string.IsNullOrWhiteSpace(trangThai))
        {
            Where(t => t.TrangThai == TrangThaiTinDang.ChoDuyet);
        }

        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var kw = tuKhoa.Trim().ToLower();
            Where(t => t.PhongTro != null && (
                t.PhongTro.TieuDe.ToLower().Contains(kw) ||
                (t.PhongTro.ChuTro != null && t.PhongTro.ChuTro.HoTen.ToLower().Contains(kw)) ||
                (t.PhongTro.DiaChiChiTiet != null && t.PhongTro.DiaChiChiTiet.ToLower().Contains(kw))
            ));
        }
    }
}

public sealed class TinDangKiemDuyetChiTietSpec : BaseSpecification<Domain.Entities.TinDang>
{
    public TinDangKiemDuyetChiTietSpec(string id)
    {
        EnableSplitQuery();
        Where(t => t.Id == id && !t.IsDeleted);
        Include(t => t.PhongTro!);
        Include("PhongTro.ChuTro");
        Include("PhongTro.KhuVuc");
        Include("PhongTro.TruongHoc");
        Include("PhongTro.DanhSachHinhAnh");
        Include("PhongTro.DanhSachTienIch");
        Include("PhongTro.DanhSachTienIch.TienIch");
    }
}

public sealed class TinDangTrackingSpec : BaseSpecification<Domain.Entities.TinDang>
{
    public TinDangTrackingSpec(string id)
    {
        Where(t => t.Id == id && !t.IsDeleted);
        EnableTracking();
    }
}


using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Specifications;

namespace TroSinhVien.Application.Features.SinhVien.PhanAnh;

public sealed class PhanAnhSinhVienListSpec : BaseSpecification<PhanAnhSuCo>
{
    public PhanAnhSinhVienListSpec(string sinhVienId, TrangThaiPhanAnh? trangThai = null)
    {
        if (trangThai.HasValue)
        {
            Where(p => p.SinhVienId == sinhVienId && !p.IsDeleted && p.TrangThai == trangThai.Value);
        }
        else
        {
            Where(p => p.SinhVienId == sinhVienId && !p.IsDeleted);
        }

        Include(p => p.PhongTro!);
        Include("PhongTro.ChuTro");
        Include(p => p.SinhVien!);
        Include(p => p.DanhSachBinhLuan);
        Include("DanhSachBinhLuan.NguoiGui");

        OrderByDescending(p => p.UpdatedAt ?? p.CreatedAt);
    }
}

public sealed class PhanAnhSinhVienChiTietSpec : BaseSpecification<PhanAnhSuCo>
{
    public PhanAnhSinhVienChiTietSpec(string id, string sinhVienId)
    {
        Where(p => p.Id == id && p.SinhVienId == sinhVienId && !p.IsDeleted);
        Include(p => p.PhongTro!);
        Include("PhongTro.ChuTro");
        Include(p => p.SinhVien!);
        Include(p => p.DanhSachBinhLuan);
        Include("DanhSachBinhLuan.NguoiGui");
    }

    public PhanAnhSinhVienChiTietSpec(string id)
    {
        Where(p => p.Id == id && !p.IsDeleted);
        Include(p => p.PhongTro!);
        Include("PhongTro.ChuTro");
        Include(p => p.SinhVien!);
        Include(p => p.DanhSachBinhLuan);
        Include("DanhSachBinhLuan.NguoiGui");
    }
}

public sealed class PhanAnhSinhVienExistingOpenSpec : BaseSpecification<PhanAnhSuCo>
{
    public PhanAnhSinhVienExistingOpenSpec(string sinhVienId, string phongTroId)
    {
        Where(p => !p.IsDeleted
                   && p.SinhVienId == sinhVienId
                   && p.PhongTroId == phongTroId
                   && p.NoiTiepNhan != "Quản trị viên"
                   && p.TrangThai != TrangThaiPhanAnh.DaGiaiQuyet);

        Include(p => p.PhongTro!);
        Include("PhongTro.ChuTro");
        Include(p => p.SinhVien!);
        Include(p => p.DanhSachBinhLuan);
        Include("DanhSachBinhLuan.NguoiGui");

        OrderByDescending(p => p.UpdatedAt ?? p.CreatedAt);
    }
}

public sealed class PhanAnhSinhVienTrackingSpec : BaseSpecification<PhanAnhSuCo>
{
    public PhanAnhSinhVienTrackingSpec(string id, string sinhVienId)
    {
        Where(p => p.Id == id && p.SinhVienId == sinhVienId && !p.IsDeleted);
        EnableTracking();
    }
}


using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Specifications;

namespace TroSinhVien.Application.Features.SinhVien.LichHen;

public sealed class LichHenSinhVienListSpec : BaseSpecification<YeuCauLienHe>
{
    public LichHenSinhVienListSpec(string sinhVienId)
    {
        Where(y => y.SinhVienId == sinhVienId && !y.Id.StartsWith("YCTP-") && !y.IsDeleted);
        Include(y => y.PhongTro!);
        Include("PhongTro.ChuTro");
        Include("PhongTro.DanhSachHinhAnh");
        OrderByDescending(y => y.CreatedAt);
    }
}

public sealed class LichHenSinhVienTrackingSpec : BaseSpecification<YeuCauLienHe>
{
    public LichHenSinhVienTrackingSpec(string id, string sinhVienId)
    {
        Where(y => y.Id == id && y.SinhVienId == sinhVienId && !y.IsDeleted);
        Include(y => y.PhongTro!);
        EnableTracking();
    }
}

public sealed class LichHenSinhVienAnyTrackingSpec : BaseSpecification<YeuCauLienHe>
{
    public LichHenSinhVienAnyTrackingSpec(string id, string sinhVienId)
    {
        Where(y => y.Id == id && y.SinhVienId == sinhVienId);
        EnableTracking();
    }
}


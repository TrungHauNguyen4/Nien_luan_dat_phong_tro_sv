using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Specifications;

namespace TroSinhVien.Application.Features.Admin.PhanAnh;

public sealed class PhanAnhQuanTriListSpec : BaseSpecification<PhanAnhSuCo>
{
    public PhanAnhQuanTriListSpec()
    {
        Where(p => (p.NoiTiepNhan == "Quản trị viên" || p.TrangThai == TrangThaiPhanAnh.KhieuNaiQuanTri || p.MucDo == MucDoKhanCap.KhanCap) && !p.IsDeleted);
        Include(p => p.PhongTro!);
        Include(p => p.SinhVien!);
        Include(p => p.DanhSachBinhLuan);
        Include("DanhSachBinhLuan.NguoiGui");
        OrderByDescending(p => p.CreatedAt);
    }
}

public sealed class PhanAnhQuanTriTrackingSpec : BaseSpecification<PhanAnhSuCo>
{
    public PhanAnhQuanTriTrackingSpec(string id)
    {
        Where(p => p.Id == id && !p.IsDeleted);
        EnableTracking();
    }
}


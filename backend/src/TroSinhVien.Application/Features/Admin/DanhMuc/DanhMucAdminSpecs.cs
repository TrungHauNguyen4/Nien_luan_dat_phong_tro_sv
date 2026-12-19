using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Specifications;

namespace TroSinhVien.Application.Features.Admin.DanhMuc;

public sealed class KhuVucAdminListSpec : BaseSpecification<KhuVuc>
{
    public KhuVucAdminListSpec()
    {
        OrderBy(k => k.QuanHuyen);
        OrderBy(k => k.TenPhuong);
    }
}

public sealed class TruongHocAdminListSpec : BaseSpecification<TruongHoc>
{
    public TruongHocAdminListSpec()
    {
        OrderBy(t => t.TenTruong);
    }
}

public sealed class TienIchAdminListSpec : BaseSpecification<TienIch>
{
    public TienIchAdminListSpec()
    {
        OrderBy(t => t.TenTienIch);
    }
}


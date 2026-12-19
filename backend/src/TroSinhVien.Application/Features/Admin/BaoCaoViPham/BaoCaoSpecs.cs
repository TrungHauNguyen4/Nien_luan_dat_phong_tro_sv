using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Specifications;

namespace TroSinhVien.Application.Features.Admin.BaoCaoViPham;

public sealed class BaoCaoViPhamAdminListSpec : BaseSpecification<Domain.Entities.BaoCaoViPham>
{
    public BaoCaoViPhamAdminListSpec(bool? daXuLy)
    {
        Where(b => !b.IsDeleted);

        if (daXuLy.HasValue)
        {
            Where(b => b.DaXuLy == daXuLy.Value);
        }

        Include(b => b.PhongTro!);
        Include(b => b.NguoiBaoCao!);

        OrderByDescending(b => b.CreatedAt);
    }
}

public sealed class BaoCaoViPhamTrackingSpec : BaseSpecification<Domain.Entities.BaoCaoViPham>
{
    public BaoCaoViPhamTrackingSpec(string id)
    {
        Where(b => b.Id == id && !b.IsDeleted);
        Include(b => b.PhongTro!);
        EnableTracking();
    }
}

public sealed class TinDangPhongTroTrackingSpec : BaseSpecification<Domain.Entities.TinDang>
{
    public TinDangPhongTroTrackingSpec(string phongTroId)
    {
        Where(t => t.PhongTroId == phongTroId && !t.IsDeleted);
        OrderByDescending(t => t.CreatedAt);
        EnableTracking();
    }
}


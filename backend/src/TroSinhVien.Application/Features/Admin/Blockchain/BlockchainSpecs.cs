using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Specifications;

namespace TroSinhVien.Application.Features.Admin.Blockchain;

public sealed class HopDongBlockchainModerationSpec : BaseSpecification<HopDongThue>
{
    public HopDongBlockchainModerationSpec(string? trangThai)
    {
        Where(h => h.YeuCauNiemPhongBlockchain && !h.IsDeleted);

        if (!string.IsNullOrWhiteSpace(trangThai))
        {
            if (trangThai.Equals("ChoDuyet", StringComparison.OrdinalIgnoreCase))
            {
                Where(h => !h.AdminDaDuyetNiemPhong && !h.DaNiemPhongBlockchain);
            }
            else if (trangThai.Equals("DaDuyet", StringComparison.OrdinalIgnoreCase))
            {
                Where(h => h.AdminDaDuyetNiemPhong && !h.DaNiemPhongBlockchain);
            }
            else if (trangThai.Equals("DaNiemPhong", StringComparison.OrdinalIgnoreCase))
            {
                Where(h => h.DaNiemPhongBlockchain);
            }
        }

        Include(h => h.PhongTro!);
        Include(h => h.ChuTro!);
        Include(h => h.SinhVien!);

        OrderByDescending(h => h.NgayYeuCauNiemPhong ?? h.CreatedAt);
    }
}

public sealed class HopDongBlockchainModerationChiTietSpec : BaseSpecification<HopDongThue>
{
    public HopDongBlockchainModerationChiTietSpec(string id)
    {
        Where(h => h.Id == id && !h.IsDeleted);
        Include(h => h.PhongTro!);
        Include("PhongTro.ChiPhi");
        Include(h => h.ChuTro!);
        Include(h => h.SinhVien!);
        Include(h => h.BienBanBanGiao!);
    }
}

public sealed class HopDongBlockchainTrackingSpec : BaseSpecification<HopDongThue>
{
    public HopDongBlockchainTrackingSpec(string id)
    {
        Where(h => h.Id == id && !h.IsDeleted);
        Include(h => h.PhongTro!);
        Include(h => h.ChuTro!);
        Include(h => h.SinhVien!);
        EnableTracking();
    }
}

public sealed class HopDongBlockchainCaySpec : BaseSpecification<HopDongThue>
{
    public HopDongBlockchainCaySpec()
    {
        Where(h => !h.IsDeleted && (h.DaNiemPhongBlockchain || h.YeuCauNiemPhongBlockchain || (h.ChuTroDaKy && h.DaKySo)));
        Include(h => h.PhongTro!);
        Include(h => h.ChuTro!);
        Include(h => h.SinhVien!);
        OrderByDescending(h => h.NgayAdminDuyetNiemPhong ?? h.NgayYeuCauNiemPhong ?? h.CreatedAt);
    }
}


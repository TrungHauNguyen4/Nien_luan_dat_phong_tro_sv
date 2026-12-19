using Microsoft.EntityFrameworkCore;
using TroSinhVien.Domain.Entities;

namespace TroSinhVien.Application.Common.Interfaces;

/// <summary>
/// Cổng giao tiếp DbContext phục vụ các Use Case trong Application Layer
/// </summary>
public interface IApplicationDbContext
{
    DbSet<NguoiDung> NguoiDungs { get; }
    DbSet<PhongTro> PhongTros { get; }
    DbSet<TruongHoc> TruongHocs { get; }
    DbSet<TienIch> TienIchs { get; }
    DbSet<PhongTroTienIch> PhongTroTienIchs { get; }
    DbSet<HinhAnhPhong> HinhAnhPhongs { get; }
    DbSet<ChiPhiPhong> ChiPhiPhongs { get; }
    DbSet<KhuVuc> KhuVucs { get; }
    DbSet<TinDang> TinDangs { get; }
    DbSet<YeuCauLienHe> YeuCauLienHes { get; }
    DbSet<HopDongThue> HopDongThues { get; }
    DbSet<BienBanBanGiao> BienBanBanGiaos { get; }
    DbSet<PhanAnhSuCo> PhanAnhSuCos { get; }
    DbSet<BinhLuanPhanAnh> BinhLuanPhanAnhs { get; }
    DbSet<BaoCaoViPham> BaoCaoViPhams { get; }
    DbSet<PhongTroYeuThich> PhongTroYeuThichs { get; }
    DbSet<DanhGiaPhongTro> DanhGiaPhongTros { get; }
    DbSet<HoaDonTienTro> HoaDonTienTros { get; }
    DbSet<ThongBaoXomTro> ThongBaoXomTros { get; }
    DbSet<ThongBaoNguoiDung> ThongBaoNguoiDungs { get; }
    DbSet<ThongBaoXomTroDaDoc> ThongBaoXomTroDaDocs { get; }
    DbSet<CaiDatThongBao> CaiDatThongBaos { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

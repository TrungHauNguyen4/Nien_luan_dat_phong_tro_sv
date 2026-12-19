using Microsoft.EntityFrameworkCore;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Common;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Interfaces;

namespace TroSinhVien.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext, IApplicationDbContext, IUnitOfWork
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<NguoiDung> NguoiDungs => Set<NguoiDung>();
    public DbSet<PhongTro> PhongTros => Set<PhongTro>();
    public DbSet<TruongHoc> TruongHocs => Set<TruongHoc>();
    public DbSet<TienIch> TienIchs => Set<TienIch>();
    public DbSet<PhongTroTienIch> PhongTroTienIchs => Set<PhongTroTienIch>();
    public DbSet<HinhAnhPhong> HinhAnhPhongs => Set<HinhAnhPhong>();
    public DbSet<ChiPhiPhong> ChiPhiPhongs => Set<ChiPhiPhong>();
    public DbSet<KhuVuc> KhuVucs => Set<KhuVuc>();
    public DbSet<TinDang> TinDangs => Set<TinDang>();
    public DbSet<YeuCauLienHe> YeuCauLienHes => Set<YeuCauLienHe>();
    public DbSet<HopDongThue> HopDongThues => Set<HopDongThue>();
    public DbSet<BienBanBanGiao> BienBanBanGiaos => Set<BienBanBanGiao>();
    public DbSet<PhanAnhSuCo> PhanAnhSuCos => Set<PhanAnhSuCo>();
    public DbSet<BinhLuanPhanAnh> BinhLuanPhanAnhs => Set<BinhLuanPhanAnh>();
    public DbSet<BaoCaoViPham> BaoCaoViPhams => Set<BaoCaoViPham>();
    public DbSet<PhongTroYeuThich> PhongTroYeuThichs => Set<PhongTroYeuThich>();
    public DbSet<DanhGiaPhongTro> DanhGiaPhongTros => Set<DanhGiaPhongTro>();
    public DbSet<HoaDonTienTro> HoaDonTienTros => Set<HoaDonTienTro>();
    public DbSet<ThongBaoXomTro> ThongBaoXomTros => Set<ThongBaoXomTro>();
    public DbSet<ThongBaoNguoiDung> ThongBaoNguoiDungs => Set<ThongBaoNguoiDung>();
    public DbSet<ThongBaoXomTroDaDoc> ThongBaoXomTroDaDocs => Set<ThongBaoXomTroDaDoc>();
    public DbSet<CaiDatThongBao> CaiDatThongBaos => Set<CaiDatThongBao>();

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Tự động gán CreatedAt / UpdatedAt cho các thực thể Auditable
        var entries = ChangeTracker.Entries<AuditableEntity>();
        foreach (var entry in entries)
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = DateTime.UtcNow;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = DateTime.UtcNow;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }

    public async Task ExecuteSerializableAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default)
    {
        if (Database.CurrentTransaction != null)
        {
            await action(cancellationToken);
            return;
        }

        await using var tx = await Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
        await action(cancellationToken);
        await tx.CommitAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 1. Cấu hình bảng NguoiDung
        modelBuilder.Entity<NguoiDung>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasMaxLength(50);
            b.Property(x => x.HoTen).HasMaxLength(150).IsRequired();
            b.Property(x => x.Email).HasMaxLength(150).IsRequired();
            b.HasIndex(x => x.Email).IsUnique();
            b.Property(x => x.SoDienThoai).HasMaxLength(20);
            b.Property(x => x.SoCccd).HasMaxLength(20);
            b.Property(x => x.MaOtpQuenMatKhau).HasMaxLength(10);
            b.Property(x => x.GioiTinh).HasMaxLength(10);
            b.Property(x => x.TenNhaTro).HasMaxLength(150);
            b.Property(x => x.SoTaiKhoanNganHang).HasMaxLength(50);
            b.Property(x => x.TenNganHang).HasMaxLength(100);
            b.Property(x => x.TenChuTaiKhoan).HasMaxLength(150);
        });

        // 2. Cấu hình bảng PhongTro
        modelBuilder.Entity<PhongTro>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasMaxLength(50);
            b.Property(x => x.MaPhong).HasMaxLength(50).IsRequired();
            b.HasIndex(x => new { x.ChuTroId, x.MaPhong }).IsUnique();
            b.Property(x => x.TieuDe).HasMaxLength(250).IsRequired();
            b.Property(x => x.LoaiPhong).HasMaxLength(50).IsRequired();
            b.Property(x => x.GiaThue).HasColumnType("decimal(18, 2)");
            b.Property(x => x.TienCoc).HasColumnType("decimal(18, 2)");

            // Cột tọa độ địa lý SQL Server Spatial (geography 4326)
            b.Property(x => x.ToaDo).HasColumnType("geography");

            // Quan hệ với Chủ trọ
            b.HasOne(x => x.ChuTro)
                .WithMany(u => u.DanhSachPhongTro)
                .HasForeignKey(x => x.ChuTroId)
                .OnDelete(DeleteBehavior.Restrict);

            // Quan hệ với Khu vực
            b.HasOne(x => x.KhuVuc)
                .WithMany(k => k.DanhSachPhongTro)
                .HasForeignKey(x => x.KhuVucId)
                .OnDelete(DeleteBehavior.SetNull);

            // Quan hệ với Trường học gần nhất
            b.HasOne(x => x.TruongHoc)
                .WithMany(s => s.DanhSachPhongTro)
                .HasForeignKey(x => x.TruongHocId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // 3. Cấu hình bảng ChiPhiPhong (1 - 1 với PhongTro)
        modelBuilder.Entity<ChiPhiPhong>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasMaxLength(50);
            b.Property(x => x.GiaDienKwh).HasColumnType("decimal(18, 2)");
            b.Property(x => x.GiaNuocKhoi).HasColumnType("decimal(18, 2)");
            b.Property(x => x.PhiInternetThang).HasColumnType("decimal(18, 2)");
            b.Property(x => x.PhiDichVuThang).HasColumnType("decimal(18, 2)");

            b.HasOne(x => x.PhongTro)
                .WithOne(p => p.ChiPhi)
                .HasForeignKey<ChiPhiPhong>(x => x.PhongTroId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // 4. Cấu hình bảng TruongHoc
        modelBuilder.Entity<TruongHoc>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasMaxLength(50);
            b.Property(x => x.TenTruong).HasMaxLength(200).IsRequired();
            b.Property(x => x.TenVietTat).HasMaxLength(50).IsRequired();
            b.Property(x => x.ToaDo).HasColumnType("geography");
        });

        // 5. Cấu hình bảng TienIch & PhongTroTienIch
        modelBuilder.Entity<TienIch>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasMaxLength(50);
            b.Property(x => x.MaTienIch).HasMaxLength(50).IsRequired();
            b.HasIndex(x => x.MaTienIch).IsUnique();
        });

        modelBuilder.Entity<PhongTroTienIch>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasMaxLength(50);

            b.HasOne(x => x.PhongTro)
                .WithMany(p => p.DanhSachTienIch)
                .HasForeignKey(x => x.PhongTroId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(x => x.TienIch)
                .WithMany(t => t.DanhSachPhongTroTienIch)
                .HasForeignKey(x => x.TienIchId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // 6. Cấu hình HinhAnhPhong
        modelBuilder.Entity<HinhAnhPhong>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasMaxLength(50);
            b.Property(x => x.DuongDanAnh).HasMaxLength(500).IsRequired();

            b.HasOne(x => x.PhongTro)
                .WithMany(p => p.DanhSachHinhAnh)
                .HasForeignKey(x => x.PhongTroId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // 7. Cấu hình TinDang
        modelBuilder.Entity<TinDang>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasMaxLength(50);

            b.HasOne(x => x.PhongTro)
                .WithMany(p => p.DanhSachTinDang)
                .HasForeignKey(x => x.PhongTroId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // 8. Cấu hình YeuCauLienHe
        modelBuilder.Entity<YeuCauLienHe>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasMaxLength(50);
            b.Property(x => x.HoTenNguoiLienHe).HasMaxLength(150).IsRequired();
            b.Property(x => x.SoDienThoai).HasMaxLength(20).IsRequired();

            b.HasOne(x => x.PhongTro)
                .WithMany(p => p.DanhSachYeuCauLienHe)
                .HasForeignKey(x => x.PhongTroId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(x => x.SinhVien)
                .WithMany(u => u.DanhSachYeuCauLienHe)
                .HasForeignKey(x => x.SinhVienId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // 9. Cấu hình HopDongThue & BienBanBanGiao
        modelBuilder.Entity<HopDongThue>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasMaxLength(50);
            b.Property(x => x.MaHopDong).HasMaxLength(50).IsRequired();
            b.Property(x => x.GiaThueThang).HasColumnType("decimal(18, 2)");
            b.Property(x => x.TienDatCoc).HasColumnType("decimal(18, 2)");
            b.Property(x => x.DonGiaDienThoaThuan).HasColumnType("decimal(18, 2)");
            b.Property(x => x.DonGiaNuocThoaThuan).HasColumnType("decimal(18, 2)");
            b.Property(x => x.DuongDanFilePdf).HasColumnType("nvarchar(max)");
            b.Property(x => x.ThanhLyMetadataJson).HasColumnType("nvarchar(max)");
            b.Property(x => x.NguoiDuyetNiemPhongId).HasMaxLength(50);
            b.Property(x => x.BlockchainTxHash).HasMaxLength(100);
            b.Property(x => x.BlockchainDataHash).HasMaxLength(100);
            b.Property(x => x.BlockchainSigner).HasMaxLength(100);
            b.Property(x => x.BlockchainNetwork).HasMaxLength(100);
            b.HasIndex(x => x.BlockchainDataHash);

            b.HasOne(x => x.PhongTro)
                .WithMany(p => p.DanhSachHopDongThue)
                .HasForeignKey(x => x.PhongTroId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasOne(x => x.SinhVien)
                .WithMany(u => u.DanhSachHopDongThue)
                .HasForeignKey(x => x.SinhVienId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasOne(x => x.ChuTro)
                .WithMany()
                .HasForeignKey(x => x.ChuTroId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BienBanBanGiao>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasMaxLength(50);

            b.HasOne(x => x.HopDongThue)
                .WithOne(h => h.BienBanBanGiao)
                .HasForeignKey<BienBanBanGiao>(x => x.HopDongThueId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // 10. Cấu hình PhanAnhSuCo & BinhLuanPhanAnh
        modelBuilder.Entity<PhanAnhSuCo>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasMaxLength(50);
            b.Property(x => x.MaPhieu).HasMaxLength(50).IsRequired();
            b.Property(x => x.TieuDe).HasMaxLength(250).IsRequired();

            b.HasOne(x => x.PhongTro)
                .WithMany(p => p.DanhSachPhanAnhSuCo)
                .HasForeignKey(x => x.PhongTroId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(x => x.SinhVien)
                .WithMany(u => u.DanhSachPhanAnhSuCo)
                .HasForeignKey(x => x.SinhVienId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BinhLuanPhanAnh>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasMaxLength(50);

            b.HasOne(x => x.PhanAnhSuCo)
                .WithMany(p => p.DanhSachBinhLuan)
                .HasForeignKey(x => x.PhanAnhSuCoId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(x => x.NguoiGui)
                .WithMany()
                .HasForeignKey(x => x.NguoiGuiId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // 11. Cấu hình BaoCaoViPham
        modelBuilder.Entity<BaoCaoViPham>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasMaxLength(50);
            b.Property(x => x.LyDo).HasMaxLength(250).IsRequired();

            b.HasOne(x => x.PhongTro)
                .WithMany()
                .HasForeignKey(x => x.PhongTroId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(x => x.NguoiBaoCao)
                .WithMany()
                .HasForeignKey(x => x.NguoiBaoCaoId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // 12. Cấu hình PhongTroYeuThich
        modelBuilder.Entity<PhongTroYeuThich>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasMaxLength(50);
            b.Property(x => x.SinhVienId).HasMaxLength(50).IsRequired();
            b.Property(x => x.PhongTroId).HasMaxLength(50).IsRequired();

            b.HasIndex(x => new { x.SinhVienId, x.PhongTroId })
                .IsUnique()
                .HasDatabaseName("UQ_PhongTroYeuThich");

            b.HasOne(x => x.SinhVien)
                .WithMany(u => u.DanhSachPhongTroYeuThich)
                .HasForeignKey(x => x.SinhVienId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(x => x.PhongTro)
                .WithMany(p => p.DanhSachYeuThich)
                .HasForeignKey(x => x.PhongTroId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // 13. Cấu hình DanhGiaPhongTro
        modelBuilder.Entity<DanhGiaPhongTro>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasMaxLength(50);
            b.Property(x => x.TieuDe).HasMaxLength(250);
            b.Property(x => x.NoiDung).HasMaxLength(1500).IsRequired();

            b.HasOne(x => x.PhongTro)
                .WithMany(p => p.DanhSachDanhGia)
                .HasForeignKey(x => x.PhongTroId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(x => x.SinhVien)
                .WithMany(u => u.DanhSachDanhGia)
                .HasForeignKey(x => x.SinhVienId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // 14. Cấu hình HoaDonTienTro
        modelBuilder.Entity<HoaDonTienTro>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasMaxLength(50);
            b.Property(x => x.MaHoaDon).HasMaxLength(50).IsRequired();
            b.Property(x => x.TienPhong).HasColumnType("decimal(18, 2)");
            b.Property(x => x.DonGiaDien).HasColumnType("decimal(18, 2)");
            b.Property(x => x.TienDien).HasColumnType("decimal(18, 2)");
            b.Property(x => x.DonGiaNuoc).HasColumnType("decimal(18, 2)");
            b.Property(x => x.TienNuoc).HasColumnType("decimal(18, 2)");
            b.Property(x => x.PhiInternet).HasColumnType("decimal(18, 2)");
            b.Property(x => x.PhiDichVuRac).HasColumnType("decimal(18, 2)");
            b.Property(x => x.ChiPhiPhatSinhKhac).HasColumnType("decimal(18, 2)");
            b.Property(x => x.TongTien).HasColumnType("decimal(18, 2)");

            b.HasOne(x => x.HopDongThue)
                .WithMany(h => h.DanhSachHoaDon)
                .HasForeignKey(x => x.HopDongThueId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasOne(x => x.PhongTro)
                .WithMany(p => p.DanhSachHoaDon)
                .HasForeignKey(x => x.PhongTroId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasOne(x => x.SinhVien)
                .WithMany(u => u.DanhSachHoaDon)
                .HasForeignKey(x => x.SinhVienId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // 15. Cấu hình ThongBaoXomTro
        modelBuilder.Entity<ThongBaoXomTro>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasMaxLength(50);
            b.Property(x => x.TieuDe).HasMaxLength(250).IsRequired();
            b.Property(x => x.NoiDung).HasMaxLength(4000).IsRequired();
            b.Property(x => x.HinhAnh).HasMaxLength(1000);
            b.Property(x => x.LoaiThongBao).HasMaxLength(50);
            b.Property(x => x.MucDoUuTien).HasMaxLength(50);

            b.HasIndex(x => new { x.ChuTroId, x.IsDeleted, x.GhimDauTrang, x.CreatedAt });

            b.HasOne(x => x.ChuTro)
                .WithMany(u => u.DanhSachThongBao)
                .HasForeignKey(x => x.ChuTroId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasOne(x => x.PhongTro)
                .WithMany(p => p.DanhSachThongBao)
                .HasForeignKey(x => x.PhongTroId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // 16. Cấu hình ThongBaoNguoiDung
        modelBuilder.Entity<ThongBaoNguoiDung>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasMaxLength(50);
            b.Property(x => x.NguoiNhanId).HasMaxLength(50).IsRequired();
            b.Property(x => x.Loai).HasMaxLength(50).IsRequired();
            b.Property(x => x.TieuDe).HasMaxLength(250).IsRequired();
            b.Property(x => x.NoiDung).HasMaxLength(1000).IsRequired();
            b.Property(x => x.DuongDan).HasMaxLength(500);
            b.Property(x => x.ThamChieuId).HasMaxLength(100);

            b.HasIndex(x => new { x.NguoiNhanId, x.DaDoc, x.CreatedAt });

            b.HasOne(x => x.NguoiNhan)
                .WithMany()
                .HasForeignKey(x => x.NguoiNhanId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // 17. Cấu hình ThongBaoXomTroDaDoc
        modelBuilder.Entity<ThongBaoXomTroDaDoc>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasMaxLength(50);
            b.Property(x => x.ThongBaoId).HasMaxLength(50).IsRequired();
            b.Property(x => x.SinhVienId).HasMaxLength(50).IsRequired();

            b.HasIndex(x => new { x.ThongBaoId, x.SinhVienId }).IsUnique();

            b.HasOne(x => x.ThongBao)
                .WithMany()
                .HasForeignKey(x => x.ThongBaoId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(x => x.SinhVien)
                .WithMany()
                .HasForeignKey(x => x.SinhVienId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // 18. Cấu hình CaiDatThongBao
        modelBuilder.Entity<CaiDatThongBao>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasMaxLength(50);
            b.Property(x => x.NguoiDungId).HasMaxLength(50).IsRequired();

            b.HasIndex(x => x.NguoiDungId).IsUnique();

            b.HasOne(x => x.NguoiDung)
                .WithMany()
                .HasForeignKey(x => x.NguoiDungId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}

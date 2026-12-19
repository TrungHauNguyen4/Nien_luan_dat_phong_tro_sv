using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;
using TroSinhVien.Domain.Specifications;
using NguoiDungEntity = TroSinhVien.Domain.Entities.NguoiDung;
using PhongTroEntity = TroSinhVien.Domain.Entities.PhongTro;
using TinDangEntity = TroSinhVien.Domain.Entities.TinDang;
using BaoCaoViPhamEntity = TroSinhVien.Domain.Entities.BaoCaoViPham;
using PhanAnhSuCoEntity = TroSinhVien.Domain.Entities.PhanAnhSuCo;

namespace TroSinhVien.Application.Features.Admin.Dashboard;

public record LayThongKeAdminDashboardQuery : IRequest<AdminDashboardDto>;

public class LayThongKeAdminDashboardQueryHandler : IRequestHandler<LayThongKeAdminDashboardQuery, AdminDashboardDto>
{
    private readonly IRepository<NguoiDungEntity> _userRepo;
    private readonly IRepository<PhongTroEntity> _phongRepo;
    private readonly IRepository<TinDangEntity> _tinDangRepo;
    private readonly IRepository<BaoCaoViPhamEntity> _baoCaoRepo;
    private readonly IRepository<PhanAnhSuCoEntity> _phanAnhRepo;

    public LayThongKeAdminDashboardQueryHandler(
        IRepository<NguoiDungEntity> userRepo,
        IRepository<PhongTroEntity> phongRepo,
        IRepository<TinDangEntity> tinDangRepo,
        IRepository<BaoCaoViPhamEntity> baoCaoRepo,
        IRepository<PhanAnhSuCoEntity> phanAnhRepo)
    {
        _userRepo = userRepo;
        _phongRepo = phongRepo;
        _tinDangRepo = tinDangRepo;
        _baoCaoRepo = baoCaoRepo;
        _phanAnhRepo = phanAnhRepo;
    }

    public async Task<AdminDashboardDto> Handle(LayThongKeAdminDashboardQuery request, CancellationToken cancellationToken)
    {
        var tongNguoiDung = await _userRepo.CountAsync(new SpecCount<NguoiDungEntity>(u => !u.IsDeleted), cancellationToken);
        var soSinhVien = await _userRepo.CountAsync(new SpecCount<NguoiDungEntity>(u => u.VaiTro == VaiTroNguoiDung.SinhVien && !u.IsDeleted), cancellationToken);
        var soChuTro = await _userRepo.CountAsync(new SpecCount<NguoiDungEntity>(u => u.VaiTro == VaiTroNguoiDung.ChuTro && !u.IsDeleted), cancellationToken);
        var tongPhongTro = await _phongRepo.CountAsync(new SpecCount<PhongTroEntity>(p => !p.IsDeleted), cancellationToken);

        var soTinDangHienThi = await _tinDangRepo.CountAsync(new SpecCount<TinDangEntity>(t => t.TrangThai == TrangThaiTinDang.DangHienThi && !t.IsDeleted), cancellationToken);
        var soTinDangChoDuyet = await _tinDangRepo.CountAsync(new SpecCount<TinDangEntity>(t => t.TrangThai == TrangThaiTinDang.ChoDuyet && !t.IsDeleted), cancellationToken);
        var soBaoCaoChuaXuLy = await _baoCaoRepo.CountAsync(new SpecCount<BaoCaoViPhamEntity>(b => !b.DaXuLy && !b.IsDeleted), cancellationToken);
        var soPhanAnhKhanCap = await _phanAnhRepo.CountAsync(new SpecCount<PhanAnhSuCoEntity>(p => p.MucDo == MucDoKhanCap.KhanCap && p.TrangThai != TrangThaiPhanAnh.DaGiaiQuyet && !p.IsDeleted), cancellationToken);

        // Biểu đồ tăng trưởng 6 tháng
        var bieuDo = new List<AdminBieuDoItemDto>();
        var now = DateTime.UtcNow;
        for (int i = 5; i >= 0; i--)
        {
            var date = now.AddMonths(-i);
            var m = date.Month;
            var y = date.Year;
            var countTin = await _tinDangRepo.CountAsync(new SpecCount<TinDangEntity>(t => t.CreatedAt.Month == m && t.CreatedAt.Year == y && !t.IsDeleted), cancellationToken);
            var countUser = await _userRepo.CountAsync(new SpecCount<NguoiDungEntity>(u => u.CreatedAt.Month == m && u.CreatedAt.Year == y && !u.IsDeleted), cancellationToken);
            bieuDo.Add(new AdminBieuDoItemDto
            {
                Thang = $"T{m:00}/{y}",
                SoTinDangMoi = countTin,
                SoNguoiDungMoi = countUser
            });
        }

        // 5 Tin đăng chờ duyệt gần nhất
        var tinChoDuyet = await _tinDangRepo.ListAsync(new TinDangChoDuyetTop5Spec(), cancellationToken);

        // 5 Báo cáo vi phạm gần nhất
        var baoCaoMoi = await _baoCaoRepo.ListAsync(new BaoCaoViPhamChuaXuLyTop5Spec(), cancellationToken);

        return new AdminDashboardDto
        {
            TongNguoiDung = tongNguoiDung,
            SoSinhVien = soSinhVien,
            SoChuTro = soChuTro,
            TongPhongTro = tongPhongTro,
            SoTinDangDangHienThi = soTinDangHienThi,
            SoTinDangChoDuyet = soTinDangChoDuyet,
            SoBaoCaoChuaXuLy = soBaoCaoChuaXuLy,
            SoPhanAnhKhanCap = soPhanAnhKhanCap,
            BieuDoTangTruong = bieuDo,
            TinDangChoDuyetGanDay = tinChoDuyet.Select(AdminCommon.MapToTinDangDto).ToList(),
            BaoCaoViPhamGanDay = baoCaoMoi.Select(AdminCommon.MapToBaoCaoDto).ToList()
        };
    }
}

internal sealed class SpecCount<T> : BaseSpecification<T> where T : class
{
    public SpecCount(System.Linq.Expressions.Expression<Func<T, bool>> criteria)
    {
        Where(criteria);
    }
}

internal sealed class TinDangChoDuyetTop5Spec : BaseSpecification<TinDangEntity>
{
    public TinDangChoDuyetTop5Spec()
    {
        Where(t => t.TrangThai == TrangThaiTinDang.ChoDuyet && !t.IsDeleted);
        Include(t => t.PhongTro!);
        Include("PhongTro.ChuTro");
        Include("PhongTro.KhuVuc");
        Include("PhongTro.TruongHoc");
        Include("PhongTro.DanhSachHinhAnh");
        Include("PhongTro.DanhSachTienIch");
        Include("PhongTro.DanhSachTienIch.TienIch");
        OrderByDescending(t => t.CreatedAt);
        ApplyPaging(0, 5);
    }
}

internal sealed class BaoCaoViPhamChuaXuLyTop5Spec : BaseSpecification<BaoCaoViPhamEntity>
{
    public BaoCaoViPhamChuaXuLyTop5Spec()
    {
        Where(b => !b.DaXuLy && !b.IsDeleted);
        Include(b => b.PhongTro!);
        Include(b => b.NguoiBaoCao!);
        OrderByDescending(b => b.CreatedAt);
        ApplyPaging(0, 5);
    }
}

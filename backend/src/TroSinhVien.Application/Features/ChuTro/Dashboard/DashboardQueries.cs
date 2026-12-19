using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;
using PhongTroEntity = TroSinhVien.Domain.Entities.PhongTro;
using TinDangEntity = TroSinhVien.Domain.Entities.TinDang;

namespace TroSinhVien.Application.Features.ChuTro.Dashboard;

public record LayThongKeDashboardQuery(string? Ky = "thang") : IRequest<ChuTroDashboardDto>;

public class LayThongKeDashboardQueryHandler : IRequestHandler<LayThongKeDashboardQuery, ChuTroDashboardDto>
{
    private readonly IRepository<PhongTroEntity> _phongRepo;
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IRepository<TinDangEntity> _tinDangRepo;
    private readonly IRepository<YeuCauLienHe> _yeuCauRepo;
    private readonly ICurrentUserService _currentUser;

    public LayThongKeDashboardQueryHandler(
        IRepository<PhongTroEntity> phongRepo,
        IRepository<HopDongThue> hopDongRepo,
        IRepository<TinDangEntity> tinDangRepo,
        IRepository<YeuCauLienHe> yeuCauRepo,
        ICurrentUserService currentUser)
    {
        _phongRepo = phongRepo;
        _hopDongRepo = hopDongRepo;
        _tinDangRepo = tinDangRepo;
        _yeuCauRepo = yeuCauRepo;
        _currentUser = currentUser;
    }

    public async Task<ChuTroDashboardDto> Handle(LayThongKeDashboardQuery request, CancellationToken cancellationToken)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);

        var allPhongs = await _phongRepo.ListAsync(new PhongTroChuTroDashboardSpec(chuTroId), cancellationToken);
        var tongSoPhong = allPhongs.Count;

        var allHopDongs = await _hopDongRepo.ListAsync(new HopDongChuTroDashboardSpec(chuTroId), cancellationToken);
        var queryHopDongsHieuLuc = allHopDongs
            .Where(h => h.TrangThai == TrangThaiHopDong.DaKy && h.NgayKetThuc >= DateTime.UtcNow)
            .ToList();

        var phongDangCoKhachIds = queryHopDongsHieuLuc.Select(h => h.PhongTroId).Distinct().ToHashSet();

        var soPhongDaThue = allPhongs.Count(p => phongDangCoKhachIds.Contains(p.Id) || p.TrangThai == TrangThaiPhong.DaChoThue);
        var soPhongDangSuaChua = allPhongs.Count(p => p.TrangThai == TrangThaiPhong.DangSuaChua);
        var soPhongTrong = Math.Max(0, tongSoPhong - soPhongDaThue - soPhongDangSuaChua);

        double tyLeLapDay = tongSoPhong > 0 ? Math.Round(((double)soPhongDaThue / tongSoPhong) * 100.0, 1) : 0;

        decimal doanhThuThangHienTai = queryHopDongsHieuLuc.Sum(h => h.GiaThueThang);
        decimal doanhThuTiemNang = allPhongs.Sum(p => p.GiaThue);

        decimal doanhThuTheoKy = doanhThuThangHienTai;
        var kyLower = (request.Ky ?? "thang").Trim().ToLower();
        if (kyLower == "quy" || kyLower == "quarter")
        {
            doanhThuTheoKy = doanhThuThangHienTai * 3;
        }
        else if (kyLower == "nam" || kyLower == "year")
        {
            var nowUtc = DateTime.UtcNow;
            var soThangTrongNam = nowUtc.Month;
            doanhThuTheoKy = doanhThuThangHienTai * soThangTrongNam;
        }

        var allTinDangs = await _tinDangRepo.ListAsync(new TinDangChuTroDashboardSpec(chuTroId), cancellationToken);
        var soTinDangHienThi = allTinDangs.Count(t => t.TrangThai == TrangThaiTinDang.DangHienThi);
        var soTinDangChoDuyet = allTinDangs.Count(t => t.TrangThai == TrangThaiTinDang.ChoDuyet);
        var sevenDaysLater = DateTime.UtcNow.AddDays(7);
        var soTinSapHetHan = allTinDangs.Count(t => t.TrangThai == TrangThaiTinDang.DangHienThi && t.NgayHetHan != null && t.NgayHetHan <= sevenDaysLater);

        var allYeuCaus = await _yeuCauRepo.ListAsync(new YeuCauLienHeChuTroDashboardSpec(chuTroId), cancellationToken);
        var soYeuCauMoi = allYeuCaus.Count(y => y.TrangThai == TrangThaiLienHe.Moi);

        // 5 Yêu cầu mới nhất
        var yeuCausMoiNhat = await _yeuCauRepo.ListAsync(new YeuCauLienHeMoiNhatSpec(chuTroId, 5), cancellationToken);
        var danhSachYeuCauMoiNhat = yeuCausMoiNhat.Select(y => new YeuCauLienHeChuTroDto
        {
            Id = y.Id,
            PhongTroId = y.PhongTroId,
            TieuDePhong = y.PhongTro != null ? y.PhongTro.TieuDe : "",
            HinhAnhPhong = y.PhongTro != null
                ? y.PhongTro.DanhSachHinhAnh?.OrderByDescending(h => h.LaAnhChinh).ThenBy(h => h.ThuTuHienThi).Select(h => h.DuongDanAnh).FirstOrDefault()
                : null,
            HoTenNguoiLienHe = y.HoTenNguoiLienHe,
            SoDienThoai = y.SoDienThoai,
            Email = y.Email,
            TruongHoacNgheNghiep = y.TruongHoacNgheNghiep,
            KhungGioLienHe = y.KhungGioLienHe,
            NgayDuKienDonVao = y.NgayDuKienDonVao,
            SoNguoiO = y.SoNguoiO,
            LoiNhan = y.LoiNhan,
            TrangThai = y.TrangThai,
            ThoiGianHenChinhThuc = y.ThoiGianHenChinhThuc,
            ChuTroDaXacNhanLich = y.ChuTroDaXacNhanLich,
            SinhVienDaXacNhanLich = y.SinhVienDaXacNhanLich,
            ThoiGianSinhVienXacNhan = y.ThoiGianSinhVienXacNhan,
            GhiChuNoiBoChuTro = y.GhiChuNoiBoChuTro,
            NgayGui = y.CreatedAt
        }).ToList();

        // 5 Phòng gần đây
        var phongsGanDay = await _phongRepo.ListAsync(new PhongTroChuTroGanDaySpec(chuTroId, 5), cancellationToken);
        var danhSachPhongGanDay = phongsGanDay.Select(p => new PhongTroChuTroSummaryDto
        {
            Id = p.Id,
            MaPhong = p.MaPhong,
            TieuDe = p.TieuDe,
            LoaiPhong = p.LoaiPhong,
            GiaThue = p.GiaThue,
            DienTich = p.DienTich,
            DiaChiChiTiet = p.DiaChiChiTiet,
            TenPhuong = p.KhuVuc != null ? p.KhuVuc.TenPhuong : null,
            QuanHuyen = p.KhuVuc != null ? p.KhuVuc.QuanHuyen : null,
            TrangThaiPhong = p.TrangThai,
            TrangThaiTinDang = p.DanhSachTinDang != null ? p.DanhSachTinDang.OrderByDescending(t => t.CreatedAt).Select(t => (TrangThaiTinDang?)t.TrangThai).FirstOrDefault() : null,
            LuotXem = p.LuotXem,
            HinhAnhChinh = p.DanhSachHinhAnh?.Where(h => h.LaAnhChinh).Select(h => h.DuongDanAnh).FirstOrDefault(),
            NgayTao = p.CreatedAt,
            NgayHetHanTin = p.DanhSachTinDang != null ? p.DanhSachTinDang.OrderByDescending(t => t.CreatedAt).Select(t => t.NgayHetHan).FirstOrDefault() : null
        }).ToList();

        // Biểu đồ 6 tháng
        var now = DateTime.UtcNow;
        var bieuDo = new List<BieuDoDoanhThuItemDto>();
        var tongLuotXemPhong = allPhongs.Sum(p => p.LuotXem);

        for (int i = 5; i >= 0; i--)
        {
            var targetMonth = now.AddMonths(-i);
            var startOfMonth = new DateTime(targetMonth.Year, targetMonth.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var endOfMonth = startOfMonth.AddMonths(1).AddTicks(-1);
            var label = $"T{targetMonth.Month:D2}";

            var doanhThuThang = allHopDongs
                .Where(h => (h.TrangThai == TrangThaiHopDong.DaKy || (h.TrangThai == TrangThaiHopDong.DaChamDut && h.UpdatedAt >= startOfMonth))
                    && h.NgayBatDau <= endOfMonth
                    && h.NgayKetThuc >= startOfMonth)
                .Sum(h => h.GiaThueThang);

            var soYeuCauThang = allYeuCaus
                .Count(y => y.CreatedAt >= startOfMonth && y.CreatedAt <= endOfMonth);

            int luotXemThang = 0;
            if (tongLuotXemPhong > 0)
            {
                luotXemThang = (i == 0)
                    ? Math.Max(soYeuCauThang * 3, (int)Math.Ceiling(tongLuotXemPhong * 0.4))
                    : Math.Max(soYeuCauThang * 2, (int)Math.Round(tongLuotXemPhong * (0.6 / 5)));
            }

            bieuDo.Add(new BieuDoDoanhThuItemDto
            {
                ThangNam = label,
                DoanhThu = doanhThuThang,
                LuotXem = luotXemThang,
                SoYeuCau = soYeuCauThang
            });
        }

        return new ChuTroDashboardDto
        {
            TongSoPhong = tongSoPhong,
            SoPhongTrong = soPhongTrong,
            SoPhongDaThue = soPhongDaThue,
            SoPhongDangSuaChua = soPhongDangSuaChua,
            TyLeLapDayPhanTram = tyLeLapDay,
            DoanhThuUocTinhThang = doanhThuTheoKy,
            DoanhThuTiemNang = doanhThuTiemNang,
            SoTinDangHienThi = soTinDangHienThi,
            SoTinDangChoDuyet = soTinDangChoDuyet,
            SoTinSapHetHan = soTinSapHetHan,
            SoYeuCauMoi = soYeuCauMoi,
            DanhSachYeuCauMoiNhat = danhSachYeuCauMoiNhat,
            DanhSachPhongGanDay = danhSachPhongGanDay,
            BieuDo6Thang = bieuDo
        };
    }
}

public record LayThongKeChiTietQuery(string? Ky = "thang") : IRequest<ThongKeChiTietChuTroDto>;

public class LayThongKeChiTietQueryHandler : IRequestHandler<LayThongKeChiTietQuery, ThongKeChiTietChuTroDto>
{
    private readonly IRepository<PhongTroEntity> _phongRepo;
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IRepository<HoaDonTienTro> _hoaDonRepo;
    private readonly IRepository<YeuCauLienHe> _yeuCauRepo;
    private readonly ICurrentUserService _currentUser;

    public LayThongKeChiTietQueryHandler(
        IRepository<PhongTroEntity> phongRepo,
        IRepository<HopDongThue> hopDongRepo,
        IRepository<HoaDonTienTro> hoaDonRepo,
        IRepository<YeuCauLienHe> yeuCauRepo,
        ICurrentUserService currentUser)
    {
        _phongRepo = phongRepo;
        _hopDongRepo = hopDongRepo;
        _hoaDonRepo = hoaDonRepo;
        _yeuCauRepo = yeuCauRepo;
        _currentUser = currentUser;
    }

    public async Task<ThongKeChiTietChuTroDto> Handle(LayThongKeChiTietQuery request, CancellationToken cancellationToken)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);

        var allPhongs = await _phongRepo.ListAsync(new PhongTroChuTroChiTietStatsSpec(chuTroId), cancellationToken);
        var tongSoPhong = allPhongs.Count;

        var allHopDongs = await _hopDongRepo.ListAsync(new HopDongChuTroDashboardSpec(chuTroId), cancellationToken);

        var phongDangCoKhachIds = allHopDongs
            .Where(h => h.TrangThai == TrangThaiHopDong.DaKy && h.NgayKetThuc >= DateTime.UtcNow)
            .Select(h => h.PhongTroId)
            .Distinct()
            .ToHashSet();

        var soPhongDaThue = allPhongs.Count(p => phongDangCoKhachIds.Contains(p.Id) || p.TrangThai == TrangThaiPhong.DaChoThue);
        var soPhongDangSuaChua = allPhongs.Count(p => p.TrangThai == TrangThaiPhong.DangSuaChua);
        var soPhongTrong = Math.Max(0, tongSoPhong - soPhongDaThue - soPhongDangSuaChua);

        double tyLeLapDay = tongSoPhong > 0 ? Math.Round(((double)soPhongDaThue / tongSoPhong) * 100.0, 1) : 0;

        var vnNow = DateTime.UtcNow.AddHours(7);
        int year = vnNow.Year;
        int month = vnNow.Month;
        var kyClean = (request.Ky ?? "thang").Trim().ToLower();

        string nhanKyBaoCao;
        int potentialMultiplier;
        List<DateTime> currentPeriodMonths = new();
        List<DateTime> prevPeriodMonths = new();
        List<DateTime> chartMonths = new();

        if (kyClean == "quy" || kyClean == "quarter")
        {
            int q = (month - 1) / 3 + 1;
            int qStartMonth = (q - 1) * 3 + 1;
            nhanKyBaoCao = $"Quý {q}/{year}";
            potentialMultiplier = 3;

            for (int m = 0; m < 3; m++)
            {
                currentPeriodMonths.Add(new DateTime(year, qStartMonth + m, 1));
            }

            var prevQStart = new DateTime(year, qStartMonth, 1).AddMonths(-3);
            for (int m = 0; m < 3; m++)
            {
                prevPeriodMonths.Add(prevQStart.AddMonths(m));
            }

            for (int i = 5; i >= 0; i--)
            {
                chartMonths.Add(new DateTime(year, month, 1).AddMonths(-i));
            }
        }
        else if (kyClean == "nam" || kyClean == "year")
        {
            nhanKyBaoCao = $"Năm {year}";
            potentialMultiplier = 12;

            for (int m = 1; m <= 12; m++)
            {
                currentPeriodMonths.Add(new DateTime(year, m, 1));
                prevPeriodMonths.Add(new DateTime(year - 1, m, 1));
                chartMonths.Add(new DateTime(year, m, 1));
            }
        }
        else
        {
            kyClean = "thang";
            nhanKyBaoCao = $"Tháng {month:D2}/{year}";
            potentialMultiplier = 1;

            currentPeriodMonths.Add(new DateTime(year, month, 1));
            prevPeriodMonths.Add(new DateTime(year, month, 1).AddMonths(-1));

            for (int i = 5; i >= 0; i--)
            {
                chartMonths.Add(new DateTime(year, month, 1).AddMonths(-i));
            }
        }

        decimal TinhDoanhThuChoCacThang(List<DateTime> monthsList, IEnumerable<HopDongThue> contracts)
        {
            decimal total = 0;
            foreach (var dt in monthsList)
            {
                var startM = new DateTime(dt.Year, dt.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                var endM = startM.AddMonths(1).AddTicks(-1);

                var monthRev = contracts
                    .Where(h => (h.TrangThai == TrangThaiHopDong.DaKy || (h.TrangThai == TrangThaiHopDong.DaChamDut && h.NgayKetThuc >= startM))
                                && h.NgayBatDau <= endM
                                && h.NgayKetThuc >= startM)
                    .Sum(h => h.GiaThueThang);

                total += monthRev;
            }
            return total;
        }

        decimal doanhThuDuKienKy = TinhDoanhThuChoCacThang(currentPeriodMonths, allHopDongs);
        decimal doanhThuKyTruoc = TinhDoanhThuChoCacThang(prevPeriodMonths, allHopDongs);

        double phanTramTangTruong = 0;
        bool coSoLieuKyTruoc = doanhThuKyTruoc > 0;
        if (coSoLieuKyTruoc)
        {
            phanTramTangTruong = Math.Round((double)((doanhThuDuKienKy - doanhThuKyTruoc) / doanhThuKyTruoc) * 100.0, 1);
        }
        else if (doanhThuDuKienKy > 0)
        {
            phanTramTangTruong = 100.0;
        }

        decimal tongGiaThueThang = allPhongs.Sum(p => p.GiaThue);
        decimal doanhThuTiemNangKy = tongGiaThueThang * potentialMultiplier;

        var allInvoices = await _hoaDonRepo.ListAsync(new HoaDonChuTroDashboardSpec(chuTroId), cancellationToken);

        decimal hoaDonDaThu = allInvoices
            .Where(hd => currentPeriodMonths.Any(m => m.Year == hd.Nam && m.Month == hd.Thang) && hd.TrangThai == TrangThaiHoaDon.DaThanhToan)
            .Sum(hd => hd.TongTien);

        decimal hoaDonChuaThu = allInvoices
            .Where(hd => currentPeriodMonths.Any(m => m.Year == hd.Nam && m.Month == hd.Thang) && hd.TrangThai != TrangThaiHoaDon.DaThanhToan)
            .Sum(hd => hd.TongTien);

        var allYeuCaus = await _yeuCauRepo.ListAsync(new YeuCauLienHeChuTroDashboardSpec(chuTroId), cancellationToken);
        var bieuDo = new List<BieuDoDoanhThuItemDto>();
        var tongLuotXemChiTiet = allPhongs.Sum(p => p.LuotXem);

        foreach (var cMonth in chartMonths)
        {
            var startM = new DateTime(cMonth.Year, cMonth.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var endM = startM.AddMonths(1).AddTicks(-1);

            var rev = allHopDongs
                .Where(h => (h.TrangThai == TrangThaiHopDong.DaKy || (h.TrangThai == TrangThaiHopDong.DaChamDut && h.NgayKetThuc >= startM))
                            && h.NgayBatDau <= endM
                            && h.NgayKetThuc >= startM)
                .Sum(h => h.GiaThueThang);

            var inqCount = allYeuCaus.Count(y => y.CreatedAt >= startM && y.CreatedAt <= endM);
            int mViews = inqCount > 0 ? inqCount * 4 : (cMonth.Month == month && cMonth.Year == year ? (int)Math.Ceiling(tongLuotXemChiTiet * 0.3) : (int)Math.Round(tongLuotXemChiTiet * 0.1));

            var label = kyClean == "nam" ? $"T{cMonth.Month:D2}" : $"T{cMonth.Month:D2}/{cMonth.Year % 100:D2}";
            bieuDo.Add(new BieuDoDoanhThuItemDto
            {
                ThangNam = label,
                DoanhThu = rev,
                LuotXem = mViews,
                SoYeuCau = inqCount
            });
        }

        var danhSachHieuQua = new List<ThongKeHieuQuaPhongItemDto>();
        foreach (var p in allPhongs)
        {
            var activeContract = p.DanhSachHopDongThue?
                .FirstOrDefault(h => !h.IsDeleted && h.TrangThai == TrangThaiHopDong.DaKy && h.ChuTroDaKy);

            string? tenantName = null;
            if (activeContract != null)
            {
                tenantName = !string.IsNullOrWhiteSpace(activeContract.HoTenKhaiBao)
                    ? activeContract.HoTenKhaiBao
                    : (activeContract.SinhVien?.HoTen ?? "Người thuê");
            }

            decimal roomRevInPeriod = 0;
            var roomContracts = p.DanhSachHopDongThue?.Where(h => !h.IsDeleted && h.ChuTroDaKy).ToList() ?? new List<HopDongThue>();
            foreach (var mDt in currentPeriodMonths)
            {
                var sM = new DateTime(mDt.Year, mDt.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                var eM = sM.AddMonths(1).AddTicks(-1);
                var mRev = roomContracts
                    .Where(h => (h.TrangThai == TrangThaiHopDong.DaKy || (h.TrangThai == TrangThaiHopDong.DaChamDut && h.NgayKetThuc >= sM))
                                && h.NgayBatDau <= eM
                                && h.NgayKetThuc >= sM)
                    .Sum(h => h.GiaThueThang);
                roomRevInPeriod += mRev;
            }

            int inqCount = p.DanhSachYeuCauLienHe?.Count(y => !y.IsDeleted) ?? 0;

            bool isRented = activeContract != null || p.TrangThai == TrangThaiPhong.DaChoThue;
            var currentStatus = isRented ? TrangThaiPhong.DaChoThue : p.TrangThai;

            danhSachHieuQua.Add(new ThongKeHieuQuaPhongItemDto
            {
                Id = p.Id,
                MaPhong = !string.IsNullOrWhiteSpace(p.MaPhong) ? p.MaPhong : p.Id,
                TieuDe = p.TieuDe,
                TenPhuong = p.KhuVuc != null ? p.KhuVuc.TenPhuong : null,
                GiaThue = p.GiaThue,
                TrangThaiPhong = currentStatus,
                LuotXem = p.LuotXem,
                SoYeuCauLienHe = inqCount,
                TenNguoiThueHienTai = tenantName,
                DoanhThuTrongKy = roomRevInPeriod
            });
        }

        return new ThongKeChiTietChuTroDto
        {
            KyBaoCao = kyClean,
            NhanKyBaoCao = nhanKyBaoCao,
            TongSoPhong = tongSoPhong,
            SoPhongDaThue = soPhongDaThue,
            SoPhongTrong = soPhongTrong,
            SoPhongDangSuaChua = soPhongDangSuaChua,
            TyLeLapDayPhanTram = tyLeLapDay,
            DoanhThuDuKienKy = doanhThuDuKienKy,
            DoanhThuKyTruoc = doanhThuKyTruoc,
            PhanTramTangTruong = phanTramTangTruong,
            CoSoLieuKyTruoc = coSoLieuKyTruoc,
            DoanhThuTiemNangKy = doanhThuTiemNangKy,
            DoanhThuHoaDonDaThu = hoaDonDaThu,
            DoanhThuHoaDonChuaThu = hoaDonChuaThu,
            BieuDoDoanhThu = bieuDo,
            DanhSachHieuQuaPhong = danhSachHieuQua
        };
    }
}

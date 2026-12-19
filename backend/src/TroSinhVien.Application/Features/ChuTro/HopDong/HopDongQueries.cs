using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;

namespace TroSinhVien.Application.Features.ChuTro.HopDong;

public record LayDanhSachHopDongChuTroQuery(string? PhongTroId, string? TrangThai) : IRequest<IReadOnlyList<HopDongChuTroListItemDto>>;

public class LayDanhSachHopDongChuTroQueryHandler : IRequestHandler<LayDanhSachHopDongChuTroQuery, IReadOnlyList<HopDongChuTroListItemDto>>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly ICurrentUserService _currentUser;

    public LayDanhSachHopDongChuTroQueryHandler(IRepository<HopDongThue> hopDongRepo, ICurrentUserService currentUser)
    {
        _hopDongRepo = hopDongRepo;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<HopDongChuTroListItemDto>> Handle(LayDanhSachHopDongChuTroQuery request, CancellationToken cancellationToken)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var spec = new HopDongChuTroListSpec(chuTroId, request.PhongTroId, request.TrangThai);
        var list = await _hopDongRepo.ListAsync(spec, cancellationToken);

        var dtos = list.Select(h =>
        {
            var daCt01 = !string.IsNullOrWhiteSpace(h.SoCCCD);
            var svDaKyBb = h.BienBanBanGiao?.SinhVienDaKyXacNhan == true;
            var ctDaKyBb = h.BienBanBanGiao?.ChuTroDaKyXacNhan == true;
            var soBuoc = (daCt01 ? 1 : 0) + (h.DaKySo ? 1 : 0) + (svDaKyBb ? 1 : 0);
            var meta = HopDongMetaSerializer.Parse(h.ThanhLyMetadataJson, h.DuongDanFilePdf);

            return new HopDongChuTroListItemDto
            {
                Id = h.Id,
                MaHopDong = h.MaHopDong,
                PhongTroId = h.PhongTroId,
                MaPhong = h.PhongTro != null ? (h.PhongTro.MaPhong ?? h.PhongTro.Id) : h.PhongTroId,
                TieuDePhong = h.PhongTro?.TieuDe ?? "Phòng trọ",
                SinhVienId = h.SinhVienId,
                HoTenSinhVien = !string.IsNullOrWhiteSpace(h.HoTenKhaiBao) ? h.HoTenKhaiBao : (h.SinhVien?.HoTen ?? "Sinh viên"),
                SoDienThoaiSinhVien = h.SinhVien?.SoDienThoai,
                EmailSinhVien = h.SinhVien?.Email,
                NgayBatDau = h.NgayBatDau,
                NgayKetThuc = h.NgayKetThuc,
                GiaThueThang = h.GiaThueThang,
                TienDatCoc = h.TienDatCoc,
                TrangThai = h.TrangThai.ToString(),
                DaKySo = h.DaKySo,
                ChuTroDaKy = h.ChuTroDaKy,
                DaKhaiBaoCt01 = daCt01,
                SinhVienDaKyBanGiao = svDaKyBb,
                ChuTroDaKyBanGiao = ctDaKyBb,
                SoBuocSinhVienHoanThanh = soBuoc,
                CoYeuCauTraPhong = meta.YeuCauTraPhong?.DangChoXuLy == true && h.TrangThai == TrangThaiHopDong.DaKy,
                YeuCauTraPhong = meta.YeuCauTraPhong,
                BienBanThanhLy = meta.BienBanThanhLy,
                CoYeuCauGiaHan = meta.YeuCauGiaHan?.DangChoXuLy == true && h.TrangThai == TrangThaiHopDong.DaKy,
                YeuCauGiaHan = meta.YeuCauGiaHan,
                ThongTinGiaHan = meta.ThongTinGiaHan,
                NgayKy = h.NgayKy,
                CreatedAt = h.CreatedAt,

                YeuCauNiemPhongBlockchain = h.YeuCauNiemPhongBlockchain,
                NgayYeuCauNiemPhong = h.NgayYeuCauNiemPhong,
                AdminDaDuyetNiemPhong = h.AdminDaDuyetNiemPhong,
                NgayAdminDuyetNiemPhong = h.NgayAdminDuyetNiemPhong,
                DaNiemPhongBlockchain = h.DaNiemPhongBlockchain,
                BlockchainTxHash = h.BlockchainTxHash,
                BlockchainDataHash = h.BlockchainDataHash,
                BlockchainBlockNumber = h.BlockchainBlockNumber,
                BlockchainTimestamp = h.BlockchainTimestamp,
                BlockchainNetwork = h.BlockchainNetwork,
                BlockchainSigner = h.BlockchainSigner,
                DuongDanFilePdf = HopDongMetaSerializer.GetPurePdfPath(h.DuongDanFilePdf),
                TepPdfTenGoc = h.TepPdfTenGoc,
                TepPdfDungLuong = h.TepPdfDungLuong
            };
        }).ToList();

        return dtos;
    }
}

public record LayChiTietHopDongChuTroQuery(string Id) : IRequest<HopDongChuTroChiTietDto>;

public class LayChiTietHopDongChuTroQueryHandler : IRequestHandler<LayChiTietHopDongChuTroQuery, HopDongChuTroChiTietDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly ICurrentUserService _currentUser;

    public LayChiTietHopDongChuTroQueryHandler(IRepository<HopDongThue> hopDongRepo, ICurrentUserService currentUser)
    {
        _hopDongRepo = hopDongRepo;
        _currentUser = currentUser;
    }

    public async Task<HopDongChuTroChiTietDto> Handle(LayChiTietHopDongChuTroQuery request, CancellationToken cancellationToken)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var spec = new HopDongChuTroChiTietSpec(request.Id, chuTroId);
        var h = await _hopDongRepo.FirstOrDefaultAsync(spec, cancellationToken);

        if (h == null)
        {
            throw new NotFoundException("Không tìm thấy hợp đồng này của bạn.");
        }

        var daCt01 = !string.IsNullOrWhiteSpace(h.SoCCCD);
        var svDaKyBb = h.BienBanBanGiao?.SinhVienDaKyXacNhan == true;
        var ctDaKyBb = h.BienBanBanGiao?.ChuTroDaKyXacNhan == true;
        var soBuoc = (daCt01 ? 1 : 0) + (h.DaKySo ? 1 : 0) + (svDaKyBb ? 1 : 0);
        var meta = HopDongMetaSerializer.Parse(h.ThanhLyMetadataJson, h.DuongDanFilePdf);

        return new HopDongChuTroChiTietDto
        {
            Id = h.Id,
            MaHopDong = h.MaHopDong,
            PhongTroId = h.PhongTroId,
            MaPhong = h.PhongTro?.MaPhong ?? h.PhongTroId,
            DienTich = h.PhongTro?.DienTich ?? 0,
            TieuDePhong = h.PhongTro?.TieuDe ?? "Phòng trọ",
            DiaChiPhong = h.PhongTro?.DiaChiChiTiet ?? "",
            HoTenChuTro = h.PhongTro?.ChuTro?.HoTen ?? "Chủ trọ",
            SoDienThoaiChuTro = h.PhongTro?.ChuTro?.SoDienThoai ?? "",
            EmailChuTro = h.PhongTro?.ChuTro?.Email ?? "",
            PhiInternetThang = h.PhongTro?.ChiPhi?.PhiInternetThang,
            PhiDichVuThang = h.PhongTro?.ChiPhi?.PhiDichVuThang,
            QuyDinhGioGiac = h.PhongTro?.QuyDinhGioGiac,
            SinhVienId = h.SinhVienId,
            HoTenSinhVien = !string.IsNullOrWhiteSpace(h.HoTenKhaiBao) ? h.HoTenKhaiBao : (h.SinhVien?.HoTen ?? "Sinh viên"),
            SoDienThoaiSinhVien = h.SinhVien?.SoDienThoai,
            EmailSinhVien = h.SinhVien?.Email,
            NgayBatDau = h.NgayBatDau,
            NgayKetThuc = h.NgayKetThuc,
            GiaThueThang = h.GiaThueThang,
            TienDatCoc = h.TienDatCoc,
            TrangThai = h.TrangThai.ToString(),
            DaKySo = h.DaKySo,
            ChuTroDaKy = h.ChuTroDaKy,
            DaKhaiBaoCt01 = daCt01,
            SinhVienDaKyBanGiao = svDaKyBb,
            ChuTroDaKyBanGiao = ctDaKyBb,
            SoBuocSinhVienHoanThanh = soBuoc,
            CoYeuCauTraPhong = meta.YeuCauTraPhong?.DangChoXuLy == true && h.TrangThai == TrangThaiHopDong.DaKy,
            YeuCauTraPhong = meta.YeuCauTraPhong,
            BienBanThanhLy = meta.BienBanThanhLy,
            CoYeuCauGiaHan = meta.YeuCauGiaHan?.DangChoXuLy == true && h.TrangThai == TrangThaiHopDong.DaKy,
            YeuCauGiaHan = meta.YeuCauGiaHan,
            ThongTinGiaHan = meta.ThongTinGiaHan,
            NgayKy = h.NgayKy,
            CreatedAt = h.CreatedAt,
            DonGiaDienThoaThuan = h.DonGiaDienThoaThuan,
            DonGiaNuocThoaThuan = h.DonGiaNuocThoaThuan,
            NgayDongTienHangThang = h.NgayDongTienHangThang,

            HoTenKhaiBao = h.HoTenKhaiBao,
            SoCCCD = h.SoCCCD,
            NgaySinh = h.NgaySinh,
            GioiTinh = h.GioiTinh,
            HoKhauThuongTru = h.HoKhauThuongTru,
            TenTruong = h.TenTruong,
            LopKhoa = h.LopKhoa,
            MaSoSinhVien = h.MaSoSinhVien,
            NguoiLienHeKhanCap = h.NguoiLienHeKhanCap,
            SdtPhuHuynh = h.SdtPhuHuynh,
            AnhCccdMatTruocUrl = h.AnhCccdMatTruocUrl,
            AnhCccdMatSauUrl = h.AnhCccdMatSauUrl,
            AnhTheSinhVienUrl = h.AnhTheSinhVienUrl,

            BienBanBanGiao = h.BienBanBanGiao != null ? ThietBiBanGiaoSerializer.ToBienBanDto(h.BienBanBanGiao) : null,

            YeuCauNiemPhongBlockchain = h.YeuCauNiemPhongBlockchain,
            NgayYeuCauNiemPhong = h.NgayYeuCauNiemPhong,
            AdminDaDuyetNiemPhong = h.AdminDaDuyetNiemPhong,
            NgayAdminDuyetNiemPhong = h.NgayAdminDuyetNiemPhong,
            DaNiemPhongBlockchain = h.DaNiemPhongBlockchain,
            BlockchainTxHash = h.BlockchainTxHash,
            BlockchainDataHash = h.BlockchainDataHash,
            BlockchainBlockNumber = h.BlockchainBlockNumber,
            BlockchainTimestamp = h.BlockchainTimestamp,
            BlockchainNetwork = h.BlockchainNetwork,
            BlockchainSigner = h.BlockchainSigner,
            DuongDanFilePdf = HopDongMetaSerializer.GetPurePdfPath(h.DuongDanFilePdf),
            TepPdfTenGoc = h.TepPdfTenGoc,
            TepPdfDungLuong = h.TepPdfDungLuong
        };
    }
}

public record XemTepPdfHopDongChuTroQuery(string Id) : IRequest<TepPdfHopDongResultDto>;

public class XemTepPdfHopDongChuTroQueryHandler : IRequestHandler<XemTepPdfHopDongChuTroQuery, TepPdfHopDongResultDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly ICurrentUserService _currentUser;
    private readonly IFileStorageService _fileStorage;

    public XemTepPdfHopDongChuTroQueryHandler(
        IRepository<HopDongThue> hopDongRepo,
        ICurrentUserService currentUser,
        IFileStorageService fileStorage)
    {
        _hopDongRepo = hopDongRepo;
        _currentUser = currentUser;
        _fileStorage = fileStorage;
    }

    public async Task<TepPdfHopDongResultDto> Handle(XemTepPdfHopDongChuTroQuery request, CancellationToken cancellationToken)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var contract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongChuTroPdfSpec(request.Id, chuTroId), cancellationToken);

        var pdfPath = HopDongMetaSerializer.GetPurePdfPath(contract?.DuongDanFilePdf);
        if (contract == null || string.IsNullOrWhiteSpace(pdfPath))
        {
            throw new NotFoundException("Không tìm thấy tệp PDF hợp đồng hợp lệ của bạn.");
        }

        var fullPath = _fileStorage.GetPhysicalPath(pdfPath);
        if (!_fileStorage.Exists(pdfPath))
        {
            throw new NotFoundException("Tệp vật lý không tồn tại trên máy chủ.");
        }

        var safeAsciiName = Path.GetFileName(fullPath);
        var rawName = !string.IsNullOrWhiteSpace(contract.TepPdfTenGoc)
            ? contract.TepPdfTenGoc
            : safeAsciiName;
        var encodedName = Uri.EscapeDataString(rawName);

        return new TepPdfHopDongResultDto(fullPath, safeAsciiName, encodedName);
    }
}

public record LayDanhSachPhongDangChoThueQuery : IRequest<PhongDangChoThueSummaryDto>;

public class LayDanhSachPhongDangChoThueQueryHandler : IRequestHandler<LayDanhSachPhongDangChoThueQuery, PhongDangChoThueSummaryDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IRepository<PhanAnhSuCo> _phanAnhRepo;
    private readonly IRepository<BinhLuanPhanAnh> _binhLuanRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public LayDanhSachPhongDangChoThueQueryHandler(
        IRepository<HopDongThue> hopDongRepo,
        IRepository<PhanAnhSuCo> phanAnhRepo,
        IRepository<BinhLuanPhanAnh> binhLuanRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _hopDongRepo = hopDongRepo;
        _phanAnhRepo = phanAnhRepo;
        _binhLuanRepo = binhLuanRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<PhongDangChoThueSummaryDto> Handle(LayDanhSachPhongDangChoThueQuery request, CancellationToken cancellationToken)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);

        // 1. Tự động dọn dẹp các tin nhắn và hình ảnh hết hạn 24h
        var nowUtc = DateTime.UtcNow;
        var expiredTickets = await _phanAnhRepo.ListAsync(new PhanAnhHetHan24hSpec(nowUtc), cancellationToken);
        if (expiredTickets.Count > 0)
        {
            foreach (var t in expiredTickets)
            {
                if (t.DanhSachBinhLuan != null && t.DanhSachBinhLuan.Count > 0)
                {
                    _binhLuanRepo.DeleteRange(t.DanhSachBinhLuan);
                }
                t.IsDeleted = true;
                t.UpdatedAt = nowUtc;
                _phanAnhRepo.Update(t);
            }
            await _uow.SaveChangesAsync(cancellationToken);
        }

        var vnToday = ChuTroCommon.GetVietnamToday();
        var activeContracts = await _hopDongRepo.ListAsync(new HopDongChuTroDangChoThueSpec(chuTroId), cancellationToken);
        var roomIds = activeContracts.Select(c => c.PhongTroId).Distinct().ToList();

        var tickets = roomIds.Count > 0
            ? await _phanAnhRepo.FindAsync(p => !p.IsDeleted && roomIds.Contains(p.PhongTroId), cancellationToken)
            : new List<PhanAnhSuCo>();

        var sortedTickets = tickets.OrderByDescending(p => p.UpdatedAt ?? p.CreatedAt).ToList();

        var result = activeContracts.Select(h =>
        {
            var meta = HopDongMetaSerializer.Parse(h.ThanhLyMetadataJson, h.DuongDanFilePdf);
            var roomTickets = sortedTickets.Where(t => t.PhongTroId == h.PhongTroId && t.SinhVienId == h.SinhVienId).ToList();
            var openCount = roomTickets.Count(t => t.TrangThai != TrangThaiPhanAnh.DaGiaiQuyet);
            var mainImg = h.PhongTro?.DanhSachHinhAnh?.FirstOrDefault(a => a.LaAnhChinh)?.DuongDanAnh
                          ?? h.PhongTro?.DanhSachHinhAnh?.FirstOrDefault()?.DuongDanAnh;
            var daysLeft = (int)(h.NgayKetThuc.Date - vnToday).TotalDays;

            return new PhongDangChoThueDto
            {
                PhongTroId = h.PhongTroId,
                TieuDePhong = h.PhongTro?.TieuDe ?? h.PhongTroId,
                LoaiPhong = h.PhongTro?.LoaiPhong ?? "Phòng trọ",
                DiaChiPhong = h.PhongTro?.DiaChiChiTiet,
                TenPhuong = h.PhongTro?.KhuVuc?.TenPhuong,
                HinhAnhPhong = mainImg,
                DienTich = h.PhongTro?.DienTich ?? 0,

                HopDongId = h.Id,
                MaHopDong = h.MaHopDong,
                NgayBatDau = h.NgayBatDau,
                NgayKetThuc = h.NgayKetThuc,
                SoNgayConLai = daysLeft,
                GiaThueThang = h.GiaThueThang,
                TienDatCoc = h.TienDatCoc,
                DonGiaDien = h.DonGiaDienThoaThuan ?? 3500,
                DonGiaNuoc = h.DonGiaNuocThoaThuan ?? 15000,
                NgayDongTienHangThang = h.NgayDongTienHangThang ?? 5,

                SinhVienId = h.SinhVienId,
                HoTenSinhVien = !string.IsNullOrWhiteSpace(h.HoTenKhaiBao) ? h.HoTenKhaiBao : (h.SinhVien?.HoTen ?? "Người thuê"),
                SoDienThoaiSinhVien = h.SinhVien?.SoDienThoai,
                EmailSinhVien = h.SinhVien?.Email,
                SoCCCD = h.SoCCCD,
                TenTruong = !string.IsNullOrWhiteSpace(h.TenTruong) ? h.TenTruong : h.SinhVien?.TruongHoc,
                MaSoSinhVien = !string.IsNullOrWhiteSpace(h.MaSoSinhVien) ? h.MaSoSinhVien : h.SinhVien?.MaSoSinhVien,
                DaKhaiBaoCt01 = !string.IsNullOrWhiteSpace(h.SoCCCD),

                ChiSoDienBanDau = h.BienBanBanGiao?.ChiSoDienBanDau ?? 0,
                ChiSoNuocBanDau = h.BienBanBanGiao?.ChiSoNuocBanDau ?? 0,

                CoYeuCauTraPhong = meta.YeuCauTraPhong?.DangChoXuLy == true,
                YeuCauTraPhong = meta.YeuCauTraPhong?.DangChoXuLy == true ? meta.YeuCauTraPhong : null,
                CoYeuCauGiaHan = meta.YeuCauGiaHan?.DangChoXuLy == true,
                YeuCauGiaHan = meta.YeuCauGiaHan,
                ThongTinGiaHan = meta.ThongTinGiaHan,

                SoPhanAnhChuaXuLy = openCount,
                TongSoPhanAnh = roomTickets.Count,
                PhanAnhMoiNhatId = roomTickets.FirstOrDefault()?.Id,

                DaNiemPhongBlockchain = h.DaNiemPhongBlockchain,
                BlockchainTxHash = h.BlockchainTxHash,
                BlockchainDataHash = h.BlockchainDataHash,
                BlockchainBlockNumber = h.BlockchainBlockNumber,
                BlockchainTimestamp = h.BlockchainTimestamp,
                DuongDanFilePdf = h.DuongDanFilePdf,
                TepPdfTenGoc = h.TepPdfTenGoc
            };
        }).ToList();

        return new PhongDangChoThueSummaryDto(
            result.Count,
            result.Sum(x => x.GiaThueThang),
            result.Sum(x => x.TienDatCoc),
            result.Sum(x => x.SoPhanAnhChuaXuLy),
            result
        );
    }
}


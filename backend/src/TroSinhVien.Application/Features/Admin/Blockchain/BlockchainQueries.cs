using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Interfaces;

namespace TroSinhVien.Application.Features.Admin.Blockchain;

public record LayDanhSachHopDongNiemPhongQuery(string? TrangThai) : IRequest<DanhSachHopDongNiemPhongResultDto>;

public class LayDanhSachHopDongNiemPhongQueryHandler : IRequestHandler<LayDanhSachHopDongNiemPhongQuery, DanhSachHopDongNiemPhongResultDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;

    public LayDanhSachHopDongNiemPhongQueryHandler(IRepository<HopDongThue> hopDongRepo)
    {
        _hopDongRepo = hopDongRepo;
    }

    public async Task<DanhSachHopDongNiemPhongResultDto> Handle(LayDanhSachHopDongNiemPhongQuery request, CancellationToken cancellationToken)
    {
        var list = await _hopDongRepo.ListAsync(new HopDongBlockchainModerationSpec(request.TrangThai), cancellationToken);

        var dtos = list.Select(h => new HopDongBlockchainModerationDto
        {
            Id = h.Id,
            MaHopDong = h.MaHopDong,
            PhongTroId = h.PhongTroId,
            TenPhong = h.PhongTro != null ? (h.PhongTro.TieuDe ?? h.PhongTro.MaPhong ?? "Phòng trọ") : "Phòng trọ",
            DiaChiPhong = h.PhongTro != null ? (h.PhongTro.DiaChiChiTiet ?? "") : "",
            ChuTroId = h.ChuTroId,
            TenChuTro = h.ChuTro != null ? (h.ChuTro.HoTen ?? "Chủ trọ") : "Chủ trọ",
            SoDienThoaiChuTro = h.ChuTro != null ? (h.ChuTro.SoDienThoai ?? "") : "",
            SinhVienId = h.SinhVienId,
            TenSinhVien = !string.IsNullOrWhiteSpace(h.HoTenKhaiBao) ? h.HoTenKhaiBao : (h.SinhVien != null ? (h.SinhVien.HoTen ?? "Sinh viên") : "Sinh viên"),
            SoCCCD = h.SoCCCD ?? "",
            SoDienThoaiSinhVien = h.SinhVien != null ? (h.SinhVien.SoDienThoai ?? "") : "",
            GiaThueThang = h.GiaThueThang,
            TienDatCoc = h.TienDatCoc,
            DonGiaDien = h.DonGiaDienThoaThuan,
            DonGiaNuoc = h.DonGiaNuocThoaThuan,
            NgayBatDau = h.NgayBatDau,
            NgayKetThuc = h.NgayKetThuc,
            NgayKy = h.NgayKy,
            NgayYeuCauNiemPhong = h.NgayYeuCauNiemPhong,
            AdminDaDuyetNiemPhong = h.AdminDaDuyetNiemPhong,
            NgayAdminDuyetNiemPhong = h.NgayAdminDuyetNiemPhong,
            DaNiemPhongBlockchain = h.DaNiemPhongBlockchain,
            BlockchainTxHash = h.BlockchainTxHash,
            BlockchainDataHash = h.BlockchainDataHash,
            BlockchainBlockNumber = h.BlockchainBlockNumber,
            BlockchainTimestamp = h.BlockchainTimestamp,
            BlockchainSigner = h.BlockchainSigner,
            BlockchainNetwork = h.BlockchainNetwork,
            DuongDanFilePdf = HopDongMetaSerializer.GetPurePdfPath(h.DuongDanFilePdf),
            TepPdfTenGoc = h.TepPdfTenGoc,
            TepPdfDungLuong = h.TepPdfDungLuong,
            TrangThaiKiemDuyet = h.DaNiemPhongBlockchain ? "DaNiemPhong" : (h.AdminDaDuyetNiemPhong ? "DaDuyet" : "ChoDuyet")
        }).ToList();

        return new DanhSachHopDongNiemPhongResultDto(true, dtos.Count, dtos);
    }
}

public record LayChiTietHopDongNiemPhongQuery(string Id) : IRequest<HopDongChuTroChiTietDto>;

public class LayChiTietHopDongNiemPhongQueryHandler : IRequestHandler<LayChiTietHopDongNiemPhongQuery, HopDongChuTroChiTietDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;

    public LayChiTietHopDongNiemPhongQueryHandler(IRepository<HopDongThue> hopDongRepo)
    {
        _hopDongRepo = hopDongRepo;
    }

    public async Task<HopDongChuTroChiTietDto> Handle(LayChiTietHopDongNiemPhongQuery request, CancellationToken cancellationToken)
    {
        var h = await _hopDongRepo.FirstOrDefaultAsync(new HopDongBlockchainModerationChiTietSpec(request.Id), cancellationToken);
        if (h == null)
            throw new NotFoundException("Không tìm thấy hồ sơ hợp đồng này.");

        return new HopDongChuTroChiTietDto
        {
            Id = h.Id,
            MaHopDong = h.MaHopDong,
            PhongTroId = h.PhongTroId,
            MaPhong = h.PhongTro?.MaPhong ?? h.PhongTroId,
            DienTich = h.PhongTro?.DienTich ?? 0,
            TieuDePhong = h.PhongTro?.TieuDe ?? "Phòng trọ",
            DiaChiPhong = h.PhongTro?.DiaChiChiTiet ?? "",
            HoTenChuTro = h.ChuTro?.HoTen ?? "Chủ trọ",
            SoDienThoaiChuTro = h.ChuTro?.SoDienThoai ?? "",
            EmailChuTro = h.ChuTro?.Email ?? "",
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
            DaKhaiBaoCt01 = !string.IsNullOrWhiteSpace(h.SoCCCD),
            SinhVienDaKyBanGiao = h.BienBanBanGiao?.SinhVienDaKyXacNhan == true,
            ChuTroDaKyBanGiao = h.BienBanBanGiao?.ChuTroDaKyXacNhan == true,
            SoBuocSinhVienHoanThanh = 3,
            CoYeuCauTraPhong = false,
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
            BienBanBanGiao = h.BienBanBanGiao != null ? new BienBanBanGiaoChiTietDto
            {
                Id = h.BienBanBanGiao.Id,
                ChiSoDienBanDau = h.BienBanBanGiao.ChiSoDienBanDau,
                ChiSoNuocBanDau = h.BienBanBanGiao.ChiSoNuocBanDau,
                DanhSachThietBiJson = ThietBiBanGiaoSerializer.NormalizeJson(h.BienBanBanGiao.DanhSachThietBiJson),
                GhiChuHienTrang = h.BienBanBanGiao.GhiChuHienTrang,
                SinhVienDaKyXacNhan = h.BienBanBanGiao.SinhVienDaKyXacNhan,
                ChuTroDaKyXacNhan = h.BienBanBanGiao.ChuTroDaKyXacNhan,
                NgayKyXacNhan = h.BienBanBanGiao.NgayKyXacNhan
            } : null,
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

public record LayCayHopDongBlockchainQuery : IRequest<CayHopDongBlockchainDto>;

public class LayCayHopDongBlockchainQueryHandler : IRequestHandler<LayCayHopDongBlockchainQuery, CayHopDongBlockchainDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;

    public LayCayHopDongBlockchainQueryHandler(IRepository<HopDongThue> hopDongRepo)
    {
        _hopDongRepo = hopDongRepo;
    }

    public async Task<CayHopDongBlockchainDto> Handle(LayCayHopDongBlockchainQuery request, CancellationToken cancellationToken)
    {
        var contracts = await _hopDongRepo.ListAsync(new HopDongBlockchainCaySpec(), cancellationToken);

        var groupedByChuTro = contracts
            .GroupBy(h => h.ChuTroId)
            .Select(gChuTro =>
            {
                var chuTro = gChuTro.First().ChuTro;
                var listSv = gChuTro
                    .GroupBy(h => h.SinhVienId)
                    .Select(gSv =>
                    {
                        var sv = gSv.First().SinhVien;
                        var firstContract = gSv.First();
                        return new CaySinhVienItemDto
                        {
                            SinhVienId = gSv.Key,
                            HoTen = sv?.HoTen ?? firstContract.HoTenKhaiBao ?? "Sinh viên",
                            SoDienThoai = sv?.SoDienThoai ?? firstContract.SdtPhuHuynh,
                            Email = sv?.Email,
                            Avatar = sv?.AnhDaiDien,
                            SoCCCD = firstContract.SoCCCD,
                            MaSoSinhVien = firstContract.MaSoSinhVien,
                            TenTruong = firstContract.TenTruong,
                            LopKhoa = firstContract.LopKhoa,
                            DanhSachHopDong = gSv.Select(h => new CayHopDongItemDto
                            {
                                Id = h.Id,
                                MaHopDong = h.MaHopDong,
                                PhongTroId = h.PhongTroId,
                                MaPhong = h.PhongTro?.MaPhong ?? h.PhongTroId,
                                TieuDePhong = h.PhongTro?.TieuDe ?? "Phòng trọ",
                                DiaChiPhong = h.PhongTro?.DiaChiChiTiet,
                                GiaThueThang = h.GiaThueThang,
                                TienDatCoc = h.TienDatCoc,
                                NgayBatDau = h.NgayBatDau,
                                NgayKetThuc = h.NgayKetThuc,
                                ChuTroDaKy = h.ChuTroDaKy,
                                DaKySo = h.DaKySo,
                                TrangThai = h.TrangThai.ToString(),
                                YeuCauNiemPhongBlockchain = h.YeuCauNiemPhongBlockchain,
                                AdminDaDuyetNiemPhong = h.AdminDaDuyetNiemPhong,
                                DaNiemPhongBlockchain = h.DaNiemPhongBlockchain,
                                BlockchainTxHash = h.BlockchainTxHash,
                                BlockchainDataHash = h.BlockchainDataHash,
                                BlockchainBlockNumber = h.BlockchainBlockNumber,
                                BlockchainTimestamp = h.BlockchainTimestamp,
                                BlockchainNetwork = h.BlockchainNetwork,
                                BlockchainSigner = h.BlockchainSigner,
                                DuongDanFilePdf = HopDongMetaSerializer.GetPurePdfPath(h.DuongDanFilePdf),
                                TepPdfTenGoc = h.TepPdfTenGoc,
                                TepPdfDungLuong = h.TepPdfDungLuong,
                                CreatedAt = h.CreatedAt
                            }).ToList()
                        };
                    }).ToList();

                return new CayChuTroItemDto
                {
                    ChuTroId = gChuTro.Key,
                    HoTen = chuTro?.HoTen ?? "Chủ trọ",
                    SoDienThoai = chuTro?.SoDienThoai,
                    Email = chuTro?.Email,
                    Avatar = chuTro?.AnhDaiDien,
                    TongSoHopDong = gChuTro.Count(),
                    SoHopDongDaNiemPhong = gChuTro.Count(h => h.DaNiemPhongBlockchain),
                    DanhSachSinhVien = listSv
                };
            })
            .OrderByDescending(c => c.SoHopDongDaNiemPhong)
            .ThenByDescending(c => c.TongSoHopDong)
            .ToList();

        return new CayHopDongBlockchainDto
        {
            TongSoChuTro = groupedByChuTro.Count,
            TongSoSinhVien = groupedByChuTro.Sum(c => c.DanhSachSinhVien.Count),
            TongSoHopDong = contracts.Count,
            TongSoHopDongDaNiemPhong = contracts.Count(h => h.DaNiemPhongBlockchain),
            DanhSachChuTro = groupedByChuTro
        };
    }
}

public record XemTepPdfHopDongAdminQuery(string Id) : IRequest<TepPdfAdminResultDto>;

public class XemTepPdfHopDongAdminQueryHandler : IRequestHandler<XemTepPdfHopDongAdminQuery, TepPdfAdminResultDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IFileStorageService _fileStorage;

    public XemTepPdfHopDongAdminQueryHandler(IRepository<HopDongThue> hopDongRepo, IFileStorageService fileStorage)
    {
        _hopDongRepo = hopDongRepo;
        _fileStorage = fileStorage;
    }

    public async Task<TepPdfAdminResultDto> Handle(XemTepPdfHopDongAdminQuery request, CancellationToken cancellationToken)
    {
        var contract = await _hopDongRepo.GetByIdAsync(request.Id, cancellationToken);
        var pdfPath = HopDongMetaSerializer.GetPurePdfPath(contract?.DuongDanFilePdf);
        if (contract == null || string.IsNullOrWhiteSpace(pdfPath))
            throw new NotFoundException("Không tìm thấy tệp PDF hợp đồng.");

        var fullPath = _fileStorage.GetPhysicalPath(pdfPath);
        if (!_fileStorage.Exists(pdfPath))
            throw new NotFoundException("Tệp vật lý không tồn tại trên máy chủ.");

        var safeAsciiName = System.IO.Path.GetFileName(fullPath);
        var rawName = !string.IsNullOrWhiteSpace(contract.TepPdfTenGoc)
            ? contract.TepPdfTenGoc
            : safeAsciiName;
        var encodedName = Uri.EscapeDataString(rawName);

        return new TepPdfAdminResultDto(fullPath, safeAsciiName, encodedName);
    }
}

public record XacThucHopDongCongKhaiQuery(string Hash) : IRequest<BlockchainVerifyResultDto>;

public class XacThucHopDongCongKhaiQueryHandler : IRequestHandler<XacThucHopDongCongKhaiQuery, BlockchainVerifyResultDto>
{
    private readonly IBlockchainNotaryService _blockchainService;

    public XacThucHopDongCongKhaiQueryHandler(IBlockchainNotaryService blockchainService)
    {
        _blockchainService = blockchainService;
    }

    public async Task<BlockchainVerifyResultDto> Handle(XacThucHopDongCongKhaiQuery request, CancellationToken cancellationToken)
    {
        return await _blockchainService.VerifyHashAsync(request.Hash, cancellationToken);
    }
}


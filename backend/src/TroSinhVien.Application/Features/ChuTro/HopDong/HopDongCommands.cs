using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;
using PhongTroEntity = TroSinhVien.Domain.Entities.PhongTro;
using TinDangEntity = TroSinhVien.Domain.Entities.TinDang;

namespace TroSinhVien.Application.Features.ChuTro.HopDong;

public record ChuTroKyXacNhanHopDongCommand(string Id) : IRequest<ChuTroKyHopDongResultDto>;

public class ChuTroKyXacNhanHopDongCommandHandler : IRequestHandler<ChuTroKyXacNhanHopDongCommand, ChuTroKyHopDongResultDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IRepository<PhongTroEntity> _phongRepo;
    private readonly IRepository<TinDangEntity> _tinDangRepo;
    private readonly INotificationService _notificationService;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public ChuTroKyXacNhanHopDongCommandHandler(
        IRepository<HopDongThue> hopDongRepo,
        IRepository<PhongTroEntity> phongRepo,
        IRepository<TinDangEntity> tinDangRepo,
        INotificationService notificationService,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _hopDongRepo = hopDongRepo;
        _phongRepo = phongRepo;
        _tinDangRepo = tinDangRepo;
        _notificationService = notificationService;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<ChuTroKyHopDongResultDto> Handle(ChuTroKyXacNhanHopDongCommand request, CancellationToken cancellationToken)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var contract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongChuTroKySpec(request.Id, chuTroId), cancellationToken);

        if (contract == null)
        {
            throw new NotFoundException("Không tìm thấy hợp đồng để ký xác nhận.");
        }

        if (contract.TrangThai == TrangThaiHopDong.DaChamDut)
        {
            throw new BadRequestException("Hợp đồng đã chấm dứt / thanh lý, không thể ký lại.");
        }

        if (contract.NgayKetThuc.Date < ChuTroCommon.GetVietnamToday())
        {
            throw new BadRequestException($"Hợp đồng đã quá ngày kết thúc ({contract.NgayKetThuc:dd/MM/yyyy}), không thể ký xác nhận. Vui lòng cập nhật lại thời hạn hợp đồng trước khi ký.");
        }

        if (string.IsNullOrWhiteSpace(contract.SoCCCD) || !contract.DaKySo || contract.BienBanBanGiao == null || !contract.BienBanBanGiao.SinhVienDaKyXacNhan)
        {
            throw new BadRequestException("Người thuê chưa hoàn tất đủ 3 biểu mẫu (Hồ sơ tạm trú CT01, Hợp đồng điện tử, Biên bản bàn giao). Vui lòng chờ người thuê hoàn tất và lưu hồ sơ trước khi ký xác nhận.");
        }

        contract.ChuTroDaKy = true;
        contract.NgayKy ??= DateTime.UtcNow;
        contract.UpdatedAt = DateTime.UtcNow;

        if (contract.BienBanBanGiao != null)
        {
            contract.BienBanBanGiao.ChuTroDaKyXacNhan = true;
            contract.BienBanBanGiao.NgayKyXacNhan ??= DateTime.UtcNow;
            contract.BienBanBanGiao.UpdatedAt = DateTime.UtcNow;
        }

        contract.TrangThai = TrangThaiHopDong.DaKy;
        _hopDongRepo.Update(contract);

        var phong = await _phongRepo.FirstOrDefaultAsync(new PhongTroWithTinDangSpec(contract.PhongTroId), cancellationToken);
        if (phong != null)
        {
            phong.TrangThai = TrangThaiPhong.DaChoThue;
            phong.UpdatedAt = DateTime.UtcNow;

            var latestTin = phong.DanhSachTinDang?.OrderByDescending(t => t.CreatedAt).FirstOrDefault(t => !t.IsDeleted);
            if (latestTin != null && ChuTroCommon.DaDuocAdminDuyetHopLe(latestTin) && (latestTin.NgayHetHan == null || latestTin.NgayHetHan > DateTime.UtcNow))
            {
                latestTin.TrangThai = TrangThaiTinDang.DangHienThi;
                latestTin.UpdatedAt = DateTime.UtcNow;
                _tinDangRepo.Update(latestTin);
            }
            _phongRepo.Update(phong);
        }

        await _uow.SaveChangesAsync(cancellationToken);

        await _notificationService.TaoThongBaoAsync(
            contract.SinhVienId,
            "HopDong",
            "Hợp đồng thuê phòng đã có hiệu lực",
            $"Chủ trọ đã ký xác nhận hợp đồng {contract.MaHopDong}. Bạn có thể xem bảng tin xóm trọ và hóa đơn phòng.",
            "student-dashboard.html?tab=procedures",
            contract.Id,
            cancellationToken);

        return new ChuTroKyHopDongResultDto(
            $"Chủ trọ đã ký xác nhận hợp đồng {contract.MaHopDong} thành công! Hợp đồng chính thức có hiệu lực và phòng chuyển sang trạng thái 'Đã cho thuê'.",
            contract.TrangThai.ToString(),
            contract.ChuTroDaKy
        );
    }
}

public record YeuCauNiemPhongBlockchainChuTroCommand(
    string Id,
    Stream? PdfStream,
    string? PdfFileName,
    long PdfLength
) : IRequest<YeuCauNiemPhongBlockchainResultDto>;

public class YeuCauNiemPhongBlockchainChuTroCommandHandler : IRequestHandler<YeuCauNiemPhongBlockchainChuTroCommand, YeuCauNiemPhongBlockchainResultDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;
    private readonly IFileStorageService _fileStorage;
    private readonly IBlockchainNotaryService _blockchainService;

    public YeuCauNiemPhongBlockchainChuTroCommandHandler(
        IRepository<HopDongThue> hopDongRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser,
        IFileStorageService fileStorage,
        IBlockchainNotaryService blockchainService)
    {
        _hopDongRepo = hopDongRepo;
        _uow = uow;
        _currentUser = currentUser;
        _fileStorage = fileStorage;
        _blockchainService = blockchainService;
    }

    public async Task<YeuCauNiemPhongBlockchainResultDto> Handle(YeuCauNiemPhongBlockchainChuTroCommand request, CancellationToken cancellationToken)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var contract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongChuTroNiemPhongSpec(request.Id, chuTroId), cancellationToken);

        if (contract == null)
        {
            throw new NotFoundException("Không tìm thấy hợp đồng để yêu cầu niêm phong.");
        }

        if (!contract.ChuTroDaKy || !contract.DaKySo || contract.TrangThai != TrangThaiHopDong.DaKy)
        {
            throw new BadRequestException("Hợp đồng phải được hai bên ký kết hoàn tất trước khi gửi yêu cầu niêm phong Blockchain.");
        }

        if (contract.DaNiemPhongBlockchain)
        {
            throw new BadRequestException("Hợp đồng này đã được niêm phong vĩnh viễn trên Blockchain từ trước.");
        }

        if (request.PdfStream != null && request.PdfLength > 0)
        {
            var ext = Path.GetExtension(request.PdfFileName ?? "").ToLower();
            if (ext != ".pdf")
            {
                throw new BadRequestException("Hệ thống chỉ chấp nhận tệp hợp đồng định dạng PDF (.pdf).");
            }

            if (request.PdfLength > 20 * 1024 * 1024)
            {
                throw new BadRequestException("Dung lượng tệp PDF không được vượt quá 20MB.");
            }

            using var ms = new MemoryStream();
            await request.PdfStream.CopyToAsync(ms, cancellationToken);
            var fileBytes = ms.ToArray();
            var fileHash = _blockchainService.ComputeBytesHash(fileBytes);

            var safeFileName = $"contract_{contract.Id}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.pdf";
            ms.Position = 0;
            var savedPath = await _fileStorage.SaveAsync(ms, "contracts", safeFileName, cancellationToken);

            contract.DuongDanFilePdf = savedPath;
            contract.TepPdfTenGoc = request.PdfFileName;
            contract.TepPdfDungLuong = request.PdfLength;
            contract.BlockchainDataHash = fileHash;
        }
        else if (string.IsNullOrEmpty(contract.BlockchainDataHash))
        {
            contract.BlockchainDataHash = _blockchainService.ComputeCanonicalContractHash(contract);
        }

        contract.YeuCauNiemPhongBlockchain = true;
        contract.NgayYeuCauNiemPhong = DateTime.UtcNow;
        contract.AdminDaDuyetNiemPhong = false;
        contract.NgayAdminDuyetNiemPhong = null;
        contract.UpdatedAt = DateTime.UtcNow;

        _hopDongRepo.Update(contract);
        await _uow.SaveChangesAsync(cancellationToken);

        return new YeuCauNiemPhongBlockchainResultDto(
            $"Đã gửi yêu cầu niêm phong hợp đồng {contract.MaHopDong} tới Ban Quản trị thành công! Mã băm tệp: {contract.BlockchainDataHash}",
            contract.YeuCauNiemPhongBlockchain,
            contract.AdminDaDuyetNiemPhong,
            contract.DaNiemPhongBlockchain,
            contract.DuongDanFilePdf,
            contract.TepPdfTenGoc,
            contract.BlockchainDataHash
        );
    }
}

public record TaoHopDongChoSinhVienCommand(TaoHopDongChuTroRequest Dto) : IRequest<TaoHopDongResultDto>;

public class TaoHopDongChoSinhVienCommandHandler : IRequestHandler<TaoHopDongChoSinhVienCommand, TaoHopDongResultDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IRepository<PhongTroEntity> _phongRepo;
    private readonly IRepository<NguoiDung> _userRepo;
    private readonly IRepository<YeuCauLienHe> _yeuCauRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public TaoHopDongChoSinhVienCommandHandler(
        IRepository<HopDongThue> hopDongRepo,
        IRepository<PhongTroEntity> phongRepo,
        IRepository<NguoiDung> userRepo,
        IRepository<YeuCauLienHe> yeuCauRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _hopDongRepo = hopDongRepo;
        _phongRepo = phongRepo;
        _userRepo = userRepo;
        _yeuCauRepo = yeuCauRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<TaoHopDongResultDto> Handle(TaoHopDongChoSinhVienCommand request, CancellationToken cancellationToken)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var dto = request.Dto;

        var phong = await _phongRepo.FirstOrDefaultAsync(new PhongTroTaoHopDongSpec(dto.PhongTroId, chuTroId), cancellationToken);
        if (phong == null)
        {
            throw new NotFoundException("Không tìm thấy phòng trọ này của bạn.");
        }

        if (phong.ChiPhi == null || phong.ChiPhi.GiaDienKwh <= 0 || phong.ChiPhi.GiaNuocKhoi <= 0)
        {
            throw new BadRequestException("Phòng trọ này chưa có đầy đủ bảng chi phí điện, nước hợp lệ. Vui lòng cập nhật đầy đủ chi phí phòng trước khi tạo hợp đồng.");
        }

        NguoiDung? sinhVien = null;
        YeuCauLienHe? yeuCau = null;

        if (!string.IsNullOrWhiteSpace(dto.YeuCauLienHeId))
        {
            var foundYc = await _yeuCauRepo.FindAsync(x => x.Id == dto.YeuCauLienHeId && !x.IsDeleted && x.PhongTro != null && x.PhongTro.ChuTroId == chuTroId, cancellationToken);
            yeuCau = foundYc.FirstOrDefault();
        }

        if (!string.IsNullOrWhiteSpace(dto.SinhVienId))
        {
            var users = await _userRepo.FindAsync(u => u.Id == dto.SinhVienId && !u.IsDeleted, cancellationToken);
            sinhVien = users.FirstOrDefault();
        }

        if (sinhVien == null && yeuCau != null)
        {
            if (!string.IsNullOrWhiteSpace(yeuCau.SinhVienId))
            {
                var users = await _userRepo.FindAsync(u => u.Id == yeuCau.SinhVienId && !u.IsDeleted, cancellationToken);
                sinhVien = users.FirstOrDefault();
            }
            if (sinhVien == null && !string.IsNullOrWhiteSpace(yeuCau.SoDienThoai))
            {
                var users = await _userRepo.FindAsync(u => u.SoDienThoai == yeuCau.SoDienThoai && !u.IsDeleted, cancellationToken);
                sinhVien = users.FirstOrDefault();
            }
            if (sinhVien == null && !string.IsNullOrWhiteSpace(yeuCau.Email))
            {
                var users = await _userRepo.FindAsync(u => u.Email == yeuCau.Email && !u.IsDeleted, cancellationToken);
                sinhVien = users.FirstOrDefault();
            }
        }

        if (sinhVien == null)
        {
            throw new BadRequestException("Không tìm thấy tài khoản sinh viên tương ứng với lịch hẹn (SĐT/Email chưa đăng ký tài khoản Sinh viên).");
        }

        TaoHopDongResultDto? earlyResult = null;
        HopDongThue? contract = null;

        await _uow.ExecuteSerializableAsync(async txCt =>
        {
            var existingSameContract = (await _hopDongRepo.FindAsync(h => !h.IsDeleted
                && h.PhongTroId == phong.Id
                && h.SinhVienId == sinhVien.Id
                && h.TrangThai != TrangThaiHopDong.DaChamDut, txCt)).FirstOrDefault();

            if (existingSameContract != null)
            {
                earlyResult = new TaoHopDongResultDto(
                    $"Hợp đồng {existingSameContract.MaHopDong} cho sinh viên {sinhVien.HoTen} đã được khởi tạo trước đó.",
                    existingSameContract.Id,
                    existingSameContract.MaHopDong
                );
                return;
            }

            var existingStudentActive = (await _hopDongRepo.FindAsync(h => !h.IsDeleted
                && h.SinhVienId == sinhVien.Id
                && h.TrangThai != TrangThaiHopDong.DaChamDut, txCt)).FirstOrDefault();

            if (existingStudentActive != null)
            {
                throw new BadRequestException($"Sinh viên {sinhVien.HoTen} hiện đang có hợp đồng ({existingStudentActive.MaHopDong}) chưa thanh lý.");
            }

            var existingRoomActive = (await _hopDongRepo.FindAsync(h => !h.IsDeleted
                && h.PhongTroId == phong.Id
                && h.TrangThai != TrangThaiHopDong.DaChamDut, txCt)).FirstOrDefault();

            if (existingRoomActive != null)
            {
                throw new BadRequestException($"Phòng {phong.Id} hiện đã có hồ sơ hợp đồng ({existingRoomActive.MaHopDong}) đang xử lý hoặc đang thuê.");
            }

            var vnToday = ChuTroCommon.GetVietnamToday();
            var thoiHan = (dto.ThoiHanThang.HasValue && dto.ThoiHanThang.Value > 0)
                ? Math.Clamp(dto.ThoiHanThang.Value, 1, 60)
                : (phong.ThoiHanHopDongToiThieuThang > 0 ? phong.ThoiHanHopDongToiThieuThang : 6);

            DateTime ngayBatDau = vnToday;
            if (ChuTroCommon.TryParseCalendarDate(dto.NgayBatDau, out var parsedStart))
            {
                ngayBatDau = parsedStart;
            }
            else if (yeuCau?.NgayDuKienDonVao != null && yeuCau.NgayDuKienDonVao.Value.Date >= vnToday.AddDays(-7))
            {
                ngayBatDau = DateTime.SpecifyKind(yeuCau.NgayDuKienDonVao.Value.Date, DateTimeKind.Unspecified);
            }

            DateTime ngayKetThuc = ngayBatDau.AddMonths(thoiHan);
            if (ChuTroCommon.TryParseCalendarDate(dto.NgayKetThuc, out var parsedEnd) && parsedEnd > ngayBatDau)
            {
                ngayKetThuc = parsedEnd;
            }

            var ngayDongTien = Math.Clamp(dto.NgayDongTienHangThang ?? 5, 1, 28);
            var contractId = "hd-" + Guid.NewGuid().ToString("N")[..8];
            var roomCode = !string.IsNullOrWhiteSpace(phong.MaPhong) ? phong.MaPhong : phong.Id;
            var contractCode = $"HD-{ngayBatDau.Year}/{roomCode}-{Guid.NewGuid().ToString("N")[..4].ToUpper()}";

            contract = new HopDongThue
            {
                Id = contractId,
                MaHopDong = contractCode,
                PhongTroId = phong.Id,
                SinhVienId = sinhVien.Id,
                ChuTroId = chuTroId,
                NgayBatDau = ngayBatDau,
                NgayKetThuc = ngayKetThuc,
                GiaThueThang = dto.GiaThueThang ?? phong.GiaThue,
                TienDatCoc = dto.TienDatCoc ?? (phong.TienCoc > 0 ? phong.TienCoc : phong.GiaThue),
                TrangThai = TrangThaiHopDong.ChoKy,
                DaKySo = false,
                ChuTroDaKy = false,
                NgayKy = null,
                DonGiaDienThoaThuan = phong.ChiPhi.GiaDienKwh,
                DonGiaNuocThoaThuan = phong.ChiPhi.GiaNuocKhoi,
                NgayDongTienHangThang = ngayDongTien,
                HoTenKhaiBao = sinhVien.HoTen,
                TenTruong = yeuCau?.TruongHoacNgheNghiep,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = chuTroId
            };

            string thietBiJson;
            if (!string.IsNullOrWhiteSpace(dto.DanhSachThietBiJson))
            {
                thietBiJson = ThietBiBanGiaoSerializer.NormalizeJson(dto.DanhSachThietBiJson) ?? ThietBiBanGiaoSerializer.DefaultJson;
            }
            else if (dto.DanhSachThietBi != null && dto.DanhSachThietBi.Count > 0)
            {
                thietBiJson = ThietBiBanGiaoSerializer.NormalizeFromItems(dto.DanhSachThietBi);
            }
            else
            {
                thietBiJson = ThietBiBanGiaoSerializer.DefaultJson;
            }

            var bb = new BienBanBanGiao
            {
                Id = "bb-" + Guid.NewGuid().ToString("N")[..8],
                HopDongThueId = contract.Id,
                ChiSoDienBanDau = 0,
                ChiSoNuocBanDau = 0,
                DanhSachThietBiJson = thietBiJson,
                GhiChuHienTrang = "",
                SinhVienDaKyXacNhan = false,
                ChuTroDaKyXacNhan = false,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = chuTroId
            };

            contract.BienBanBanGiao = bb;
            await _hopDongRepo.AddAsync(contract, txCt);

            if (yeuCau != null)
            {
                yeuCau.TrangThai = TrangThaiLienHe.DaDong;
                yeuCau.ChuTroDaXacNhanLich = true;
                var notePrefix = string.IsNullOrWhiteSpace(yeuCau.GhiChuNoiBoChuTro) ? "" : (yeuCau.GhiChuNoiBoChuTro + " | ");
                yeuCau.GhiChuNoiBoChuTro = $"{notePrefix}Đã khởi tạo hồ sơ hợp đồng {contract.MaHopDong}";
                yeuCau.UpdatedAt = DateTime.UtcNow;
                _yeuCauRepo.Update(yeuCau);
            }

            await _uow.SaveChangesAsync(txCt);
        }, cancellationToken);

        if (earlyResult != null)
        {
            return earlyResult;
        }

        return new TaoHopDongResultDto(
            $"Đã khởi tạo hồ sơ hợp đồng {contract!.MaHopDong} cho sinh viên {sinhVien.HoTen}! Chờ người thuê điền 3 biểu mẫu và ký trước khi Chủ trọ ký xác nhận.",
            contract.Id,
            contract.MaHopDong
        );
    }
}

public record CapNhatThietBiBanGiaoCommand(string Id, CapNhatThietBiBanGiaoRequest Dto) : IRequest<CapNhatThietBiBanGiaoResultDto>;

public class CapNhatThietBiBanGiaoCommandHandler : IRequestHandler<CapNhatThietBiBanGiaoCommand, CapNhatThietBiBanGiaoResultDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public CapNhatThietBiBanGiaoCommandHandler(
        IRepository<HopDongThue> hopDongRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _hopDongRepo = hopDongRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<CapNhatThietBiBanGiaoResultDto> Handle(CapNhatThietBiBanGiaoCommand request, CancellationToken cancellationToken)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var contract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongChuTroThietBiSpec(request.Id, chuTroId), cancellationToken);

        if (contract == null)
        {
            throw new NotFoundException("Không tìm thấy hợp đồng hợp lệ của bạn.");
        }

        if (contract.TrangThai != TrangThaiHopDong.ChoKy
            || contract.ChuTroDaKy
            || (contract.BienBanBanGiao != null && (contract.BienBanBanGiao.SinhVienDaKyXacNhan || contract.BienBanBanGiao.ChuTroDaKyXacNhan)))
        {
            throw new BadRequestException("Biên bản bàn giao đã được người thuê hoặc chủ trọ ký xác nhận, không thể chỉnh sửa danh mục thiết bị nữa.");
        }

        string thietBiJson;
        if (!string.IsNullOrWhiteSpace(request.Dto.DanhSachThietBiJson))
        {
            thietBiJson = ThietBiBanGiaoSerializer.NormalizeJson(request.Dto.DanhSachThietBiJson) ?? "[]";
        }
        else if (request.Dto.DanhSachThietBi != null)
        {
            thietBiJson = ThietBiBanGiaoSerializer.NormalizeFromItems(request.Dto.DanhSachThietBi);
        }
        else
        {
            throw new BadRequestException("Vui lòng cung cấp danh mục thiết bị bàn giao.");
        }

        if (contract.BienBanBanGiao == null)
        {
            contract.BienBanBanGiao = new BienBanBanGiao
            {
                Id = "bb-" + Guid.NewGuid().ToString("N")[..8],
                HopDongThueId = contract.Id,
                ChiSoDienBanDau = 0,
                ChiSoNuocBanDau = 0,
                DanhSachThietBiJson = thietBiJson,
                GhiChuHienTrang = "",
                SinhVienDaKyXacNhan = false,
                ChuTroDaKyXacNhan = false,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = chuTroId
            };
        }
        else
        {
            contract.BienBanBanGiao.DanhSachThietBiJson = thietBiJson;
            contract.BienBanBanGiao.UpdatedAt = DateTime.UtcNow;
            contract.BienBanBanGiao.UpdatedBy = chuTroId;
        }

        contract.UpdatedAt = DateTime.UtcNow;
        contract.UpdatedBy = chuTroId;
        _hopDongRepo.Update(contract);
        await _uow.SaveChangesAsync(cancellationToken);

        return new CapNhatThietBiBanGiaoResultDto(
            "Đã cập nhật danh mục thiết bị bàn giao thành công!",
            contract.BienBanBanGiao.DanhSachThietBiJson
        );
    }
}

public record ThanhLyTraPhongChuTroCommand(string Id, ThanhLyTraPhongDto Dto) : IRequest<ThanhLyTraPhongResultDto>;

public class ThanhLyTraPhongChuTroCommandHandler : IRequestHandler<ThanhLyTraPhongChuTroCommand, ThanhLyTraPhongResultDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IRepository<PhongTroEntity> _phongRepo;
    private readonly IRepository<TinDangEntity> _tinDangRepo;
    private readonly IRepository<YeuCauLienHe> _yeuCauRepo;
    private readonly IRepository<PhanAnhSuCo> _phanAnhRepo;
    private readonly IRepository<BinhLuanPhanAnh> _binhLuanRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public ThanhLyTraPhongChuTroCommandHandler(
        IRepository<HopDongThue> hopDongRepo,
        IRepository<PhongTroEntity> phongRepo,
        IRepository<TinDangEntity> tinDangRepo,
        IRepository<YeuCauLienHe> yeuCauRepo,
        IRepository<PhanAnhSuCo> phanAnhRepo,
        IRepository<BinhLuanPhanAnh> binhLuanRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _hopDongRepo = hopDongRepo;
        _phongRepo = phongRepo;
        _tinDangRepo = tinDangRepo;
        _yeuCauRepo = yeuCauRepo;
        _phanAnhRepo = phanAnhRepo;
        _binhLuanRepo = binhLuanRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<ThanhLyTraPhongResultDto> Handle(ThanhLyTraPhongChuTroCommand request, CancellationToken cancellationToken)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var dto = request.Dto;

        var contract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongChuTroThanhLySpec(request.Id, chuTroId), cancellationToken);

        if (contract == null)
        {
            throw new NotFoundException("Không tìm thấy hợp đồng thuê này.");
        }

        if (contract.TrangThai == TrangThaiHopDong.DaChamDut)
        {
            throw new BadRequestException("Hợp đồng này đã được thanh lý trả phòng trước đó.");
        }

        var meta = HopDongMetaSerializer.Parse(contract.ThanhLyMetadataJson, contract.DuongDanFilePdf);
        if (meta.YeuCauTraPhong == null || !meta.YeuCauTraPhong.DangChoXuLy)
        {
            throw new BadRequestException("Không thể thanh lý do Người thuê (Sinh viên) chưa gửi yêu cầu trả phòng trên hệ thống. Vui lòng chờ người thuê hoàn tất gửi yêu cầu trước khi tiến hành nghiệm thu và hoàn cọc.");
        }

        double chiSoDienDau = contract.BienBanBanGiao?.ChiSoDienBanDau ?? 0;
        double chiSoNuocDau = contract.BienBanBanGiao?.ChiSoNuocBanDau ?? 0;

        if (dto.ChiSoDienCuoi < chiSoDienDau)
        {
            throw new BadRequestException($"Chỉ số điện cuối kỳ ({dto.ChiSoDienCuoi} kWh) không được nhỏ hơn chỉ số điện bàn giao ban đầu ({chiSoDienDau} kWh).");
        }

        if (dto.ChiSoNuocCuoi < chiSoNuocDau)
        {
            throw new BadRequestException($"Chỉ số nước cuối kỳ ({dto.ChiSoNuocCuoi} m³) không được nhỏ hơn chỉ số nước bàn giao ban đầu ({chiSoNuocDau} m³).");
        }

        decimal donGiaDien = contract.DonGiaDienThoaThuan ?? 3500;
        decimal donGiaNuoc = contract.DonGiaNuocThoaThuan ?? 15000;

        decimal tienDien = dto.TienDienPhatSinh ?? Math.Round((decimal)(dto.ChiSoDienCuoi - chiSoDienDau) * donGiaDien, 0);
        decimal tienNuoc = dto.TienNuocPhatSinh ?? Math.Round((decimal)(dto.ChiSoNuocCuoi - chiSoNuocDau) * donGiaNuoc, 0);
        decimal phiKhauTru = Math.Max(0, dto.PhiKhauTruKhac ?? 0);
        decimal tongKhauTru = Math.Max(0, tienDien) + Math.Max(0, tienNuoc) + phiKhauTru;

        decimal tienCocBanDau = contract.TienDatCoc;
        decimal tienCocHoanLai = dto.TienCocHoanLai ?? Math.Max(0, tienCocBanDau - tongKhauTru);
        decimal soTienCanDongThem = tongKhauTru > tienCocBanDau ? (tongKhauTru - tienCocBanDau) : 0;

        var isMaintenance = string.Equals(dto.TrangThaiPhongMoi, "DangSuaChua", StringComparison.OrdinalIgnoreCase);
        var roomStatusCode = isMaintenance ? "DangSuaChua" : "ConPhong";

        // 1. Cập nhật Biên bản thanh lý vào metadata hợp đồng
        meta.YeuCauTraPhong.DangChoXuLy = false;

        meta.BienBanThanhLy = new ThongTinThanhLyDto
        {
            NgayThanhLy = DateTime.UtcNow,
            ChiSoDienBanDau = chiSoDienDau,
            ChiSoDienCuoi = dto.ChiSoDienCuoi,
            DonGiaDien = donGiaDien,
            TienDienPhatSinh = Math.Max(0, tienDien),
            ChiSoNuocBanDau = chiSoNuocDau,
            ChiSoNuocCuoi = dto.ChiSoNuocCuoi,
            DonGiaNuoc = donGiaNuoc,
            TienNuocPhatSinh = Math.Max(0, tienNuoc),
            PhiKhauTruKhac = phiKhauTru,
            LyDoKhauTru = dto.LyDoKhauTru?.Trim(),
            TienDatCocBanDau = tienCocBanDau,
            TienCocHoanLai = Math.Max(0, tienCocHoanLai),
            SoTienSinhVienCanDongThem = soTienCanDongThem,
            TenNganHangHoanCoc = meta.YeuCauTraPhong?.TenNganHang,
            SoTaiKhoanHoanCoc = meta.YeuCauTraPhong?.SoTaiKhoanNhanCoc,
            TenChuTaiKhoanHoanCoc = meta.YeuCauTraPhong?.TenChuTaiKhoan,
            GhiChuThanhLy = dto.GhiChuThanhLy?.Trim(),
            TrangThaiPhongSauKhiTra = roomStatusCode
        };

        contract.ThanhLyMetadataJson = HopDongMetaSerializer.Serialize(meta);

        // 2. Chấm dứt hợp đồng và chuyển vào kho lưu trữ
        contract.TrangThai = TrangThaiHopDong.DaChamDut;
        contract.NgayKetThuc = DateTime.UtcNow;
        contract.UpdatedAt = DateTime.UtcNow;

        if (contract.BienBanBanGiao != null)
        {
            contract.BienBanBanGiao.ChuTroDaKyXacNhan = true;
            contract.BienBanBanGiao.UpdatedAt = DateTime.UtcNow;
        }
        _hopDongRepo.Update(contract);

        // 3. Cập nhật trạng thái phòng trọ & đồng bộ tin đăng công khai
        if (contract.PhongTro != null)
        {
            contract.PhongTro.TrangThai = isMaintenance ? TrangThaiPhong.DangSuaChua : TrangThaiPhong.ConPhong;
            contract.PhongTro.UpdatedAt = DateTime.UtcNow;

            var latestTin = contract.PhongTro.DanhSachTinDang?
                .OrderByDescending(t => t.CreatedAt)
                .FirstOrDefault(t => !t.IsDeleted);

            if (latestTin != null)
            {
                if (isMaintenance)
                {
                    if (latestTin.TrangThai == TrangThaiTinDang.DangHienThi)
                    {
                        latestTin.TrangThai = TrangThaiTinDang.TamDung;
                        latestTin.UpdatedAt = DateTime.UtcNow;
                        _tinDangRepo.Update(latestTin);
                    }
                }
                else
                {
                    if (latestTin.TrangThai == TrangThaiTinDang.TamDung && ChuTroCommon.DaDuocAdminDuyetHopLe(latestTin) && (latestTin.NgayHetHan == null || latestTin.NgayHetHan > DateTime.UtcNow))
                    {
                        latestTin.TrangThai = TrangThaiTinDang.DangHienThi;
                        latestTin.UpdatedAt = DateTime.UtcNow;
                        _tinDangRepo.Update(latestTin);
                    }
                }
            }
            _phongRepo.Update(contract.PhongTro);
        }

        // 4. Tự động đóng các yêu cầu thông báo trả phòng còn mở của sinh viên này
        var openReturnNotifs = await _yeuCauRepo.FindAsync(y => !y.IsDeleted
                    && y.PhongTroId == contract.PhongTroId
                    && y.SinhVienId == contract.SinhVienId
                    && y.Id.StartsWith("YCTP-")
                    && y.TrangThai != TrangThaiLienHe.DaDong, cancellationToken);

        foreach (var notif in openReturnNotifs)
        {
            notif.TrangThai = TrangThaiLienHe.DaDong;
            notif.GhiChuNoiBoChuTro = $"Đã hoàn tất kiểm tra phòng & lập biên bản thanh lý hợp đồng {contract.MaHopDong} (Hoàn cọc: {meta.BienBanThanhLy.TienCocHoanLai:N0}đ).";
            notif.UpdatedAt = DateTime.UtcNow;
            _yeuCauRepo.Update(notif);
        }

        // 5. Kích hoạt cơ chế đếm ngược 24h tự động xóa toàn bộ tin nhắn & phản ánh của ĐÚNG PHÒNG NÀY
        var expiryTimeUtc = DateTime.SpecifyKind(DateTime.UtcNow.AddHours(24), DateTimeKind.Utc);
        var relatedTickets = await _phanAnhRepo.FindAsync(p => !p.IsDeleted
                    && p.PhongTroId == contract.PhongTroId
                    && p.SinhVienId == contract.SinhVienId, cancellationToken);

        foreach (var ticket in relatedTickets)
        {
            ticket.ThoiGianTuDongXoa = expiryTimeUtc;
            ticket.TrangThai = TrangThaiPhanAnh.DaGiaiQuyet;
            ticket.UpdatedAt = DateTime.UtcNow;
            _phanAnhRepo.Update(ticket);

            var cleanupNotice = new BinhLuanPhanAnh
            {
                Id = Guid.NewGuid().ToString(),
                PhanAnhSuCoId = ticket.Id,
                NguoiGuiId = chuTroId,
                NoiDung = "[Hệ thống] Hợp đồng thuê phòng đã được Chủ trọ nghiệm thu và hoàn tất thanh lý. Trong 24h các tin nhắn và ảnh phản ánh sẽ được lưu giữ để đối soát; sau 24h toàn bộ dữ liệu trò chuyện của phòng này sẽ tự động xóa vĩnh viễn ở cả 2 phía để giải phóng bộ nhớ.",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = chuTroId
            };
            await _binhLuanRepo.AddAsync(cleanupNotice, cancellationToken);
        }

        await _uow.SaveChangesAsync(cancellationToken);

        var roomStatusLabel = isMaintenance ? "Đang sửa chữa" : "Còn phòng";
        return new ThanhLyTraPhongResultDto(
            $"Đã hoàn tất thanh lý hợp đồng {contract.MaHopDong}! Phòng trọ đã được chuyển sang trạng thái '{roomStatusLabel}' và hồ sơ đã lưu vào kho Lưu trữ.",
            contract.PhongTro?.TrangThai.ToString(),
            meta.BienBanThanhLy.TienCocHoanLai,
            meta.BienBanThanhLy
        );
    }
}

public record CapNhatThoiHanHopDongChuTroCommand(string Id, CapNhatThoiHanHopDongDto Dto) : IRequest<CapNhatThoiHanHopDongResultDto>;

public class CapNhatThoiHanHopDongChuTroCommandHandler : IRequestHandler<CapNhatThoiHanHopDongChuTroCommand, CapNhatThoiHanHopDongResultDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public CapNhatThoiHanHopDongChuTroCommandHandler(
        IRepository<HopDongThue> hopDongRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _hopDongRepo = hopDongRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<CapNhatThoiHanHopDongResultDto> Handle(CapNhatThoiHanHopDongChuTroCommand request, CancellationToken cancellationToken)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var contract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongChuTroThoiHanSpec(request.Id, chuTroId), cancellationToken);

        if (contract == null)
            throw new NotFoundException("Không tìm thấy hợp đồng thuê phòng.");

        if (contract.TrangThai != TrangThaiHopDong.ChoKy || contract.DaKySo || contract.ChuTroDaKy)
            throw new BadRequestException("Hợp đồng đã được người thuê hoặc chủ trọ ký xác nhận, không thể chỉnh sửa thời hạn.");

        if (ChuTroCommon.TryParseCalendarDate(request.Dto.NgayBatDau, out var sDate))
            contract.NgayBatDau = sDate;

        if (ChuTroCommon.TryParseCalendarDate(request.Dto.NgayKetThuc, out var eDate))
        {
            if (eDate <= contract.NgayBatDau)
                throw new BadRequestException("Ngày kết thúc phải lớn hơn ngày bắt đầu.");
            contract.NgayKetThuc = eDate;
        }
        else if (request.Dto.ThoiHanThang.HasValue && request.Dto.ThoiHanThang.Value > 0)
        {
            contract.NgayKetThuc = contract.NgayBatDau.AddMonths(Math.Clamp(request.Dto.ThoiHanThang.Value, 1, 60));
        }

        if (request.Dto.NgayDongTienHangThang.HasValue)
            contract.NgayDongTienHangThang = Math.Clamp(request.Dto.NgayDongTienHangThang.Value, 1, 28);

        contract.UpdatedAt = DateTime.UtcNow;
        _hopDongRepo.Update(contract);
        await _uow.SaveChangesAsync(cancellationToken);

        return new CapNhatThoiHanHopDongResultDto(
            "Đã cập nhật thời hạn hợp đồng thành công!",
            contract.NgayBatDau,
            contract.NgayKetThuc,
            contract.NgayDongTienHangThang
        );
    }
}

public record GiaHanHopDongChuTroResultDto(
    string ThongBao,
    bool DaGiaHan,
    string? HopDongCuId,
    string? HopDongMoiId,
    string? MaHopDongMoi,
    DateTime? NgayBatDauMoi,
    DateTime? NgayKetThucMoi,
    decimal? GiaThueMoi
);

public record GiaHanHopDongChuTroCommand(string Id, GiaHanHopDongChuTroDto Dto) : IRequest<GiaHanHopDongChuTroResultDto>;

public class GiaHanHopDongChuTroCommandHandler : IRequestHandler<GiaHanHopDongChuTroCommand, GiaHanHopDongChuTroResultDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IRepository<BienBanBanGiao> _bienBanRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public GiaHanHopDongChuTroCommandHandler(
        IRepository<HopDongThue> hopDongRepo,
        IRepository<BienBanBanGiao> bienBanRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _hopDongRepo = hopDongRepo;
        _bienBanRepo = bienBanRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<GiaHanHopDongChuTroResultDto> Handle(GiaHanHopDongChuTroCommand request, CancellationToken cancellationToken)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var dto = request.Dto;

        GiaHanHopDongChuTroResultDto? result = null;
        await _uow.ExecuteSerializableAsync(async txCt =>
        {
            var contract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongChuTroThanhLySpec(request.Id, chuTroId), txCt);
            if (contract == null)
                throw new NotFoundException("Không tìm thấy hợp đồng thuê phòng.");

            if (contract.TrangThai != TrangThaiHopDong.DaKy || !contract.ChuTroDaKy)
                throw new BadRequestException("Chỉ có thể gia hạn hợp đồng đang ở trạng thái Đã ký hiệu lực.");

            var meta = HopDongMetaSerializer.Parse(contract.ThanhLyMetadataJson, contract.DuongDanFilePdf);
            if (meta.YeuCauTraPhong?.DangChoXuLy == true)
                throw new BadRequestException("Hợp đồng đang có yêu cầu trả phòng chờ xử lý, không thể gia hạn.");

            if (!dto.ChapNhan)
            {
                if (meta.YeuCauGiaHan == null || !meta.YeuCauGiaHan.DangChoXuLy)
                    throw new BadRequestException("Hiện không có yêu cầu gia hạn nào đang chờ xử lý để từ chối.");

                meta.YeuCauGiaHan.DangChoXuLy = false;
                meta.YeuCauGiaHan.TrangThaiXuLy = "TuChoi";
                meta.YeuCauGiaHan.PhanHoiChuTro = dto.GhiChu?.Trim();
                meta.YeuCauGiaHan.NgayXuLy = DateTime.UtcNow;

                contract.ThanhLyMetadataJson = HopDongMetaSerializer.Serialize(meta);
                contract.UpdatedAt = DateTime.UtcNow;
                _hopDongRepo.Update(contract);
                await _uow.SaveChangesAsync(txCt);

                result = new GiaHanHopDongChuTroResultDto(
                    "Đã từ chối yêu cầu gia hạn hợp đồng.",
                    false,
                    contract.Id,
                    null,
                    null,
                    null,
                    null,
                    null
                );
                return;
            }

            var vnToday = ChuTroCommon.GetVietnamToday();
            var ngayBatDauMoi = contract.NgayKetThuc.Date >= vnToday ? contract.NgayKetThuc.Date : vnToday;
            DateTime ngayKetThucMoi;

            if (ChuTroCommon.TryParseCalendarDate(dto.NgayKetThucMoi, out var parsedEnd))
            {
                ngayKetThucMoi = parsedEnd;
            }
            else if (dto.SoThangGiaHan.HasValue && dto.SoThangGiaHan.Value > 0)
            {
                ngayKetThucMoi = ngayBatDauMoi.AddMonths(Math.Clamp(dto.SoThangGiaHan.Value, 1, 60));
            }
            else if (meta.YeuCauGiaHan?.DangChoXuLy == true)
            {
                ngayKetThucMoi = meta.YeuCauGiaHan.NgayKetThucDeXuat.Date;
            }
            else
            {
                ngayKetThucMoi = ngayBatDauMoi.AddMonths(6);
            }

            if (ngayKetThucMoi <= ngayBatDauMoi || ngayKetThucMoi.Date < vnToday)
                throw new BadRequestException("Ngày kết thúc gia hạn phải lớn hơn ngày bắt đầu kỳ mới và từ hôm nay trở đi.");

            var (maHopDongMoi, lanGiaHanThu) = TaoMaHopDongGiaHan(contract.MaHopDong);
            var giaThueMoi = (dto.GiaThueMoi.HasValue && dto.GiaThueMoi.Value > 0) ? dto.GiaThueMoi.Value : contract.GiaThueThang;
            var newContractId = "hd-" + Guid.NewGuid().ToString("N")[..10];

            var newMeta = new HopDongLifecycleMeta
            {
                ThongTinGiaHan = new ThongTinGiaHanKeThuaDto
                {
                    LaHopDongGiaHan = true,
                    HopDongGocId = contract.Id,
                    MaHopDongGoc = contract.MaHopDong,
                    LanGiaHanThu = lanGiaHanThu,
                    NgayGiaHan = DateTime.UtcNow,
                    GiaThueCu = contract.GiaThueThang,
                    GiaThueMoi = giaThueMoi
                }
            };

            var newContract = new HopDongThue
            {
                Id = newContractId,
                MaHopDong = maHopDongMoi,
                PhongTroId = contract.PhongTroId,
                SinhVienId = contract.SinhVienId,
                ChuTroId = contract.ChuTroId,
                NgayBatDau = ngayBatDauMoi,
                NgayKetThuc = ngayKetThucMoi,
                GiaThueThang = giaThueMoi,
                TienDatCoc = contract.TienDatCoc,
                TrangThai = TrangThaiHopDong.ChoKy,
                DaKySo = false,
                ChuTroDaKy = false,
                NgayKy = null,
                DonGiaDienThoaThuan = contract.DonGiaDienThoaThuan,
                DonGiaNuocThoaThuan = contract.DonGiaNuocThoaThuan,
                NgayDongTienHangThang = contract.NgayDongTienHangThang,
                HoTenKhaiBao = contract.HoTenKhaiBao,
                SoCCCD = contract.SoCCCD,
                NgaySinh = contract.NgaySinh,
                GioiTinh = contract.GioiTinh,
                HoKhauThuongTru = contract.HoKhauThuongTru,
                TenTruong = contract.TenTruong,
                LopKhoa = contract.LopKhoa,
                MaSoSinhVien = contract.MaSoSinhVien,
                NguoiLienHeKhanCap = contract.NguoiLienHeKhanCap,
                SdtPhuHuynh = contract.SdtPhuHuynh,
                AnhCccdMatTruocUrl = contract.AnhCccdMatTruocUrl,
                AnhCccdMatSauUrl = contract.AnhCccdMatSauUrl,
                AnhTheSinhVienUrl = contract.AnhTheSinhVienUrl,
                ThanhLyMetadataJson = HopDongMetaSerializer.Serialize(newMeta),
                CreatedAt = DateTime.UtcNow,
                CreatedBy = chuTroId
            };

            var oldBb = contract.BienBanBanGiao;
            var newBb = new BienBanBanGiao
            {
                Id = "bb-" + Guid.NewGuid().ToString("N")[..8],
                HopDongThueId = newContract.Id,
                ChiSoDienBanDau = oldBb?.ChiSoDienBanDau ?? 0,
                ChiSoNuocBanDau = oldBb?.ChiSoNuocBanDau ?? 0,
                DanhSachThietBiJson = ThietBiBanGiaoSerializer.NormalizeJson(oldBb?.DanhSachThietBiJson) ?? ThietBiBanGiaoSerializer.DefaultJson,
                HinhAnhBanGiaoJson = oldBb?.HinhAnhBanGiaoJson,
                GhiChuHienTrang = oldBb?.GhiChuHienTrang ?? string.Empty,
                SinhVienDaKyXacNhan = false,
                ChuTroDaKyXacNhan = false,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = chuTroId
            };

            // Cập nhật hợp đồng cũ sang DaChamDut và bảo toàn PDF / Blockchain / Hóa đơn cũ
            if (meta.YeuCauGiaHan != null && meta.YeuCauGiaHan.DangChoXuLy)
            {
                meta.YeuCauGiaHan.DangChoXuLy = false;
                meta.YeuCauGiaHan.TrangThaiXuLy = "DaDuyet";
                meta.YeuCauGiaHan.PhanHoiChuTro = dto.GhiChu?.Trim();
                meta.YeuCauGiaHan.NgayXuLy = DateTime.UtcNow;
                meta.YeuCauGiaHan.HopDongMoiId = newContract.Id;
                meta.YeuCauGiaHan.MaHopDongMoi = newContract.MaHopDong;
            }
            meta.ThongTinGiaHan ??= new ThongTinGiaHanKeThuaDto();
            meta.ThongTinGiaHan.DaGiaHanSangId = newContract.Id;
            meta.ThongTinGiaHan.DaGiaHanSangMa = newContract.MaHopDong;

            contract.ThanhLyMetadataJson = HopDongMetaSerializer.Serialize(meta);
            contract.TrangThai = TrangThaiHopDong.DaChamDut;
            contract.UpdatedAt = DateTime.UtcNow;

            _hopDongRepo.Update(contract);
            await _hopDongRepo.AddAsync(newContract, txCt);
            await _bienBanRepo.AddAsync(newBb, txCt);
            await _uow.SaveChangesAsync(txCt);

            result = new GiaHanHopDongChuTroResultDto(
                $"Đã tạo hợp đồng gia hạn {newContract.MaHopDong} (trạng thái Chờ ký)! Sinh viên và Chủ trọ vui lòng ký xác nhận lại để hợp đồng mới có hiệu lực.",
                true,
                contract.Id,
                newContract.Id,
                newContract.MaHopDong,
                newContract.NgayBatDau,
                newContract.NgayKetThuc,
                newContract.GiaThueThang
            );
        }, cancellationToken);

        return result!;
    }

    private static (string MaHopDongMoi, int LanGiaHan) TaoMaHopDongGiaHan(string maCu)
    {
        var match = System.Text.RegularExpressions.Regex.Match(maCu ?? string.Empty, @"^(.*)-GH(\d+)$");
        if (match.Success && int.TryParse(match.Groups[2].Value, out var current))
        {
            var next = current + 1;
            return ($"{match.Groups[1].Value}-GH{next}", next);
        }
        return ($"{maCu}-GH1", 1);
    }
}


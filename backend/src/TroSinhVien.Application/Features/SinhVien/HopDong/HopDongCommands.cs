using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;
using PhongTroEntity = TroSinhVien.Domain.Entities.PhongTro;

namespace TroSinhVien.Application.Features.SinhVien.HopDong;

public record UploadFileItem(Stream Stream, string FileName, long Length);

public record UploadAnhGiayToCommand(IReadOnlyList<UploadFileItem> Files) : IRequest<IReadOnlyList<string>>;

public class UploadAnhGiayToCommandHandler : IRequestHandler<UploadAnhGiayToCommand, IReadOnlyList<string>>
{
    private readonly IFileStorageService _fileStorage;
    private readonly ICurrentUserService _currentUser;

    public UploadAnhGiayToCommandHandler(IFileStorageService fileStorage, ICurrentUserService currentUser)
    {
        _fileStorage = fileStorage;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<string>> Handle(UploadAnhGiayToCommand request, CancellationToken cancellationToken)
    {
        SinhVienCommon.LaySinhVienId(_currentUser);

        if (request.Files == null || request.Files.Count == 0)
        {
            throw new BadRequestException("Vui lòng chọn ít nhất 1 ảnh để tải lên.");
        }

        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var uploadedUrls = new List<string>();

        foreach (var file in request.Files)
        {
            if (file.Length == 0) continue;
            var ext = Path.GetExtension(file.FileName).ToLower();
            if (!allowedExtensions.Contains(ext))
            {
                throw new BadRequestException($"Định dạng tệp '{ext}' không được hỗ trợ. Chỉ chấp nhận .jpg, .jpeg, .png, .webp.");
            }

            if (file.Length > 5 * 1024 * 1024)
            {
                throw new BadRequestException($"Tệp '{file.FileName}' vượt quá dung lượng tối đa 5MB.");
            }

            var uniqueFileName = $"doc_{DateTime.UtcNow:yyyyMMdd}_{Guid.NewGuid().ToString("N")[..8]}{ext}";
            var url = await _fileStorage.SaveAsync(file.Stream, "documents", uniqueFileName, cancellationToken);
            uploadedUrls.Add(url);
        }

        return uploadedUrls;
    }
}

public record DatPhongVaKhoiTaoHopDongCommand(DatPhongRequestDto Dto) : IRequest<DatPhongResultDto>;

public class DatPhongVaKhoiTaoHopDongCommandHandler : IRequestHandler<DatPhongVaKhoiTaoHopDongCommand, DatPhongResultDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IRepository<PhongTroEntity> _phongRepo;
    private readonly IRepository<NguoiDung> _userRepo;
    private readonly IRepository<YeuCauLienHe> _yeuCauRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public DatPhongVaKhoiTaoHopDongCommandHandler(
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

    public async Task<DatPhongResultDto> Handle(DatPhongVaKhoiTaoHopDongCommand request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);
        var dto = request.Dto;

        var sinhVien = await _userRepo.GetByIdAsync(sinhVienId, cancellationToken);
        if (sinhVien == null) throw new UnauthorizedException("Phiên đăng nhập không hợp lệ.");

        HopDongThue? contract = null;

        await _uow.ExecuteSerializableAsync(async txCt =>
        {
            // 1. Kiểm tra xem sinh viên đã có hợp đồng thuê phòng nào đang hiệu lực không
            var hopDongHienTai = (await _hopDongRepo.FindAsync(h => h.SinhVienId == sinhVienId && h.TrangThai != TrangThaiHopDong.DaChamDut && !h.IsDeleted, txCt)).FirstOrDefault();
            if (hopDongHienTai != null)
            {
                throw new BadRequestException($"Bạn hiện đang có hợp đồng thuê phòng đang chạy ({hopDongHienTai.MaHopDong}). Vui lòng hoàn tất hoặc thanh lý trước khi đặt phòng mới.");
            }

            // 2. Tìm thông tin phòng trọ
            var phong = await _phongRepo.FirstOrDefaultAsync(new PhongTroDatPhongSpec(dto.PhongTroId), txCt);
            if (phong == null)
            {
                throw new NotFoundException("Không tìm thấy phòng trọ này trong hệ thống.");
            }

            if (phong.ChiPhi == null || phong.ChiPhi.GiaDienKwh <= 0 || phong.ChiPhi.GiaNuocKhoi <= 0)
            {
                throw new BadRequestException("Phòng trọ này chưa được chủ trọ cấu hình đầy đủ bảng chi phí điện, nước nên chưa thể khởi tạo hợp đồng.");
            }

            var hopDongHienHuu = (await _hopDongRepo.FindAsync(h => h.PhongTroId == phong.Id && h.TrangThai != TrangThaiHopDong.DaChamDut && !h.IsDeleted, txCt)).FirstOrDefault();
            if (hopDongHienHuu != null && hopDongHienHuu.SinhVienId != sinhVienId)
            {
                throw new BadRequestException("Phòng trọ này hiện đang có người khác thuê và hợp đồng đang hoạt động. Vui lòng chọn phòng khác.");
            }

            // 2.5 Kiểm tra lịch hẹn đã xác nhận
            var lichHens = await _yeuCauRepo.FindAsync(y => y.PhongTroId == phong.Id
                        && (y.SinhVienId == sinhVienId || y.SoDienThoai == sinhVien.SoDienThoai)
                        && (y.ChuTroDaXacNhanLich || y.TrangThai == TrangThaiLienHe.DaPhanHoi)
                        && !y.IsDeleted, txCt);

            if (!string.IsNullOrEmpty(dto.YeuCauLienHeId))
            {
                lichHens = lichHens.Where(y => y.Id == dto.YeuCauLienHeId).ToList();
            }

            var lichHenHopLe = lichHens.OrderByDescending(y => y.CreatedAt).FirstOrDefault();
            if (lichHenHopLe == null)
            {
                throw new BadRequestException("Bạn cần đặt lịch hẹn xem phòng và chờ chủ trọ bấm 'Xác nhận lịch hẹn' trước khi tiến hành tạo hồ sơ hợp đồng thuê trọ.");
            }

            // 3. Khởi tạo hợp đồng thuê mới
            var vnToday = SinhVienCommon.GetVietnamToday();
            var thoiHan = (dto.ThoiHanThang.HasValue && dto.ThoiHanThang.Value > 0)
                ? Math.Clamp(dto.ThoiHanThang.Value, 1, 60)
                : (phong.ThoiHanHopDongToiThieuThang > 0 ? phong.ThoiHanHopDongToiThieuThang : 6);

            DateTime ngayBatDau = vnToday;
            if (SinhVienCommon.TryParseCalendarDate(dto.NgayBatDau, out var parsedStart))
            {
                ngayBatDau = parsedStart;
            }
            else if (lichHenHopLe.NgayDuKienDonVao.HasValue && lichHenHopLe.NgayDuKienDonVao.Value.Date >= vnToday.AddDays(-7))
            {
                ngayBatDau = DateTime.SpecifyKind(lichHenHopLe.NgayDuKienDonVao.Value.Date, DateTimeKind.Unspecified);
            }

            DateTime ngayKetThuc = ngayBatDau.AddMonths(thoiHan);
            if (SinhVienCommon.TryParseCalendarDate(dto.NgayKetThuc, out var parsedEnd) && parsedEnd > ngayBatDau)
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
                SinhVienId = sinhVienId,
                ChuTroId = phong.ChuTroId,
                NgayBatDau = ngayBatDau,
                NgayKetThuc = ngayKetThuc,
                GiaThueThang = phong.GiaThue,
                TienDatCoc = phong.TienCoc > 0 ? phong.TienCoc : phong.GiaThue,
                TrangThai = TrangThaiHopDong.ChoKy,
                DaKySo = false,
                ChuTroDaKy = false,
                NgayKy = null,
                DonGiaDienThoaThuan = phong.ChiPhi.GiaDienKwh,
                DonGiaNuocThoaThuan = phong.ChiPhi.GiaNuocKhoi,
                NgayDongTienHangThang = ngayDongTien,
                HoTenKhaiBao = !string.IsNullOrWhiteSpace(sinhVien.HoTen) ? sinhVien.HoTen : "",
                SoCCCD = sinhVien.SoCccd ?? "",
                TenTruong = !string.IsNullOrWhiteSpace(sinhVien.TruongHoc) ? sinhVien.TruongHoc : (lichHenHopLe.TruongHoacNgheNghiep ?? ""),
                MaSoSinhVien = sinhVien.MaSoSinhVien ?? "",
                HoKhauThuongTru = sinhVien.QueQuan ?? "",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = sinhVienId
            };

            var bb = new BienBanBanGiao
            {
                Id = "bb-" + Guid.NewGuid().ToString("N")[..8],
                HopDongThueId = contract.Id,
                ChiSoDienBanDau = 0,
                ChiSoNuocBanDau = 0,
                DanhSachThietBiJson = "[{\"ten\":\"Chìa khóa phòng & thẻ/vân tay cổng\",\"tinhTrang\":\"Đầy đủ\",\"dat\":true},{\"ten\":\"Hệ thống đèn chiếu sáng & ổ cắm điện\",\"tinhTrang\":\"Hoạt động tốt\",\"dat\":true},{\"ten\":\"Quạt / Máy điều hòa không khí\",\"tinhTrang\":\"Hoạt động tốt\",\"dat\":true},{\"ten\":\"Thiết bị vệ sinh (lavabo, vòi sen, bồn cầu)\",\"tinhTrang\":\"Không rò rỉ\",\"dat\":true},{\"ten\":\"Cửa chính, cửa sổ & chốt an toàn\",\"tinhTrang\":\"Nguyên vẹn\",\"dat\":true},{\"ten\":\"Tường sơn & gạch nền phòng trọ\",\"tinhTrang\":\"Sạch sẽ, nguyên vẹn\",\"dat\":true}]",
                GhiChuHienTrang = "",
                SinhVienDaKyXacNhan = false,
                ChuTroDaKyXacNhan = false,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = sinhVienId
            };

            contract.BienBanBanGiao = bb;
            await _hopDongRepo.AddAsync(contract, txCt);

            // 4. Đóng lịch hẹn đã chuyển thành hồ sơ hợp đồng
            lichHenHopLe.SinhVienId = sinhVienId;
            lichHenHopLe.TrangThai = TrangThaiLienHe.DaDong;
            lichHenHopLe.ChuTroDaXacNhanLich = true;
            lichHenHopLe.SinhVienDaXacNhanLich = true;
            lichHenHopLe.ThoiGianSinhVienXacNhan ??= DateTime.UtcNow;
            lichHenHopLe.GhiChuNoiBoChuTro = string.IsNullOrWhiteSpace(lichHenHopLe.GhiChuNoiBoChuTro)
                ? $"Đã chuyển sang lập hợp đồng {contract.MaHopDong}"
                : $"{lichHenHopLe.GhiChuNoiBoChuTro} | Đã chuyển sang lập hợp đồng {contract.MaHopDong}";
            lichHenHopLe.UpdatedAt = DateTime.UtcNow;
            _yeuCauRepo.Update(lichHenHopLe);

            await _uow.SaveChangesAsync(txCt);
        }, cancellationToken);

        // Nạp lại hợp đồng đầy đủ quan hệ để map
        var fullContract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongSinhVienChiTietSpec(contract!.Id, sinhVienId), cancellationToken);

        return new DatPhongResultDto(
            $"Khởi tạo hồ sơ hợp đồng {contract.MaHopDong} thành công! Vui lòng điền lần lượt 3 biểu mẫu và lưu lại để gửi chủ trọ ký xác nhận.",
            SinhVienCommon.MapToHopDongDto(fullContract ?? contract)
        );
    }
}

public record KhaiBaoTamTruCt01Command(CapNhatTamTruCt01Dto Dto) : IRequest<KhaiBaoTamTruResultDto>;

public class KhaiBaoTamTruCt01CommandHandler : IRequestHandler<KhaiBaoTamTruCt01Command, KhaiBaoTamTruResultDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IRepository<NguoiDung> _userRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public KhaiBaoTamTruCt01CommandHandler(
        IRepository<HopDongThue> hopDongRepo,
        IRepository<NguoiDung> userRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _hopDongRepo = hopDongRepo;
        _userRepo = userRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<KhaiBaoTamTruResultDto> Handle(KhaiBaoTamTruCt01Command request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);
        var dto = request.Dto;

        var contract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongSinhVienActiveTrackingSpec(sinhVienId), cancellationToken);
        if (contract == null)
            throw new NotFoundException("Không tìm thấy hợp đồng đang hoạt động để khai báo tạm trú.");

        if (contract.TrangThai != TrangThaiHopDong.ChoKy
            || contract.ChuTroDaKy
            || (contract.DaKySo && contract.BienBanBanGiao?.SinhVienDaKyXacNhan == true))
            throw new BadRequestException("Hồ sơ hợp đồng đã được ký xác nhận, không thể chỉnh sửa thông tin khai báo CT01 nữa.");

        contract.HoTenKhaiBao = dto.HoTenKhaiBao?.Trim();
        contract.SoCCCD = dto.SoCCCD?.Trim();
        if (SinhVienCommon.TryParseCalendarDate(dto.NgaySinh, out var ns))
            contract.NgaySinh = ns;
        contract.GioiTinh = dto.GioiTinh?.Trim();
        contract.HoKhauThuongTru = dto.HoKhauThuongTru?.Trim();
        contract.TenTruong = dto.TenTruong?.Trim();
        contract.LopKhoa = dto.LopKhoa?.Trim();
        contract.MaSoSinhVien = dto.MaSoSinhVien?.Trim();
        contract.NguoiLienHeKhanCap = dto.NguoiLienHeKhanCap?.Trim();
        contract.SdtPhuHuynh = dto.SdtPhuHuynh?.Trim();
        contract.AnhCccdMatTruocUrl = dto.AnhCccdMatTruocUrl;
        contract.AnhCccdMatSauUrl = dto.AnhCccdMatSauUrl;
        contract.AnhTheSinhVienUrl = dto.AnhTheSinhVienUrl;
        contract.UpdatedAt = DateTime.UtcNow;

        _hopDongRepo.Update(contract);

        // Đồng bộ dữ liệu người dùng
        var sv = await _userRepo.GetByIdAsync(sinhVienId, cancellationToken);
        if (sv != null)
        {
            if (!string.IsNullOrWhiteSpace(contract.SoCCCD)) sv.SoCccd = contract.SoCCCD;
            if (!string.IsNullOrWhiteSpace(contract.HoKhauThuongTru)) sv.QueQuan = contract.HoKhauThuongTru;
            if (!string.IsNullOrWhiteSpace(contract.TenTruong)) sv.TruongHoc = contract.TenTruong;
            if (!string.IsNullOrWhiteSpace(contract.MaSoSinhVien)) sv.MaSoSinhVien = contract.MaSoSinhVien;
            if (!string.IsNullOrWhiteSpace(contract.HoTenKhaiBao)) sv.HoTen = contract.HoTenKhaiBao;
            if (contract.NgaySinh.HasValue) sv.NgaySinh = contract.NgaySinh.Value;
            sv.UpdatedAt = DateTime.UtcNow;
            _userRepo.Update(sv);
        }

        await _uow.SaveChangesAsync(cancellationToken);

        var fullContract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongSinhVienChiTietSpec(contract.Id, sinhVienId), cancellationToken);

        return new KhaiBaoTamTruResultDto(
            "Đã lưu hồ sơ khai báo tạm trú CT01 thành công!",
            SinhVienCommon.MapToHopDongDto(fullContract ?? contract)
        );
    }
}

public record CapNhatThoiHanHopDongSinhVienCommand(CapNhatThoiHanHopDongDto Dto) : IRequest<CapNhatThoiHanResultDto>;

public class CapNhatThoiHanHopDongSinhVienCommandHandler : IRequestHandler<CapNhatThoiHanHopDongSinhVienCommand, CapNhatThoiHanResultDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public CapNhatThoiHanHopDongSinhVienCommandHandler(
        IRepository<HopDongThue> hopDongRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _hopDongRepo = hopDongRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<CapNhatThoiHanResultDto> Handle(CapNhatThoiHanHopDongSinhVienCommand request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);
        var dto = request.Dto;

        var contract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongSinhVienActiveTrackingSpec(sinhVienId), cancellationToken);
        if (contract == null)
            throw new NotFoundException("Không tìm thấy hợp đồng đang hoạt động.");

        if (contract.TrangThai != TrangThaiHopDong.ChoKy || contract.DaKySo || contract.ChuTroDaKy)
            throw new BadRequestException("Hợp đồng đã được ký xác nhận, không thể sửa đổi thời hạn hợp đồng nữa.");

        if (SinhVienCommon.TryParseCalendarDate(dto.NgayBatDau, out var sDate))
            contract.NgayBatDau = sDate;

        if (SinhVienCommon.TryParseCalendarDate(dto.NgayKetThuc, out var eDate))
        {
            if (eDate <= contract.NgayBatDau)
                throw new BadRequestException("Ngày kết thúc phải lớn hơn ngày bắt đầu hợp đồng.");
            contract.NgayKetThuc = eDate;
        }
        else if (dto.ThoiHanThang.HasValue && dto.ThoiHanThang.Value > 0)
        {
            contract.NgayKetThuc = contract.NgayBatDau.AddMonths(Math.Clamp(dto.ThoiHanThang.Value, 1, 60));
        }

        if (dto.NgayDongTienHangThang.HasValue)
            contract.NgayDongTienHangThang = Math.Clamp(dto.NgayDongTienHangThang.Value, 1, 28);

        contract.UpdatedAt = DateTime.UtcNow;
        _hopDongRepo.Update(contract);
        await _uow.SaveChangesAsync(cancellationToken);

        var fullContract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongSinhVienChiTietSpec(contract.Id, sinhVienId), cancellationToken);

        return new CapNhatThoiHanResultDto(
            "Đã cập nhật thời hạn hợp đồng thành công!",
            contract.NgayBatDau,
            contract.NgayKetThuc,
            contract.NgayDongTienHangThang,
            SinhVienCommon.MapToHopDongDto(fullContract ?? contract)
        );
    }
}

public record KyHopDongSinhVienCommand(KyHopDongDto Dto) : IRequest<KyHopDongResultDto>;

public class KyHopDongSinhVienCommandHandler : IRequestHandler<KyHopDongSinhVienCommand, KyHopDongResultDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public KyHopDongSinhVienCommandHandler(
        IRepository<HopDongThue> hopDongRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _hopDongRepo = hopDongRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<KyHopDongResultDto> Handle(KyHopDongSinhVienCommand request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);
        var dto = request.Dto;

        var contract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongSinhVienActiveTrackingSpec(sinhVienId), cancellationToken);
        if (contract == null)
            throw new NotFoundException("Không tìm thấy hợp đồng đang hoạt động để ký xác nhận.");

        if (contract.TrangThai != TrangThaiHopDong.ChoKy || contract.DaKySo || contract.ChuTroDaKy)
            throw new BadRequestException("Hợp đồng điện tử đã được ký xác nhận trước đó, không thể sửa đổi lại.");

        if (contract.NgayKetThuc.Date < SinhVienCommon.GetVietnamToday())
            throw new BadRequestException($"Hợp đồng đã quá ngày kết thúc ({contract.NgayKetThuc:dd/MM/yyyy}), không thể ký xác nhận. Vui lòng cập nhật lại thời hạn hợp đồng trước khi ký.");

        if (!dto.DongYDieuKhoan)
            throw new BadRequestException("Bạn cần xác nhận đồng ý với tất cả điều khoản hợp đồng trước khi ký.");

        contract.DaKySo = true;
        contract.NgayKy ??= DateTime.UtcNow;
        contract.UpdatedAt = DateTime.UtcNow;

        _hopDongRepo.Update(contract);
        await _uow.SaveChangesAsync(cancellationToken);

        var fullContract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongSinhVienChiTietSpec(contract.Id, sinhVienId), cancellationToken);

        return new KyHopDongResultDto(
            "Ký xác nhận hợp đồng điện tử thành công! Chờ chủ trọ ký xác nhận để hợp đồng có hiệu lực.",
            SinhVienCommon.MapToHopDongDto(fullContract ?? contract)
        );
    }
}

public record KyBienBanBanGiaoCommand(KyBienBanBanGiaoDto Dto) : IRequest<KyBienBanBanGiaoResultDto>;

public class KyBienBanBanGiaoCommandHandler : IRequestHandler<KyBienBanBanGiaoCommand, KyBienBanBanGiaoResultDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IRepository<PhongTroEntity> _phongRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public KyBienBanBanGiaoCommandHandler(
        IRepository<HopDongThue> hopDongRepo,
        IRepository<PhongTroEntity> phongRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _hopDongRepo = hopDongRepo;
        _phongRepo = phongRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<KyBienBanBanGiaoResultDto> Handle(KyBienBanBanGiaoCommand request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);
        var dto = request.Dto;

        var contract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongSinhVienActiveTrackingSpec(sinhVienId), cancellationToken);
        if (contract == null || contract.BienBanBanGiao == null)
            throw new NotFoundException("Không tìm thấy biên bản bàn giao cần lưu.");

        if (!dto.XacNhanChiSo)
            throw new BadRequestException("Bạn cần xác nhận đồng ý với các chỉ số đo đạc ban đầu.");

        var bb = contract.BienBanBanGiao;
        if (contract.TrangThai != TrangThaiHopDong.ChoKy || contract.ChuTroDaKy || bb.SinhVienDaKyXacNhan || bb.ChuTroDaKyXacNhan)
            throw new BadRequestException("Biên bản bàn giao đã được ký xác nhận, không thể chỉnh sửa lại nữa.");

        if (contract.NgayKetThuc.Date < SinhVienCommon.GetVietnamToday())
            throw new BadRequestException($"Hợp đồng đã quá ngày kết thúc ({contract.NgayKetThuc:dd/MM/yyyy}), không thể ký biên bản bàn giao. Vui lòng cập nhật lại thời hạn hợp đồng trước khi ký.");

        bb.SinhVienDaKyXacNhan = true;
        bb.NgayKyXacNhan = DateTime.UtcNow;
        bb.ChiSoDienBanDau = Math.Max(0, dto.ChiSoDienBanDau);
        bb.ChiSoNuocBanDau = Math.Max(0, dto.ChiSoNuocBanDau);

        if (!string.IsNullOrWhiteSpace(dto.DanhSachThietBiJson))
        {
            bb.DanhSachThietBiJson = ThietBiBanGiaoSerializer.NormalizeJson(dto.DanhSachThietBiJson);
        }

        if (!string.IsNullOrWhiteSpace(dto.DanhSachAnhBanGiaoJson))
        {
            bb.HinhAnhBanGiaoJson = dto.DanhSachAnhBanGiaoJson;
        }
        else if (dto.DanhSachAnhBanGiao != null)
        {
            bb.HinhAnhBanGiaoJson = System.Text.Json.JsonSerializer.Serialize(dto.DanhSachAnhBanGiao);
        }

        if (dto.GhiChuHienTrang != null)
        {
            bb.GhiChuHienTrang = dto.GhiChuHienTrang.Trim();
        }
        bb.UpdatedAt = DateTime.UtcNow;

        if (contract.DaKySo && contract.ChuTroDaKy && bb.SinhVienDaKyXacNhan && bb.ChuTroDaKyXacNhan)
        {
            contract.TrangThai = TrangThaiHopDong.DaKy;
            var phong = await _phongRepo.GetByIdAsync(contract.PhongTroId, cancellationToken);
            if (phong != null)
            {
                phong.TrangThai = TrangThaiPhong.DaChoThue;
                _phongRepo.Update(phong);
            }
        }
        else
        {
            contract.TrangThai = TrangThaiHopDong.ChoKy;
        }

        contract.UpdatedAt = DateTime.UtcNow;
        _hopDongRepo.Update(contract);
        await _uow.SaveChangesAsync(cancellationToken);

        var bbDto = ThietBiBanGiaoSerializer.ToBienBanDto(bb);

        return new KyBienBanBanGiaoResultDto("Đã lưu biên bản bàn giao và xác nhận thông tin phòng trọ thành công!", bbDto);
    }
}

public record YeuCauTraPhongCommand(YeuCauTraPhongDto Dto) : IRequest<YeuCauTraPhongResultDto>;

public class YeuCauTraPhongCommandHandler : IRequestHandler<YeuCauTraPhongCommand, YeuCauTraPhongResultDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IRepository<NguoiDung> _userRepo;
    private readonly IRepository<YeuCauLienHe> _yeuCauRepo;
    private readonly IRepository<PhanAnhSuCo> _phanAnhRepo;
    private readonly IRepository<BinhLuanPhanAnh> _binhLuanRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public YeuCauTraPhongCommandHandler(
        IRepository<HopDongThue> hopDongRepo,
        IRepository<NguoiDung> userRepo,
        IRepository<YeuCauLienHe> yeuCauRepo,
        IRepository<PhanAnhSuCo> phanAnhRepo,
        IRepository<BinhLuanPhanAnh> binhLuanRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _hopDongRepo = hopDongRepo;
        _userRepo = userRepo;
        _yeuCauRepo = yeuCauRepo;
        _phanAnhRepo = phanAnhRepo;
        _binhLuanRepo = binhLuanRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<YeuCauTraPhongResultDto> Handle(YeuCauTraPhongCommand request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);
        var dto = request.Dto;

        if (string.IsNullOrWhiteSpace(dto.LyDoTraPhong))
            throw new BadRequestException("Vui lòng chọn hoặc nhập lý do trả phòng.");

        var contract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongSinhVienYeuCauTraPhongSpec(sinhVienId), cancellationToken);
        if (contract == null)
            throw new BadRequestException("Chỉ có thể gửi yêu cầu trả phòng khi hợp đồng đã được cả 2 bên ký xác nhận và đang có hiệu lực.");

        DateTime ngayHen = DateTime.UtcNow.AddDays(15);
        if (!string.IsNullOrWhiteSpace(dto.NgayTraPhongDuKien))
        {
            var rawDate = dto.NgayTraPhongDuKien.Trim();
            string[] formats = { "yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "yyyy/MM/dd" };
            if (DateTime.TryParseExact(rawDate, formats, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var dExact))
            {
                ngayHen = dExact;
            }
            else if (DateTime.TryParse(rawDate, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out var dIso))
            {
                ngayHen = dIso.ToLocalTime().Date;
            }
            else if (DateTime.TryParse(rawDate, new System.Globalization.CultureInfo("vi-VN"), System.Globalization.DateTimeStyles.None, out var dVi))
            {
                ngayHen = dVi;
            }
        }

        var sv = await _userRepo.GetByIdAsync(sinhVienId, cancellationToken);
        var meta = HopDongMetaSerializer.Parse(contract.ThanhLyMetadataJson, contract.DuongDanFilePdf);

        var bankInfoText = !string.IsNullOrWhiteSpace(dto.SoTaiKhoanNhanCoc)
            ? $"STK {dto.SoTaiKhoanNhanCoc.Trim()} ({(dto.TenNganHang ?? "Ngân hàng").Trim()} - {(dto.TenChuTaiKhoan ?? sv?.HoTen ?? "").Trim()})"
            : "Nhận tiền mặt trực tiếp khi bàn giao phòng";

        var loiNhan = $"[YÊU CẦU TRẢ PHÒNG - HĐ {contract.MaHopDong}] Ngày dự kiến trả phòng: {ngayHen:dd/MM/yyyy}. Lý do: {dto.LyDoTraPhong.Trim()}. Hoàn trả tiền cọc: {bankInfoText}." +
                      (!string.IsNullOrWhiteSpace(dto.GhiChuThem) ? $" Ghi chú thêm: {dto.GhiChuThem.Trim()}" : "");

        YeuCauLienHe? existingYctp = null;
        if (!string.IsNullOrWhiteSpace(meta.YeuCauTraPhong?.YeuCauLienHeId))
        {
            var found = await _yeuCauRepo.FindAsync(y => y.Id == meta.YeuCauTraPhong.YeuCauLienHeId && !y.IsDeleted, cancellationToken);
            existingYctp = found.FirstOrDefault();
        }
        if (existingYctp == null)
        {
            var found = await _yeuCauRepo.FindAsync(y => y.Id.StartsWith("YCTP-")
                                          && y.PhongTroId == contract.PhongTroId
                                          && y.SinhVienId == sinhVienId
                                          && y.TrangThai != TrangThaiLienHe.DaDong
                                          && !y.IsDeleted, cancellationToken);
            existingYctp = found.FirstOrDefault();
        }

        if (existingYctp != null)
        {
            existingYctp.NgayDuKienDonVao = ngayHen;
            existingYctp.KhungGioLienHe = $"Trả phòng: {ngayHen:dd/MM/yyyy}";
            existingYctp.LoiNhan = loiNhan;
            existingYctp.TrangThai = TrangThaiLienHe.Moi;
            existingYctp.UpdatedAt = DateTime.UtcNow;
            _yeuCauRepo.Update(existingYctp);
        }
        else
        {
            existingYctp = new YeuCauLienHe
            {
                Id = "YCTP-" + Guid.NewGuid().ToString("N")[..8].ToUpper(),
                PhongTroId = contract.PhongTroId,
                SinhVienId = sinhVienId,
                HoTenNguoiLienHe = !string.IsNullOrWhiteSpace(contract.HoTenKhaiBao) ? contract.HoTenKhaiBao : (sv?.HoTen ?? "Sinh viên"),
                SoDienThoai = sv?.SoDienThoai ?? "",
                Email = sv?.Email,
                KhungGioLienHe = $"Trả phòng: {ngayHen:dd/MM/yyyy}",
                NgayDuKienDonVao = ngayHen,
                LoiNhan = loiNhan,
                TrangThai = TrangThaiLienHe.Moi,
                CreatedAt = DateTime.UtcNow
            };
            await _yeuCauRepo.AddAsync(existingYctp, cancellationToken);
        }

        meta.YeuCauTraPhong = new ThongTinYeuCauTraPhongDto
        {
            NgayGuiYeuCau = DateTime.UtcNow,
            NgayTraPhongDuKien = ngayHen,
            LyDoTraPhong = dto.LyDoTraPhong.Trim(),
            TenNganHang = dto.TenNganHang?.Trim(),
            SoTaiKhoanNhanCoc = dto.SoTaiKhoanNhanCoc?.Trim(),
            TenChuTaiKhoan = dto.TenChuTaiKhoan?.Trim(),
            GhiChuThem = dto.GhiChuThem?.Trim(),
            DangChoXuLy = true,
            YeuCauLienHeId = existingYctp.Id
        };

        contract.ThanhLyMetadataJson = HopDongMetaSerializer.Serialize(meta);
        contract.UpdatedAt = DateTime.UtcNow;
        _hopDongRepo.Update(contract);

        var chats = await _phanAnhRepo.FindAsync(p => !p.IsDeleted
                                      && p.PhongTroId == contract.PhongTroId
                                      && p.SinhVienId == sinhVienId
                                      && p.NoiTiepNhan != "Quản trị viên"
                                      && p.TrangThai != TrangThaiPhanAnh.DaGiaiQuyet, cancellationToken);
        var activeChat = chats.FirstOrDefault();
        if (activeChat != null)
        {
            var returnNoticeComment = new BinhLuanPhanAnh
            {
                Id = Guid.NewGuid().ToString(),
                PhanAnhSuCoId = activeChat.Id,
                NguoiGuiId = sinhVienId,
                NoiDung = $"[Hệ thống] Sinh viên đã gửi yêu cầu trả phòng (Dự kiến: {ngayHen:dd/MM/yyyy}). Lý do: {dto.LyDoTraPhong.Trim()}. Hoàn cọc qua: {bankInfoText}.",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = sinhVienId
            };
            activeChat.UpdatedAt = DateTime.UtcNow;
            _phanAnhRepo.Update(activeChat);
            await _binhLuanRepo.AddAsync(returnNoticeComment, cancellationToken);
        }

        await _uow.SaveChangesAsync(cancellationToken);

        return new YeuCauTraPhongResultDto(
            "Đã gửi yêu cầu trả phòng tới Chủ trọ thành công! Chủ trọ sẽ kiểm tra hiện trạng phòng, chốt chỉ số điện nước cuối kỳ và hoàn trả tiền đặt cọc.",
            ngayHen,
            meta.YeuCauTraPhong
        );
    }
}

public record HuyYeuCauTraPhongCommand : IRequest<string>;

public class HuyYeuCauTraPhongCommandHandler : IRequestHandler<HuyYeuCauTraPhongCommand, string>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IRepository<YeuCauLienHe> _yeuCauRepo;
    private readonly IRepository<PhanAnhSuCo> _phanAnhRepo;
    private readonly IRepository<BinhLuanPhanAnh> _binhLuanRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public HuyYeuCauTraPhongCommandHandler(
        IRepository<HopDongThue> hopDongRepo,
        IRepository<YeuCauLienHe> yeuCauRepo,
        IRepository<PhanAnhSuCo> phanAnhRepo,
        IRepository<BinhLuanPhanAnh> binhLuanRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _hopDongRepo = hopDongRepo;
        _yeuCauRepo = yeuCauRepo;
        _phanAnhRepo = phanAnhRepo;
        _binhLuanRepo = binhLuanRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<string> Handle(HuyYeuCauTraPhongCommand request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);

        var contract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongSinhVienDaKySpec(sinhVienId), cancellationToken);
        if (contract == null)
            throw new NotFoundException("Không tìm thấy hợp đồng đang hiệu lực.");

        var meta = HopDongMetaSerializer.Parse(contract.ThanhLyMetadataJson, contract.DuongDanFilePdf);
        if (meta.YeuCauTraPhong == null || !meta.YeuCauTraPhong.DangChoXuLy)
            throw new BadRequestException("Hiện không có yêu cầu trả phòng nào đang chờ xử lý.");

        var yctpId = meta.YeuCauTraPhong.YeuCauLienHeId;
        meta.YeuCauTraPhong.DangChoXuLy = false;
        contract.ThanhLyMetadataJson = HopDongMetaSerializer.Serialize(meta);
        contract.UpdatedAt = DateTime.UtcNow;
        _hopDongRepo.Update(contract);

        var openNotifs = await _yeuCauRepo.FindAsync(y => !y.IsDeleted
                    && y.PhongTroId == contract.PhongTroId
                    && y.SinhVienId == sinhVienId
                    && (y.Id == yctpId || y.Id.StartsWith("YCTP-"))
                    && y.TrangThai != TrangThaiLienHe.DaDong, cancellationToken);

        foreach (var notif in openNotifs)
        {
            notif.TrangThai = TrangThaiLienHe.DaDong;
            notif.GhiChuNoiBoChuTro = "[Sinh viên đã rút lại yêu cầu trả phòng, tiếp tục thuê theo hợp đồng]";
            notif.UpdatedAt = DateTime.UtcNow;
            _yeuCauRepo.Update(notif);
        }

        var chats = await _phanAnhRepo.FindAsync(p => !p.IsDeleted
                                  && p.PhongTroId == contract.PhongTroId
                                  && p.SinhVienId == sinhVienId
                                  && p.NoiTiepNhan != "Quản trị viên"
                                  && p.TrangThai != TrangThaiPhanAnh.DaGiaiQuyet, cancellationToken);
        var activeChat = chats.FirstOrDefault();
        if (activeChat != null)
        {
            var cancelNotice = new BinhLuanPhanAnh
            {
                Id = Guid.NewGuid().ToString(),
                PhanAnhSuCoId = activeChat.Id,
                NguoiGuiId = sinhVienId,
                NoiDung = "[Hệ thống] Sinh viên đã rút lại yêu cầu trả phòng. Hợp đồng tiếp tục duy trì bình thường.",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = sinhVienId
            };
            activeChat.UpdatedAt = DateTime.UtcNow;
            _phanAnhRepo.Update(activeChat);
            await _binhLuanRepo.AddAsync(cancelNotice, cancellationToken);
        }

        await _uow.SaveChangesAsync(cancellationToken);

        return "Đã rút lại yêu cầu trả phòng thành công! Hợp đồng thuê phòng của bạn vẫn tiếp tục có hiệu lực bình thường.";
    }
}

public record YeuCauGiaHanHopDongCommand(YeuCauGiaHanHopDongDto Dto) : IRequest<HopDongThueChiTietDto>;

public class YeuCauGiaHanHopDongCommandHandler : IRequestHandler<YeuCauGiaHanHopDongCommand, HopDongThueChiTietDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public YeuCauGiaHanHopDongCommandHandler(
        IRepository<HopDongThue> hopDongRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _hopDongRepo = hopDongRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<HopDongThueChiTietDto> Handle(YeuCauGiaHanHopDongCommand request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);
        var dto = request.Dto;

        var contract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongSinhVienYeuCauTraPhongSpec(sinhVienId), cancellationToken);
        if (contract == null)
            throw new BadRequestException("Chỉ có thể gửi yêu cầu gia hạn khi hợp đồng đã được hai bên ký xác nhận và đang có hiệu lực.");

        var meta = HopDongMetaSerializer.Parse(contract.ThanhLyMetadataJson, contract.DuongDanFilePdf);
        if (meta.YeuCauTraPhong?.DangChoXuLy == true)
            throw new BadRequestException("Hợp đồng đang có yêu cầu trả phòng chờ xử lý. Vui lòng hủy yêu cầu trả phòng trước khi yêu cầu gia hạn.");

        var vnToday = SinhVienCommon.GetVietnamToday();
        var baseStartDate = contract.NgayKetThuc.Date >= vnToday ? contract.NgayKetThuc.Date : vnToday;
        DateTime ngayKetThucDeXuat;
        int? soThang = null;

        if (SinhVienCommon.TryParseCalendarDate(dto.NgayKetThucMoi, out var parsedEnd))
        {
            ngayKetThucDeXuat = parsedEnd;
        }
        else
        {
            var months = Math.Clamp(dto.SoThangGiaHan ?? 6, 1, 60);
            soThang = months;
            ngayKetThucDeXuat = baseStartDate.AddMonths(months);
        }

        if (ngayKetThucDeXuat <= baseStartDate || ngayKetThucDeXuat < vnToday)
            throw new BadRequestException("Ngày kết thúc gia hạn đề xuất phải lớn hơn ngày hết hạn hiện tại và từ hôm nay trở đi.");

        meta.YeuCauGiaHan = new ThongTinYeuCauGiaHanDto
        {
            DangChoXuLy = true,
            NgayGuiYeuCau = DateTime.UtcNow,
            SoThangGiaHan = soThang ?? dto.SoThangGiaHan,
            NgayKetThucDeXuat = ngayKetThucDeXuat,
            GhiChuSinhVien = dto.GhiChu?.Trim(),
            TrangThaiXuLy = "ChoDuyet"
        };

        contract.ThanhLyMetadataJson = HopDongMetaSerializer.Serialize(meta);
        contract.UpdatedAt = DateTime.UtcNow;
        _hopDongRepo.Update(contract);
        await _uow.SaveChangesAsync(cancellationToken);

        var full = await _hopDongRepo.FirstOrDefaultAsync(new HopDongSinhVienChiTietSpec(contract.Id, sinhVienId), cancellationToken);
        return SinhVienCommon.MapToHopDongDto(full ?? contract);
    }
}

public record HuyYeuCauGiaHanHopDongCommand() : IRequest<HopDongThueChiTietDto>;

public class HuyYeuCauGiaHanHopDongCommandHandler : IRequestHandler<HuyYeuCauGiaHanHopDongCommand, HopDongThueChiTietDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public HuyYeuCauGiaHanHopDongCommandHandler(
        IRepository<HopDongThue> hopDongRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _hopDongRepo = hopDongRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<HopDongThueChiTietDto> Handle(HuyYeuCauGiaHanHopDongCommand request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);
        var contract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongSinhVienDaKySpec(sinhVienId), cancellationToken);
        if (contract == null)
            throw new NotFoundException("Không tìm thấy hợp đồng đang hiệu lực.");

        var meta = HopDongMetaSerializer.Parse(contract.ThanhLyMetadataJson, contract.DuongDanFilePdf);
        if (meta.YeuCauGiaHan == null || !meta.YeuCauGiaHan.DangChoXuLy)
            throw new BadRequestException("Hiện không có yêu cầu gia hạn nào đang chờ xử lý.");

        meta.YeuCauGiaHan.DangChoXuLy = false;
        meta.YeuCauGiaHan.TrangThaiXuLy = "DaHuy";
        meta.YeuCauGiaHan.NgayXuLy = DateTime.UtcNow;

        contract.ThanhLyMetadataJson = HopDongMetaSerializer.Serialize(meta);
        contract.UpdatedAt = DateTime.UtcNow;
        _hopDongRepo.Update(contract);
        await _uow.SaveChangesAsync(cancellationToken);

        var full = await _hopDongRepo.FirstOrDefaultAsync(new HopDongSinhVienChiTietSpec(contract.Id, sinhVienId), cancellationToken);
        return SinhVienCommon.MapToHopDongDto(full ?? contract);
    }
}

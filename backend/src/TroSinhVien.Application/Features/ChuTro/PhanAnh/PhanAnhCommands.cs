using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;

namespace TroSinhVien.Application.Features.ChuTro.PhanAnh;

public record MoTroChuyenVoiNguoiThueCommand(MoTroChuyenTrucTiepDto Dto) : IRequest<MoTroChuyenResultDto>;

public class MoTroChuyenVoiNguoiThueCommandHandler : IRequestHandler<MoTroChuyenVoiNguoiThueCommand, MoTroChuyenResultDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IRepository<PhanAnhSuCo> _phanAnhRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public MoTroChuyenVoiNguoiThueCommandHandler(
        IRepository<HopDongThue> hopDongRepo,
        IRepository<PhanAnhSuCo> phanAnhRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _hopDongRepo = hopDongRepo;
        _phanAnhRepo = phanAnhRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<MoTroChuyenResultDto> Handle(MoTroChuyenVoiNguoiThueCommand request, CancellationToken cancellationToken)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        if (string.IsNullOrWhiteSpace(request.Dto.PhongTroId))
            throw new BadRequestException("Vui lòng chọn phòng đang cho thuê để nhắn tin.");

        var activeContract = await _hopDongRepo.FirstOrDefaultAsync(
            new HopDongChuTroActiveByRoomSpec(chuTroId, request.Dto.PhongTroId), cancellationToken);

        if (activeContract == null)
            throw new BadRequestException("Phòng này hiện chưa có người thuê đang hoạt động.");

        var existingOpen = await _phanAnhRepo.FirstOrDefaultAsync(
            new PhanAnhChuTroOpenChatSpec(activeContract.PhongTroId, activeContract.SinhVienId), cancellationToken);

        if (existingOpen != null)
        {
            return new MoTroChuyenResultDto(
                "Đã mở cuộc trò chuyện với người thuê.",
                existingOpen.Id,
                PhanAnhCommonHelper.MapToPhanAnhChuTroDto(existingOpen)
            );
        }

        var vnNow = ChuTroCommon.GetVietnamNow();
        var prefix = "TN-" + vnNow.ToString("yyMMdd");
        var existingWithPrefix = await _phanAnhRepo.FindAsync(p => p.MaPhieu.StartsWith(prefix), cancellationToken);
        int seq = existingWithPrefix.Count + 1;
        var maPhieu = $"{prefix}-{seq:D2}";

        while (await _phanAnhRepo.AnyAsync(new PhanAnhMaPhieuSpec(maPhieu), cancellationToken))
        {
            seq++;
            maPhieu = $"{prefix}-{seq:D2}";
        }

        var nowUtc = DateTime.UtcNow;
        var chatTicket = new PhanAnhSuCo
        {
            Id = Guid.NewGuid().ToString(),
            MaPhieu = maPhieu,
            PhongTroId = activeContract.PhongTroId,
            SinhVienId = activeContract.SinhVienId,
            NoiTiepNhan = "Chủ trọ",
            PhanLoai = "Trao đổi trực tiếp",
            MucDo = MucDoKhanCap.BinhThuong,
            TieuDe = !string.IsNullOrWhiteSpace(request.Dto.TieuDe) ? request.Dto.TieuDe.Trim() : $"Nhắn tin trực tiếp — Phòng {activeContract.PhongTroId}",
            MoTa = !string.IsNullOrWhiteSpace(request.Dto.TinNhanDauTien) ? request.Dto.TinNhanDauTien.Trim() : $"Kênh trao đổi trực tiếp giữa Chủ trọ và người thuê phòng {activeContract.PhongTroId}.",
            TrangThai = TrangThaiPhanAnh.DangXuLy,
            CreatedAt = nowUtc,
            UpdatedAt = nowUtc,
            CreatedBy = chuTroId
        };

        await _phanAnhRepo.AddAsync(chatTicket, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        var reloaded = await _phanAnhRepo.FirstOrDefaultAsync(new PhanAnhChuTroChiTietSpec(chatTicket.Id, chuTroId), cancellationToken);

        return new MoTroChuyenResultDto(
            "Đã khởi tạo cuộc trò chuyện trực tiếp với người thuê!",
            reloaded!.Id,
            PhanAnhCommonHelper.MapToPhanAnhChuTroDto(reloaded)
        );
    }
}

public record ThemBinhLuanPhanAnhChuTroCommand(string Id, ThemBinhLuanDto Dto) : IRequest<ThemBinhLuanPhanAnhResultDto>;

public class ThemBinhLuanPhanAnhChuTroCommandHandler : IRequestHandler<ThemBinhLuanPhanAnhChuTroCommand, ThemBinhLuanPhanAnhResultDto>
{
    private readonly IRepository<PhanAnhSuCo> _phanAnhRepo;
    private readonly IRepository<BinhLuanPhanAnh> _binhLuanRepo;
    private readonly IRepository<NguoiDung> _userRepo;
    private readonly INotificationService _notificationService;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public ThemBinhLuanPhanAnhChuTroCommandHandler(
        IRepository<PhanAnhSuCo> phanAnhRepo,
        IRepository<BinhLuanPhanAnh> binhLuanRepo,
        IRepository<NguoiDung> userRepo,
        INotificationService notificationService,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _phanAnhRepo = phanAnhRepo;
        _binhLuanRepo = binhLuanRepo;
        _userRepo = userRepo;
        _notificationService = notificationService;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<ThemBinhLuanPhanAnhResultDto> Handle(ThemBinhLuanPhanAnhChuTroCommand request, CancellationToken cancellationToken)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        if (string.IsNullOrWhiteSpace(request.Dto.NoiDung) && string.IsNullOrWhiteSpace(request.Dto.AnhDinhKemUrl))
            throw new BadRequestException("Vui lòng nhập nội dung tin nhắn hoặc đính kèm ảnh.");

        var ticket = await _phanAnhRepo.FirstOrDefaultAsync(new PhanAnhChuTroUpdateSpec(request.Id, chuTroId), cancellationToken);

        if (ticket == null)
            throw new NotFoundException("Không tìm thấy cuộc trò chuyện hoặc phiếu phản ánh.");

        var nowUtc = DateTime.UtcNow;

        if (ticket.ThoiGianTuDongXoa != null)
        {
            if (ticket.ThoiGianTuDongXoa <= nowUtc)
            {
                throw new BadRequestException("Cuộc trò chuyện này đã hết hạn lưu trữ 24 giờ và đã được tự động dọn dẹp để giải phóng bộ nhớ.");
            }
            throw new BadRequestException("Phòng trọ này đã được nghiệm thu và thanh lý trả phòng. Cuộc trò chuyện đang trong chế độ chỉ đọc để đối soát và sẽ tự động xóa sau 24 giờ.");
        }

        var sender = await _userRepo.GetByIdAsync(chuTroId, cancellationToken);

        var comment = new BinhLuanPhanAnh
        {
            Id = Guid.NewGuid().ToString(),
            PhanAnhSuCoId = ticket.Id,
            NguoiGuiId = chuTroId,
            NoiDung = string.IsNullOrWhiteSpace(request.Dto.NoiDung) ? "📷 Đã gửi một hình ảnh" : request.Dto.NoiDung.Trim(),
            AnhDinhKemUrl = request.Dto.AnhDinhKemUrl,
            CreatedAt = nowUtc,
            CreatedBy = chuTroId
        };

        if (ticket.TrangThai == TrangThaiPhanAnh.Moi)
        {
            ticket.TrangThai = TrangThaiPhanAnh.DangXuLy;
        }
        ticket.UpdatedAt = nowUtc;

        _phanAnhRepo.Update(ticket);
        await _binhLuanRepo.AddAsync(comment, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        await _notificationService.TaoThongBaoAsync(
            ticket.SinhVienId,
            "PhanAnh",
            "Chủ trọ đã phản hồi phản ánh",
            comment.NoiDung,
            "student-dashboard.html?tab=reports",
            ticket.Id,
            cancellationToken);

        return new ThemBinhLuanPhanAnhResultDto(
            "Đã gửi tin nhắn cho người thuê!",
            comment.Id,
            new BinhLuanPhanAnhDto
            {
                Id = comment.Id,
                NguoiGuiId = chuTroId,
                HoTenNguoiGui = sender?.HoTen ?? "Chủ trọ",
                VaiTroNguoiGui = "ChuTro",
                AnhDaiDien = sender?.AnhDaiDien,
                NoiDung = comment.NoiDung,
                AnhDinhKemUrl = comment.AnhDinhKemUrl,
                CreatedAt = comment.CreatedAt
            }
        );
    }
}

public record CapNhatTrangThaiPhanAnhChuTroCommand(string Id, CapNhatTrangThaiPhanAnhChuTroDto Dto) : IRequest<CapNhatTrangThaiPhanAnhResultDto>;

public class CapNhatTrangThaiPhanAnhChuTroCommandHandler : IRequestHandler<CapNhatTrangThaiPhanAnhChuTroCommand, CapNhatTrangThaiPhanAnhResultDto>
{
    private readonly IRepository<PhanAnhSuCo> _phanAnhRepo;
    private readonly IRepository<BinhLuanPhanAnh> _binhLuanRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public CapNhatTrangThaiPhanAnhChuTroCommandHandler(
        IRepository<PhanAnhSuCo> phanAnhRepo,
        IRepository<BinhLuanPhanAnh> binhLuanRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _phanAnhRepo = phanAnhRepo;
        _binhLuanRepo = binhLuanRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<CapNhatTrangThaiPhanAnhResultDto> Handle(CapNhatTrangThaiPhanAnhChuTroCommand request, CancellationToken cancellationToken)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var ticket = await _phanAnhRepo.FirstOrDefaultAsync(new PhanAnhChuTroUpdateSpec(request.Id, chuTroId), cancellationToken);

        if (ticket == null)
            throw new NotFoundException("Không tìm thấy phiếu phản ánh.");

        if (!Enum.TryParse<TrangThaiPhanAnh>(request.Dto.TrangThai, true, out var newStatus))
        {
            newStatus = TrangThaiPhanAnh.DangXuLy;
        }

        ticket.TrangThai = newStatus;
        if (!string.IsNullOrWhiteSpace(request.Dto.PhanHoiGiaiQuyet))
        {
            ticket.PhanHoiGiaiQuyet = request.Dto.PhanHoiGiaiQuyet.Trim();
        }

        var nowUtc = DateTime.UtcNow;
        ticket.UpdatedAt = nowUtc;

        var sysText = newStatus == TrangThaiPhanAnh.DaGiaiQuyet
            ? $"[Hệ thống] Chủ trọ đã đánh dấu hoàn tất xử lý{(string.IsNullOrWhiteSpace(request.Dto.PhanHoiGiaiQuyet) ? "." : ": " + request.Dto.PhanHoiGiaiQuyet.Trim())}"
            : "[Hệ thống] Chủ trọ đã tiếp nhận và đang tiến hành xử lý.";

        await _binhLuanRepo.AddAsync(new BinhLuanPhanAnh
        {
            Id = Guid.NewGuid().ToString(),
            PhanAnhSuCoId = ticket.Id,
            NguoiGuiId = chuTroId,
            NoiDung = sysText,
            CreatedAt = nowUtc,
            CreatedBy = chuTroId
        }, cancellationToken);

        _phanAnhRepo.Update(ticket);
        await _uow.SaveChangesAsync(cancellationToken);

        return new CapNhatTrangThaiPhanAnhResultDto(
            newStatus == TrangThaiPhanAnh.DaGiaiQuyet
                ? "Đã đánh dấu hoàn tất khắc phục sự cố!"
                : "Đã cập nhật trạng thái sang Đang xử lý!",
            ticket.TrangThai.ToString()
        );
    }
}


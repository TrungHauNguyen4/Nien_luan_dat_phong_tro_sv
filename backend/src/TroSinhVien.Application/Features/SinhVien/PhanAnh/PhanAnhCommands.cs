using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Application.Features.SinhVien.HopDong;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;

namespace TroSinhVien.Application.Features.SinhVien.PhanAnh;

public record TaoPhanAnhSinhVienCommand(TaoPhanAnhSuCoDto Dto) : IRequest<TaoPhanAnhResultDto>;

public class TaoPhanAnhSinhVienCommandHandler : IRequestHandler<TaoPhanAnhSinhVienCommand, TaoPhanAnhResultDto>
{
    private readonly IRepository<PhanAnhSuCo> _phanAnhRepo;
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public TaoPhanAnhSinhVienCommandHandler(
        IRepository<PhanAnhSuCo> phanAnhRepo,
        IRepository<HopDongThue> hopDongRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _phanAnhRepo = phanAnhRepo;
        _hopDongRepo = hopDongRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<TaoPhanAnhResultDto> Handle(TaoPhanAnhSinhVienCommand request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);
        var dto = request.Dto;

        if (string.IsNullOrWhiteSpace(dto.TieuDe) || string.IsNullOrWhiteSpace(dto.MoTa))
            throw new BadRequestException("Tiêu đề và mô tả sự cố không được để trống.");

        string phongTroId = dto.PhongTroId?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(phongTroId))
        {
            var activeContract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongSinhVienHienTaiSpec(sinhVienId), cancellationToken);
            if (activeContract != null) phongTroId = activeContract.PhongTroId;
        }

        if (string.IsNullOrEmpty(phongTroId))
            throw new BadRequestException("Bạn hiện chưa có phòng trọ đang thuê để gửi phản ánh sự cố.");

        var vnNow = SinhVienCommon.GetVietnamNow();
        var prefix = "PA-" + vnNow.ToString("yyMMdd");
        var todayTickets = await _phanAnhRepo.FindAsync(p => p.MaPhieu.StartsWith(prefix), cancellationToken);
        int seq = todayTickets.Count + 1;
        var maPhieu = $"{prefix}-{seq:D2}";
        while (todayTickets.Any(p => p.MaPhieu == maPhieu))
        {
            seq++;
            maPhieu = $"{prefix}-{seq:D2}";
        }

        var nowUtc = DateTime.UtcNow;
        var ticket = new PhanAnhSuCo
        {
            Id = Guid.NewGuid().ToString(),
            MaPhieu = maPhieu,
            PhongTroId = phongTroId,
            SinhVienId = sinhVienId,
            NoiTiepNhan = dto.ResolveNoiTiepNhan(),
            PhanLoai = string.IsNullOrWhiteSpace(dto.PhanLoai) ? "Cơ sở vật chất" : dto.PhanLoai.Trim(),
            MucDo = dto.ResolveMucDo(),
            TieuDe = dto.TieuDe.Trim(),
            MoTa = dto.MoTa.Trim(),
            AnhDinhKemUrl = dto.AnhDinhKemUrl,
            TrangThai = TrangThaiPhanAnh.Moi,
            CreatedAt = nowUtc,
            UpdatedAt = nowUtc,
            CreatedBy = sinhVienId
        };

        await _phanAnhRepo.AddAsync(ticket, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        var savedTicket = await _phanAnhRepo.FirstOrDefaultAsync(new PhanAnhSinhVienChiTietSpec(ticket.Id), cancellationToken);

        return new TaoPhanAnhResultDto(
            "Gửi phản ánh sự cố thành công! Bạn có thể nhắn tin trao đổi trực tiếp với Chủ trọ ngay bên dưới.",
            ticket.Id,
            ticket.MaPhieu,
            savedTicket != null ? SinhVienCommon.MapToPhanAnhDto(savedTicket) : null
        );
    }
}

public record MoTroChuyenSinhVienCommand(MoTroChuyenTrucTiepDto? Dto) : IRequest<MoTroChuyenResultDto>;

public class MoTroChuyenSinhVienCommandHandler : IRequestHandler<MoTroChuyenSinhVienCommand, MoTroChuyenResultDto>
{
    private readonly IRepository<PhanAnhSuCo> _phanAnhRepo;
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public MoTroChuyenSinhVienCommandHandler(
        IRepository<PhanAnhSuCo> phanAnhRepo,
        IRepository<HopDongThue> hopDongRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _phanAnhRepo = phanAnhRepo;
        _hopDongRepo = hopDongRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<MoTroChuyenResultDto> Handle(MoTroChuyenSinhVienCommand request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);
        var dto = request.Dto;

        var activeContract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongSinhVienHienTaiSpec(sinhVienId), cancellationToken);
        if (activeContract == null)
            throw new BadRequestException("Bạn cần có phòng đang thuê để nhắn tin trực tiếp với Chủ trọ.");

        var existingOpen = await _phanAnhRepo.FirstOrDefaultAsync(new PhanAnhSinhVienExistingOpenSpec(sinhVienId, activeContract.PhongTroId), cancellationToken);
        if (existingOpen != null)
        {
            return new MoTroChuyenResultDto(
                "Đã mở cuộc trò chuyện với Chủ trọ.",
                existingOpen.Id,
                SinhVienCommon.MapToPhanAnhDto(existingOpen)
            );
        }

        var vnNow = SinhVienCommon.GetVietnamNow();
        var prefix = "TN-" + vnNow.ToString("yyMMdd");
        var todayChats = await _phanAnhRepo.FindAsync(p => p.MaPhieu.StartsWith(prefix), cancellationToken);
        int seq = todayChats.Count + 1;
        var maPhieu = $"{prefix}-{seq:D2}";
        while (todayChats.Any(p => p.MaPhieu == maPhieu))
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
            SinhVienId = sinhVienId,
            NoiTiepNhan = "Chủ trọ",
            PhanLoai = "Trao đổi trực tiếp",
            MucDo = MucDoKhanCap.BinhThuong,
            TieuDe = !string.IsNullOrWhiteSpace(dto?.TieuDe) ? dto.TieuDe.Trim() : $"Nhắn tin trực tiếp — Phòng {activeContract.PhongTroId}",
            MoTa = !string.IsNullOrWhiteSpace(dto?.TinNhanDauTien) ? dto.TinNhanDauTien.Trim() : "Kênh trao đổi trực tiếp giữa Người thuê và Chủ trọ.",
            TrangThai = TrangThaiPhanAnh.DangXuLy,
            CreatedAt = nowUtc,
            UpdatedAt = nowUtc,
            CreatedBy = sinhVienId
        };

        await _phanAnhRepo.AddAsync(chatTicket, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        var reloaded = await _phanAnhRepo.FirstOrDefaultAsync(new PhanAnhSinhVienChiTietSpec(chatTicket.Id), cancellationToken);

        return new MoTroChuyenResultDto(
            "Đã bắt đầu cuộc trò chuyện trực tiếp với Chủ trọ!",
            chatTicket.Id,
            reloaded != null ? SinhVienCommon.MapToPhanAnhDto(reloaded) : null
        );
    }
}

public record ThemBinhLuanSinhVienCommand(string Id, ThemBinhLuanDto Dto) : IRequest<ThemBinhLuanResultDto>;

public class ThemBinhLuanSinhVienCommandHandler : IRequestHandler<ThemBinhLuanSinhVienCommand, ThemBinhLuanResultDto>
{
    private readonly IRepository<PhanAnhSuCo> _phanAnhRepo;
    private readonly IRepository<BinhLuanPhanAnh> _binhLuanRepo;
    private readonly IRepository<NguoiDung> _userRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public ThemBinhLuanSinhVienCommandHandler(
        IRepository<PhanAnhSuCo> phanAnhRepo,
        IRepository<BinhLuanPhanAnh> binhLuanRepo,
        IRepository<NguoiDung> userRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _phanAnhRepo = phanAnhRepo;
        _binhLuanRepo = binhLuanRepo;
        _userRepo = userRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<ThemBinhLuanResultDto> Handle(ThemBinhLuanSinhVienCommand request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);
        var dto = request.Dto;

        if (string.IsNullOrWhiteSpace(dto.NoiDung) && string.IsNullOrWhiteSpace(dto.AnhDinhKemUrl))
            throw new BadRequestException("Vui lòng nhập tin nhắn hoặc đính kèm hình ảnh.");

        var ticket = await _phanAnhRepo.FirstOrDefaultAsync(new PhanAnhSinhVienTrackingSpec(request.Id, sinhVienId), cancellationToken);
        if (ticket == null)
            throw new NotFoundException("Không tìm thấy cuộc trò chuyện / phiếu phản ánh.");

        var nowUtc = DateTime.UtcNow;

        if (ticket.ThoiGianTuDongXoa != null)
        {
            if (ticket.ThoiGianTuDongXoa <= nowUtc)
                throw new BadRequestException("Cuộc trò chuyện này đã hết hạn lưu trữ 24 giờ và đã được tự động dọn dẹp để giải phóng bộ nhớ.");

            throw new BadRequestException("Phòng trọ này đã được Chủ trọ nghiệm thu và hoàn tất thanh lý. Cuộc trò chuyện đang trong chế độ chỉ đọc để đối soát và sẽ tự động xóa sau 24 giờ.");
        }

        var sender = await _userRepo.GetByIdAsync(sinhVienId, cancellationToken);

        var comment = new BinhLuanPhanAnh
        {
            Id = Guid.NewGuid().ToString(),
            PhanAnhSuCoId = ticket.Id,
            NguoiGuiId = sinhVienId,
            NoiDung = string.IsNullOrWhiteSpace(dto.NoiDung) ? "📷 Đã gửi một hình ảnh" : dto.NoiDung.Trim(),
            AnhDinhKemUrl = dto.AnhDinhKemUrl,
            CreatedAt = nowUtc,
            CreatedBy = sinhVienId
        };

        ticket.UpdatedAt = nowUtc;
        if (ticket.TrangThai == TrangThaiPhanAnh.DaGiaiQuyet)
        {
            ticket.TrangThai = TrangThaiPhanAnh.DangXuLy;
        }

        _phanAnhRepo.Update(ticket);
        await _binhLuanRepo.AddAsync(comment, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        var commentDto = new BinhLuanPhanAnhDto
        {
            Id = comment.Id,
            NguoiGuiId = sinhVienId,
            HoTenNguoiGui = sender?.HoTen ?? "Sinh viên",
            VaiTroNguoiGui = sender?.VaiTro.ToString() ?? "SinhVien",
            AnhDaiDien = sender?.AnhDaiDien,
            NoiDung = comment.NoiDung,
            AnhDinhKemUrl = comment.AnhDinhKemUrl,
            CreatedAt = comment.CreatedAt
        };

        return new ThemBinhLuanResultDto("Đã gửi tin nhắn!", comment.Id, commentDto);
    }
}

public record XacNhanHoanThanhPhanAnhCommand(string Id, DanhGiaHaiLongPhanAnhDto Dto) : IRequest<string>;

public class XacNhanHoanThanhPhanAnhCommandHandler : IRequestHandler<XacNhanHoanThanhPhanAnhCommand, string>
{
    private readonly IRepository<PhanAnhSuCo> _phanAnhRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public XacNhanHoanThanhPhanAnhCommandHandler(
        IRepository<PhanAnhSuCo> phanAnhRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _phanAnhRepo = phanAnhRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<string> Handle(XacNhanHoanThanhPhanAnhCommand request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);

        var ticket = await _phanAnhRepo.FirstOrDefaultAsync(new PhanAnhSinhVienTrackingSpec(request.Id, sinhVienId), cancellationToken);
        if (ticket == null)
            throw new NotFoundException("Không tìm thấy phiếu phản ánh.");

        ticket.TrangThai = TrangThaiPhanAnh.DaGiaiQuyet;
        ticket.DanhGiaHaiLongSao = Math.Clamp(request.Dto.DanhGiaHaiLongSao, 1, 5);
        if (!string.IsNullOrWhiteSpace(request.Dto.PhanHoiGiaiQuyet))
        {
            ticket.PhanHoiGiaiQuyet = request.Dto.PhanHoiGiaiQuyet;
        }
        ticket.UpdatedAt = DateTime.UtcNow;

        _phanAnhRepo.Update(ticket);
        await _uow.SaveChangesAsync(cancellationToken);

        return "Xác nhận đã khắc phục và đóng phiếu thành công! Cảm ơn bạn đã đánh giá.";
    }
}

public record KhieuNaiQuanTriPhanAnhCommand(string Id) : IRequest<string>;

public class KhieuNaiQuanTriPhanAnhCommandHandler : IRequestHandler<KhieuNaiQuanTriPhanAnhCommand, string>
{
    private readonly IRepository<PhanAnhSuCo> _phanAnhRepo;
    private readonly IRepository<BinhLuanPhanAnh> _binhLuanRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public KhieuNaiQuanTriPhanAnhCommandHandler(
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

    public async Task<string> Handle(KhieuNaiQuanTriPhanAnhCommand request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);

        var ticket = await _phanAnhRepo.FirstOrDefaultAsync(new PhanAnhSinhVienTrackingSpec(request.Id, sinhVienId), cancellationToken);
        if (ticket == null)
            throw new NotFoundException("Không tìm thấy phiếu phản ánh.");

        ticket.NoiTiepNhan = "Quản trị viên";
        ticket.TrangThai = TrangThaiPhanAnh.KhieuNaiQuanTri;
        ticket.MucDo = MucDoKhanCap.KhanCap;
        ticket.UpdatedAt = DateTime.UtcNow;

        var note = new BinhLuanPhanAnh
        {
            Id = Guid.NewGuid().ToString(),
            PhanAnhSuCoId = ticket.Id,
            NguoiGuiId = sinhVienId,
            NoiDung = "[Hệ thống] Sinh viên đã khiếu nại chuyển tiếp sự việc lên Quản trị viên do chưa được xử lý thỏa đáng.",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = sinhVienId
        };

        _phanAnhRepo.Update(ticket);
        await _binhLuanRepo.AddAsync(note, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return "Đã gửi khiếu nại lên Quản trị viên thành công. Quản trị viên sẽ sớm liên hệ can thiệp!";
    }
}

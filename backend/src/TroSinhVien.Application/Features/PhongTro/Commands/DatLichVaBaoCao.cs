using MediatR;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;
using TroSinhVien.Domain.Specifications;
using PhongTroEntity = TroSinhVien.Domain.Entities.PhongTro;

namespace TroSinhVien.Application.Features.PhongTro.Commands;

// ---------- Đặt lịch hẹn xem phòng ----------
public record DatLichHenCommand(
    string PhongTroId, string? HoTen, string? SoDienThoai, string? Email, string? TruongHoc,
    string? KhungGio, DateTime? NgayHen, int? SoNguoiO, string? GhiChu, string? LoiNhan)
    : IRequest<string>;

internal sealed class PhongKemHopDongSpec : BaseSpecification<PhongTroEntity>
{
    public PhongKemHopDongSpec(string id)
    {
        Include("DanhSachHopDongThue");
        Where(p => p.Id == id && !p.IsDeleted);
    }
}

public sealed class DatLichHenHandler : IRequestHandler<DatLichHenCommand, string>
{
    private readonly IRepository<PhongTroEntity> _phongTros;
    private readonly IRepository<YeuCauLienHe> _yeuCaus;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public DatLichHenHandler(
        IRepository<PhongTroEntity> phongTros, IRepository<YeuCauLienHe> yeuCaus,
        IUnitOfWork uow, ICurrentUserService currentUser)
    {
        _phongTros = phongTros;
        _yeuCaus = yeuCaus;
        _uow = uow;
        _currentUser = currentUser;
    }

    /// <returns>Mã yêu cầu vừa tạo.</returns>
    public async Task<string> Handle(DatLichHenCommand r, CancellationToken ct)
    {
        var phong = await _phongTros.FirstOrDefaultAsync(new PhongKemHopDongSpec(r.PhongTroId), ct)
            ?? throw new NotFoundException($"Không tìm thấy phòng trọ có mã {r.PhongTroId}");

        var coNguoiThue = phong.TrangThai == TrangThaiPhong.DaChoThue ||
            (phong.DanhSachHopDongThue != null && phong.DanhSachHopDongThue.Any(h =>
                !h.IsDeleted && h.TrangThai == TrangThaiHopDong.DaKy && h.ChuTroDaKy));
        if (coNguoiThue)
            throw new BadRequestException("Phòng trọ này hiện đã có người thuê, tạm thời ngưng nhận đặt lịch hẹn mới.");

        var userId = _currentUser.UserId;
        var hoTen = !string.IsNullOrWhiteSpace(r.HoTen) ? r.HoTen.Trim() : (_currentUser.UserName ?? "Khách tìm trọ");
        var sdt = r.SoDienThoai?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(hoTen) || string.IsNullOrWhiteSpace(sdt))
            throw new BadRequestException("Vui lòng nhập họ tên và số điện thoại liên hệ.");

        var yeuCau = new YeuCauLienHe
        {
            Id = "Y" + new Random().Next(100, 999) + Guid.NewGuid().ToString("N")[..4].ToUpper(),
            PhongTroId = r.PhongTroId,
            SinhVienId = string.IsNullOrEmpty(userId) ? null : userId,
            HoTenNguoiLienHe = hoTen,
            SoDienThoai = sdt,
            Email = r.Email?.Trim(),
            TruongHoacNgheNghiep = r.TruongHoc?.Trim(),
            KhungGioLienHe = r.KhungGio ?? "Bất kỳ lúc nào",
            NgayDuKienDonVao = r.NgayHen ?? DateTime.UtcNow.AddDays(7),
            SoNguoiO = r.SoNguoiO > 0 ? r.SoNguoiO.Value : 1,
            LoiNhan = !string.IsNullOrWhiteSpace(r.GhiChu) ? r.GhiChu.Trim() : r.LoiNhan?.Trim(),
            TrangThai = TrangThaiLienHe.Moi,
            CreatedAt = DateTime.UtcNow
        };

        await _yeuCaus.AddAsync(yeuCau, ct);
        await _uow.SaveChangesAsync(ct);

        return yeuCau.Id;
    }
}

// ---------- Báo cáo vi phạm ----------
public record BaoCaoPhongTroCommand(string PhongTroIdTrenUrl, string? PhongTroIdTrongBody, string? LyDo, string? MoTaChiTiet)
    : IRequest<string>;

internal sealed class PhongTheoIdHoacMaSpec : BaseSpecification<PhongTroEntity>
{
    public PhongTheoIdHoacMaSpec(string value, bool theoMaPhong)
    {
        if (theoMaPhong) Where(p => p.MaPhong == value && !p.IsDeleted);
        else Where(p => p.Id == value && !p.IsDeleted);
    }
}

public sealed class BaoCaoPhongTroHandler : IRequestHandler<BaoCaoPhongTroCommand, string>
{
    private readonly IRepository<PhongTroEntity> _phongTros;
    private readonly IRepository<BaoCaoViPham> _baoCaos;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public BaoCaoPhongTroHandler(
        IRepository<PhongTroEntity> phongTros, IRepository<BaoCaoViPham> baoCaos,
        IUnitOfWork uow, ICurrentUserService currentUser)
    {
        _phongTros = phongTros;
        _baoCaos = baoCaos;
        _uow = uow;
        _currentUser = currentUser;
    }

    private async Task<PhongTroEntity?> TimPhongAsync(string value, CancellationToken ct)
    {
        var byId = await _phongTros.FirstOrDefaultAsync(new PhongTheoIdHoacMaSpec(value, false), ct);
        if (byId != null) return byId;

        var byCodeList = await _phongTros.ListAsync(new PhongTheoIdHoacMaSpec(value, true), ct);
        if (byCodeList.Count > 1)
            throw new BadRequestException($"Mã phòng '{value}' bị trùng ở nhiều nhà trọ, vui lòng dùng ID phòng trọ chính xác.");
        return byCodeList.FirstOrDefault();
    }

    /// <returns>Mã báo cáo vừa tạo.</returns>
    public async Task<string> Handle(BaoCaoPhongTroCommand r, CancellationToken ct)
    {
        var lyDo = !string.IsNullOrWhiteSpace(r.LyDo) ? r.LyDo.Trim() : "";
        if (string.IsNullOrWhiteSpace(lyDo))
            throw new BadRequestException("Vui lòng chọn lý do báo cáo tin đăng.");
        if (lyDo.Length > 250)
            throw new BadRequestException("Lý do báo cáo tối đa 250 ký tự.");

        var phong = await TimPhongAsync(r.PhongTroIdTrenUrl, ct);
        if (phong == null && !string.IsNullOrWhiteSpace(r.PhongTroIdTrongBody))
            phong = await TimPhongAsync(r.PhongTroIdTrongBody, ct);

        if (phong == null)
            throw new NotFoundException("Không tìm thấy phòng trọ cần báo cáo.");

        var userId = _currentUser.UserId;
        var baoCao = new BaoCaoViPham
        {
            Id = "BC-" + Guid.NewGuid().ToString("N")[..8].ToUpper(),
            PhongTroId = phong.Id,
            NguoiBaoCaoId = string.IsNullOrEmpty(userId) ? null : userId,
            LyDo = lyDo,
            MoTaChiTiet = r.MoTaChiTiet?.Trim(),
            DaXuLy = false,
            CreatedAt = DateTime.UtcNow
        };

        await _baoCaos.AddAsync(baoCao, ct);
        await _uow.SaveChangesAsync(ct);

        return baoCao.Id;
    }
}


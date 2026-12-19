using FluentValidation;
using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;
using TroSinhVien.Domain.Specifications;

namespace TroSinhVien.Application.Features.ChuTro.TinDang;

// ---------- Specifications ----------
internal sealed class DanhSachTinDangChuTroSpec : BaseSpecification<Domain.Entities.TinDang>
{
    public DanhSachTinDangChuTroSpec(string chuTroId, TrangThaiTinDang? trangThai)
    {
        EnableSplitQuery();
        Where(t => !t.IsDeleted && t.PhongTro != null && !t.PhongTro.IsDeleted && t.PhongTro.ChuTroId == chuTroId);

        if (trangThai.HasValue)
        {
            var tt = trangThai.Value;
            Where(t => t.TrangThai == tt);
        }

        Include("PhongTro.KhuVuc");
        Include("PhongTro.DanhSachHinhAnh");
        OrderByDescending(t => t.CreatedAt);
    }
}

internal sealed class TinDangChuTroTheoIdSpec : BaseSpecification<Domain.Entities.TinDang>
{
    public TinDangChuTroTheoIdSpec(string id, string chuTroId)
    {
        EnableTracking();
        Where(t => t.Id == id && !t.IsDeleted && t.PhongTro != null && !t.PhongTro.IsDeleted && t.PhongTro.ChuTroId == chuTroId);
        Include("PhongTro");
    }
}

// ---------- 1. Lấy danh sách tin đăng ----------
public record LayDanhSachTinDangChuTroQuery(TrangThaiTinDang? TrangThai) : IRequest<IReadOnlyList<TinDangChuTroDto>>;

public sealed class LayDanhSachTinDangChuTroHandler : IRequestHandler<LayDanhSachTinDangChuTroQuery, IReadOnlyList<TinDangChuTroDto>>
{
    private readonly IRepository<Domain.Entities.TinDang> _tinDangRepo;
    private readonly ICurrentUserService _currentUser;

    public LayDanhSachTinDangChuTroHandler(IRepository<Domain.Entities.TinDang> tinDangRepo, ICurrentUserService currentUser)
    {
        _tinDangRepo = tinDangRepo;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<TinDangChuTroDto>> Handle(LayDanhSachTinDangChuTroQuery request, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var entities = await _tinDangRepo.ListAsync(new DanhSachTinDangChuTroSpec(chuTroId, request.TrangThai), ct);
        var now = DateTime.UtcNow;

        return entities.Select(t => new TinDangChuTroDto
        {
            Id = t.Id,
            PhongTroId = t.PhongTroId,
            MaPhong = t.PhongTro != null ? t.PhongTro.MaPhong : null,
            TieuDePhong = t.PhongTro != null ? t.PhongTro.TieuDe : "",
            GiaThue = t.PhongTro != null ? t.PhongTro.GiaThue : 0,
            DienTich = t.PhongTro != null ? t.PhongTro.DienTich : 0,
            TenPhuong = t.PhongTro != null && t.PhongTro.KhuVuc != null ? t.PhongTro.KhuVuc.TenPhuong : "",
            DiaChiPhong = t.PhongTro != null ? t.PhongTro.DiaChiChiTiet : "",
            HinhAnhChinh = t.PhongTro != null
                ? t.PhongTro.DanhSachHinhAnh.OrderByDescending(h => h.LaAnhChinh).ThenBy(h => h.ThuTuHienThi).Select(h => h.DuongDanAnh).FirstOrDefault()
                : null,
            LuotXem = t.PhongTro != null ? t.PhongTro.LuotXem : 0,
            TrangThai = t.TrangThai,
            TrangThaiPhong = t.PhongTro != null ? (TrangThaiPhong?)t.PhongTro.TrangThai : null,
            NgayDang = t.NgayDang,
            NgayHetHan = t.NgayHetHan,
            SoNgayHienThi = t.SoNgayHienThi,
            SoNgayConLai = t.NgayHetHan.HasValue && t.NgayHetHan.Value > now ? (t.NgayHetHan.Value - now).Days : 0,
            DaDuocDuyet = t.NgayDang != null && t.TrangThai != TrangThaiTinDang.ChoDuyet && t.TrangThai != TrangThaiTinDang.TuChoi && string.IsNullOrWhiteSpace(t.LyDoTuChoi),
            LyDoTuChoi = t.LyDoTuChoi,
            GhiChuHuongDanSuaDoi = t.GhiChuHuongDanSuaDoi,
            CreatedAt = t.CreatedAt
        }).ToList();
    }
}

// ---------- 2. Đổi trạng thái tin đăng ----------
public record DoiTrangThaiTinDangChuTroCommand(string Id, DoiTrangThaiTinDangRequest Request) : IRequest<string>;

public sealed class DoiTrangThaiTinDangChuTroHandler : IRequestHandler<DoiTrangThaiTinDangChuTroCommand, string>
{
    private readonly IRepository<Domain.Entities.TinDang> _tinDangRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public DoiTrangThaiTinDangChuTroHandler(IRepository<Domain.Entities.TinDang> tinDangRepo, IUnitOfWork uow, ICurrentUserService currentUser)
    {
        _tinDangRepo = tinDangRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<string> Handle(DoiTrangThaiTinDangChuTroCommand command, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var tin = await _tinDangRepo.FirstOrDefaultAsync(new TinDangChuTroTheoIdSpec(command.Id, chuTroId), ct)
            ?? throw new NotFoundException("Không tìm thấy tin đăng.");

        var request = command.Request;
        var newStatus = request.TrangThaiMoi.HasValue && request.TrangThaiMoi.Value != 0
            ? request.TrangThaiMoi.Value
            : request.TrangThai;

        if (newStatus == 0 || !Enum.IsDefined(typeof(TrangThaiTinDang), newStatus))
        {
            throw new BadRequestException("Trạng thái mới không hợp lệ.");
        }

        if (newStatus == TrangThaiTinDang.DangHienThi)
        {
            if (tin.TrangThai == TrangThaiTinDang.TuChoi)
            {
                throw new BadRequestException("Tin đăng đang bị Quản trị viên từ chối do vi phạm quy định. Vui lòng bấm 'Sửa phòng' hoặc 'Gửi duyệt lại' để được duyệt lại.");
            }

            if (tin.TrangThai == TrangThaiTinDang.ChoDuyet)
            {
                throw new BadRequestException("Tin đăng hiện đang nằm trong hàng đợi chờ Quản trị viên kiểm duyệt. Bạn không thể tự kích hoạt hiển thị.");
            }

            if (!ChuTroCommon.DaDuocAdminDuyetHopLe(tin))
            {
                throw new BadRequestException("Tin đăng chưa từng được Quản trị viên phê duyệt. Vui lòng bấm 'Gửi duyệt' để được xét duyệt trước khi công khai.");
            }

            if (tin.NgayHetHan.HasValue && tin.NgayHetHan.Value <= DateTime.UtcNow)
            {
                throw new BadRequestException("Tin đăng này đã hết hạn hiển thị. Vui lòng sử dụng chức năng 'Gia hạn' để tiếp tục hiển thị tin.");
            }

            tin.TrangThai = TrangThaiTinDang.DangHienThi;
        }
        else if (newStatus == TrangThaiTinDang.ChoDuyet)
        {
            tin.TrangThai = TrangThaiTinDang.ChoDuyet;
            tin.LyDoTuChoi = null;
            tin.GhiChuHuongDanSuaDoi = null;
        }
        else if (newStatus == TrangThaiTinDang.TamDung)
        {
            if (tin.TrangThai == TrangThaiTinDang.TuChoi)
            {
                throw new BadRequestException("Tin đăng đang bị từ chối, không thể chuyển sang tạm ngừng. Bạn cần sửa nội dung và gửi duyệt lại.");
            }
            tin.TrangThai = TrangThaiTinDang.TamDung;
        }
        else
        {
            tin.TrangThai = newStatus;
        }

        tin.UpdatedAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync(ct);

        return tin.TrangThai.ToString();
    }
}

// ---------- 3. Gia hạn tin đăng ----------
public record GiaHanTinDangChuTroCommand(string Id, GiaHanTinDangRequest Request) : IRequest<string?>;

public sealed class GiaHanTinDangChuTroValidator : AbstractValidator<GiaHanTinDangChuTroCommand>
{
    public GiaHanTinDangChuTroValidator()
    {
        RuleFor(x => x.Request.SoNgayGiaHan).InclusiveBetween(7, 180).WithMessage("Thời gian gia hạn từ 7 đến 180 ngày");
    }
}

public sealed class GiaHanTinDangChuTroHandler : IRequestHandler<GiaHanTinDangChuTroCommand, string?>
{
    private readonly IRepository<Domain.Entities.TinDang> _tinDangRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public GiaHanTinDangChuTroHandler(IRepository<Domain.Entities.TinDang> tinDangRepo, IUnitOfWork uow, ICurrentUserService currentUser)
    {
        _tinDangRepo = tinDangRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<string?> Handle(GiaHanTinDangChuTroCommand command, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var tin = await _tinDangRepo.FirstOrDefaultAsync(new TinDangChuTroTheoIdSpec(command.Id, chuTroId), ct)
            ?? throw new NotFoundException("Không tìm thấy tin đăng.");

        if (tin.TrangThai == TrangThaiTinDang.TuChoi)
        {
            throw new BadRequestException("Tin đăng đang bị Quản trị viên từ chối duyệt. Không thể gia hạn. Vui lòng bấm 'Sửa & Gửi duyệt lại'.");
        }

        if (tin.TrangThai == TrangThaiTinDang.ChoDuyet)
        {
            throw new BadRequestException("Tin đăng đang trong hàng đợi chờ Quản trị viên duyệt. Không thể gia hạn.");
        }

        if (!ChuTroCommon.DaDuocAdminDuyetHopLe(tin))
        {
            throw new BadRequestException("Tin đăng chưa từng được Quản trị viên phê duyệt. Vui lòng gửi duyệt để được kiểm tra trước khi gia hạn.");
        }

        var now = DateTime.UtcNow;
        if (tin.NgayHetHan.HasValue && tin.NgayHetHan.Value > now)
        {
            tin.NgayHetHan = tin.NgayHetHan.Value.AddDays(command.Request.SoNgayGiaHan);
        }
        else
        {
            tin.NgayDang = now;
            tin.NgayHetHan = now.AddDays(command.Request.SoNgayGiaHan);
        }

        tin.TrangThai = TrangThaiTinDang.DangHienThi;
        tin.SoNgayHienThi += command.Request.SoNgayGiaHan;
        tin.UpdatedAt = now;

        await _uow.SaveChangesAsync(ct);
        return tin.NgayHetHan?.ToString("dd/MM/yyyy HH:mm");
    }
}


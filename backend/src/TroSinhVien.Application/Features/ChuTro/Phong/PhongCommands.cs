using FluentValidation;
using MediatR;
using NetTopologySuite;
using NetTopologySuite.Geometries;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;
using TroSinhVien.Domain.Specifications;
using PhongTroEntity = TroSinhVien.Domain.Entities.PhongTro;
using TinDangEntity = TroSinhVien.Domain.Entities.TinDang;

namespace TroSinhVien.Application.Features.ChuTro.Phong;

// ---------- DTOs / Results ----------
public record TaoPhongTroResult(string Id, string MaPhong);
public record DonSachThungRacResult(string ThongBao, int SoLuongDaXoa, int SoLuongGiuLai);
public record UploadFileItem(Stream Stream, string FileName, long Length);

// ---------- 1. Upload ảnh phòng ----------
public record UploadAnhPhongCommand(IReadOnlyList<UploadFileItem> Files) : IRequest<IReadOnlyList<string>>;

public sealed class UploadAnhPhongHandler : IRequestHandler<UploadAnhPhongCommand, IReadOnlyList<string>>
{
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private readonly IFileStorageService _fileStorage;
    private readonly ICurrentUserService _currentUser;

    public UploadAnhPhongHandler(IFileStorageService fileStorage, ICurrentUserService currentUser)
    {
        _fileStorage = fileStorage;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<string>> Handle(UploadAnhPhongCommand request, CancellationToken ct)
    {
        _ = ChuTroCommon.LayChuTroId(_currentUser);

        if (request.Files == null || request.Files.Count == 0)
            throw new BadRequestException("Vui lòng chọn ít nhất 1 ảnh để tải lên.");

        var uploadedUrls = new List<string>();

        foreach (var file in request.Files)
        {
            if (file.Length == 0) continue;
            var ext = Path.GetExtension(file.FileName).ToLower();
            if (!AllowedExtensions.Contains(ext))
                throw new BadRequestException($"Định dạng tệp '{ext}' không được hỗ trợ. Chỉ chấp nhận .jpg, .jpeg, .png, .webp.");

            if (file.Length > 5 * 1024 * 1024)
                throw new BadRequestException($"Tệp '{file.FileName}' vượt quá dung lượng tối đa 5MB.");

            var uniqueFileName = $"room_{DateTime.UtcNow:yyyyMMdd}_{Guid.NewGuid().ToString("N")[..8]}{ext}";
            var url = await _fileStorage.SaveAsync(file.Stream, "rooms", uniqueFileName, ct);
            uploadedUrls.Add(url);
        }

        return uploadedUrls;
    }
}

// ---------- 2. Tạo phòng trọ mới ----------
public record TaoPhongTroCommand(TaoPhongTroRequest Request) : IRequest<TaoPhongTroResult>;

public sealed class PhongTroRequestValidator : AbstractValidator<TaoPhongTroRequest>
{
    public PhongTroRequestValidator()
    {
        RuleFor(x => x.TieuDe).NotEmpty().WithMessage("Tiêu đề phòng trọ là bắt buộc")
            .MaximumLength(200).WithMessage("Tiêu đề tối đa 200 ký tự");
        RuleFor(x => x.GiaThue).InclusiveBetween(100000, 50000000).WithMessage("Giá thuê phải từ 100.000 đến 50.000.000 VND");
        RuleFor(x => x.DienTich).InclusiveBetween(5, 200).WithMessage("Diện tích phải từ 5 đến 200 m²");
        RuleFor(x => x.DiaChiChiTiet).NotEmpty().WithMessage("Địa chỉ chi tiết là bắt buộc")
            .MaximumLength(250).WithMessage("Địa chỉ chi tiết tối đa 250 ký tự");
        RuleFor(x => x.GiaDienKwh)
            .NotNull().WithMessage("Vui lòng nhập đầy đủ giá điện sinh hoạt (đ/kWh)")
            .GreaterThan(0).WithMessage("Giá điện sinh hoạt phải lớn hơn 0 đ/kWh");
        RuleFor(x => x.GiaNuocKhoi)
            .NotNull().WithMessage("Vui lòng nhập đầy đủ giá nước sinh hoạt (đ/khối)")
            .GreaterThan(0).WithMessage("Giá nước sinh hoạt phải lớn hơn 0 đ/khối");
        RuleFor(x => x.PhiInternetThang)
            .NotNull().WithMessage("Vui lòng nhập phí Internet / Wi-Fi (nhập 0 nếu miễn phí)")
            .GreaterThanOrEqualTo(0).WithMessage("Phí Internet không được âm");
        RuleFor(x => x.PhiDichVuThang)
            .NotNull().WithMessage("Vui lòng nhập phí dịch vụ & rác (nhập 0 nếu đã bao gồm trong tiền nhà)")
            .GreaterThanOrEqualTo(0).WithMessage("Phí dịch vụ không được âm");
        RuleFor(x => x.KinhDo)
            .InclusiveBetween(-180, 180).When(x => x.KinhDo.HasValue)
            .WithMessage("Kinh độ phải nằm trong khoảng [-180, 180]");
        RuleFor(x => x.ViDo)
            .InclusiveBetween(-90, 90).When(x => x.ViDo.HasValue)
            .WithMessage("Vĩ độ phải nằm trong khoảng [-90, 90]");
    }
}

public sealed class TaoPhongTroValidator : AbstractValidator<TaoPhongTroCommand>
{
    public TaoPhongTroValidator()
    {
        RuleFor(x => x.Request).SetValidator(new PhongTroRequestValidator());
    }
}

public sealed class CapNhatPhongTroValidator : AbstractValidator<CapNhatPhongTroCommand>
{
    public CapNhatPhongTroValidator()
    {
        RuleFor(x => x.Request).SetValidator(new PhongTroRequestValidator());
    }
}

internal sealed class KhuVucTheoTenPhuongSpec : BaseSpecification<KhuVuc>
{
    public KhuVucTheoTenPhuongSpec(string tenPhuongLower)
    {
        Where(k => k.TenPhuong.ToLower() == tenPhuongLower || tenPhuongLower.Contains(k.TenPhuong.ToLower()));
    }
}

internal static class KhuVucResolver
{
    public static async Task<string?> ResolveOrCreateAsync(
        IRepository<KhuVuc> khuVucRepo,
        string? requestedKhuVucId,
        string? tenPhuong,
        string? quanHuyen,
        string? tinhThanh,
        bool fallbackToFirstIfEmpty,
        CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(requestedKhuVucId) && requestedKhuVucId != "__custom__")
        {
            return requestedKhuVucId.Trim();
        }

        if (!string.IsNullOrWhiteSpace(tenPhuong))
        {
            var tp = tenPhuong.Trim();
            var kv = await khuVucRepo.FirstOrDefaultAsync(new KhuVucTheoTenPhuongSpec(tp.ToLower()), ct);
            if (kv != null) return kv.Id;

            var newKv = new KhuVuc
            {
                Id = "kv-" + Guid.NewGuid().ToString("N")[..6],
                TenPhuong = tp.Length > 100 ? tp[..100] : tp,
                QuanHuyen = string.IsNullOrWhiteSpace(quanHuyen) ? "Chưa rõ" : (quanHuyen.Trim().Length > 100 ? quanHuyen.Trim()[..100] : quanHuyen.Trim()),
                TinhThanh = string.IsNullOrWhiteSpace(tinhThanh) ? "Việt Nam" : (tinhThanh.Trim().Length > 100 ? tinhThanh.Trim()[..100] : tinhThanh.Trim())
            };
            await khuVucRepo.AddAsync(newKv, ct);
            return newKv.Id;
        }

        if (fallbackToFirstIfEmpty)
        {
            return (await khuVucRepo.GetAllAsync(ct)).FirstOrDefault()?.Id;
        }

        return null;
    }
}

internal sealed class TienIchTheoIdsSpec : BaseSpecification<TienIch>
{
    public TienIchTheoIdsSpec(List<string> ids)
    {
        Where(t => ids.Contains(t.Id) || ids.Contains(t.MaTienIch));
    }
}

public sealed class TaoPhongTroHandler : IRequestHandler<TaoPhongTroCommand, TaoPhongTroResult>
{
    private readonly IRepository<PhongTroEntity> _phongRepo;
    private readonly IRepository<KhuVuc> _khuVucRepo;
    private readonly IRepository<TienIch> _tienIchRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public TaoPhongTroHandler(
        IRepository<PhongTroEntity> phongRepo,
        IRepository<KhuVuc> khuVucRepo,
        IRepository<TienIch> tienIchRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _phongRepo = phongRepo;
        _khuVucRepo = khuVucRepo;
        _tienIchRepo = tienIchRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<TaoPhongTroResult> Handle(TaoPhongTroCommand command, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var request = command.Request;

        var rawMaPhong = !string.IsNullOrWhiteSpace(request.MaPhong)
            ? request.MaPhong.Trim()
            : (!string.IsNullOrWhiteSpace(request.Id) ? request.Id.Trim() : null);

        var maPhong = !string.IsNullOrWhiteSpace(rawMaPhong)
            ? rawMaPhong
            : await ChuTroCommon.SinhMaPhongHopLeAsync(_phongRepo, chuTroId, ct);

        var tonTai = await _phongRepo.AnyAsync(new PhongTroChuTroTheoMaSpec(chuTroId, maPhong), ct);
        if (tonTai)
        {
            var maGoiY = await ChuTroCommon.SinhMaPhongHopLeAsync(_phongRepo, chuTroId, ct);
            throw new BadRequestException($"Mã phòng '{maPhong}' đã tồn tại trong danh sách phòng của bạn. Gợi ý bạn mã khả dụng: {maGoiY}");
        }

        // Xác định hoặc tự động tạo KhuVucId nếu người dùng nhập khu vực mới
        var khuVucId = await KhuVucResolver.ResolveOrCreateAsync(
            _khuVucRepo, request.KhuVucId, request.TenPhuong, request.QuanHuyen, request.TinhThanh,
            fallbackToFirstIfEmpty: true, ct);

        // Tọa độ GPS & NetTopologySuite
        var gf = NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);
        double kinhDo = request.KinhDo ?? 105.7706;
        double viDo = request.ViDo ?? 10.0299;
        Point toaDo = gf.CreatePoint(new Coordinate(kinhDo, viDo));

        var trangThaiPhong = request.TrangThaiPhong == 0 ? TrangThaiPhong.ConPhong : request.TrangThaiPhong;

        var phong = new PhongTroEntity
        {
            ChuTroId = chuTroId,
            MaPhong = maPhong,
            TieuDe = request.TieuDe.Trim(),
            LoaiPhong = request.LoaiPhong,
            SucChuaToiDa = request.SucChuaToiDa,
            TangLau = request.TangLau ?? 1,
            GiaThue = request.GiaThue,
            DienTich = request.DienTich,
            TienCoc = request.TienCoc > 0 ? request.TienCoc : request.GiaThue,
            KhuVucId = khuVucId,
            DiaChiChiTiet = request.DiaChiChiTiet.Trim(),
            TruongHocId = request.TruongHocId,
            KhoangCachTruongKm = request.KhoangCachTruongKm ?? 1.0,
            KinhDo = kinhDo,
            ViDo = viDo,
            ToaDo = toaDo,
            BanDoX = request.BanDoX,
            BanDoY = request.BanDoY,
            MoTa = request.MoTa,
            ThoiHanHopDongToiThieuThang = request.ThoiHanHopDongToiThieuThang > 0 ? request.ThoiHanHopDongToiThieuThang : 6,
            QuyDinhGioGiac = request.QuyDinhGioGiac,
            TrangThai = trangThaiPhong,
            LuotXem = 0,
            CreatedAt = DateTime.UtcNow
        };

        // Bảng chi phí
        phong.ChiPhi = new ChiPhiPhong
        {
            PhongTroId = phong.Id,
            GiaDienKwh = request.GiaDienKwh!.Value,
            GiaNuocKhoi = request.GiaNuocKhoi!.Value,
            PhiInternetThang = request.PhiInternetThang!.Value,
            PhiDichVuThang = request.PhiDichVuThang!.Value
        };

        // Album ảnh
        if (request.DanhSachHinhAnh != null && request.DanhSachHinhAnh.Count > 0)
        {
            int order = 1;
            foreach (var imgUrl in request.DanhSachHinhAnh)
            {
                phong.DanhSachHinhAnh.Add(new HinhAnhPhong
                {
                    PhongTroId = phong.Id,
                    DuongDanAnh = imgUrl,
                    LaAnhChinh = order == 1,
                    ThuTuHienThi = order++
                });
            }
        }
        else
        {
            phong.DanhSachHinhAnh.Add(new HinhAnhPhong
            {
                PhongTroId = phong.Id,
                DuongDanAnh = "assets/img/room-1.jpg",
                LaAnhChinh = true,
                ThuTuHienThi = 1
            });
        }

        // Tiện ích
        var allTienIchIds = new List<string>();
        if (request.TienIchIds != null) allTienIchIds.AddRange(request.TienIchIds);
        if (request.DanhSachTienIchIds != null) allTienIchIds.AddRange(request.DanhSachTienIchIds);
        allTienIchIds = allTienIchIds.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        if (allTienIchIds.Count > 0)
        {
            var validTienIchs = await _tienIchRepo.ListAsync(new TienIchTheoIdsSpec(allTienIchIds), ct);
            foreach (var ti in validTienIchs)
            {
                phong.DanhSachTienIch.Add(new PhongTroTienIch
                {
                    PhongTroId = phong.Id,
                    TienIchId = ti.Id
                });
            }
        }

        // Tạo tin đăng
        phong.DanhSachTinDang.Add(new TinDangEntity
        {
            PhongTroId = phong.Id,
            TrangThai = request.GuiDuyetNgay ? TrangThaiTinDang.ChoDuyet : TrangThaiTinDang.TamDung,
            SoNgayHienThi = request.SoNgayHienThi > 0 ? request.SoNgayHienThi : 30,
            CreatedAt = DateTime.UtcNow
        });

        await _phongRepo.AddAsync(phong, ct);
        await _uow.SaveChangesAsync(ct);

        return new TaoPhongTroResult(phong.Id, phong.MaPhong);
    }
}

// ---------- 3. Cập nhật thông tin phòng trọ ----------
public record CapNhatPhongTroCommand(string Id, CapNhatPhongTroRequest Request) : IRequest;

internal sealed class PhongTroDeCapNhatSpec : BaseSpecification<PhongTroEntity>
{
    public PhongTroDeCapNhatSpec(string id, string chuTroId)
    {
        EnableTracking();
        EnableSplitQuery();
        Where(p => p.Id == id && !p.IsDeleted && p.ChuTroId == chuTroId);
        Include("ChiPhi");
        Include("DanhSachHinhAnh");
        Include("DanhSachTienIch");
        Include("DanhSachTinDang");
        Include("DanhSachHopDongThue");
    }
}

public sealed class CapNhatPhongTroHandler : IRequestHandler<CapNhatPhongTroCommand>
{
    private readonly IRepository<PhongTroEntity> _phongRepo;
    private readonly IRepository<KhuVuc> _khuVucRepo;
    private readonly IRepository<TienIch> _tienIchRepo;
    private readonly IRepository<PhongTroTienIch> _phongTienIchRepo;
    private readonly IRepository<HinhAnhPhong> _hinhAnhRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public CapNhatPhongTroHandler(
        IRepository<PhongTroEntity> phongRepo,
        IRepository<KhuVuc> khuVucRepo,
        IRepository<TienIch> tienIchRepo,
        IRepository<PhongTroTienIch> phongTienIchRepo,
        IRepository<HinhAnhPhong> hinhAnhRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _phongRepo = phongRepo;
        _khuVucRepo = khuVucRepo;
        _tienIchRepo = tienIchRepo;
        _phongTienIchRepo = phongTienIchRepo;
        _hinhAnhRepo = hinhAnhRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task Handle(CapNhatPhongTroCommand command, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var request = command.Request;

        var phong = await _phongRepo.FirstOrDefaultAsync(new PhongTroDeCapNhatSpec(command.Id, chuTroId), ct)
            ?? throw new NotFoundException($"Không tìm thấy phòng trọ có mã {command.Id}");

        var coHopDongHieuLuc = phong.TrangThai == TrangThaiPhong.DaChoThue ||
            (phong.DanhSachHopDongThue != null && phong.DanhSachHopDongThue.Any(h => !h.IsDeleted && (h.TrangThai == TrangThaiHopDong.DaKy || h.TrangThai == TrangThaiHopDong.ChoKy)));
        if (coHopDongHieuLuc)
        {
            throw new BadRequestException("Phòng trọ này hiện đang có người thuê với hợp đồng pháp lý có hiệu lực. Bạn không được phép chỉnh sửa thông tin phòng để đảm bảo tính pháp lý và quyền lợi của người thuê.");
        }

        // Cập nhật thông tin cơ bản
        phong.TieuDe = request.TieuDe.Trim();
        phong.LoaiPhong = request.LoaiPhong;
        phong.SucChuaToiDa = request.SucChuaToiDa;
        phong.TangLau = request.TangLau ?? phong.TangLau;
        phong.GiaThue = request.GiaThue;
        phong.DienTich = request.DienTich;
        phong.TienCoc = request.TienCoc;

        // Cập nhật hoặc tự động tạo KhuVucId nếu người dùng nhập khu vực mới
        var resolvedKvId = await KhuVucResolver.ResolveOrCreateAsync(
            _khuVucRepo, request.KhuVucId, request.TenPhuong, request.QuanHuyen, request.TinhThanh,
            fallbackToFirstIfEmpty: false, ct);
        if (!string.IsNullOrEmpty(resolvedKvId))
        {
            phong.KhuVucId = resolvedKvId;
        }

        phong.DiaChiChiTiet = request.DiaChiChiTiet.Trim();
        phong.TruongHocId = request.TruongHocId;
        phong.KhoangCachTruongKm = request.KhoangCachTruongKm ?? phong.KhoangCachTruongKm;
        phong.MoTa = request.MoTa;
        phong.ThoiHanHopDongToiThieuThang = request.ThoiHanHopDongToiThieuThang;
        phong.QuyDinhGioGiac = request.QuyDinhGioGiac;

        if (request.TrangThaiPhong != 0)
        {
            phong.TrangThai = request.TrangThaiPhong;
        }

        if (request.KinhDo.HasValue && request.ViDo.HasValue)
        {
            phong.KinhDo = request.KinhDo.Value;
            phong.ViDo = request.ViDo.Value;
            var gf = NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);
            phong.ToaDo = gf.CreatePoint(new Coordinate(phong.KinhDo, phong.ViDo));
        }

        if (request.BanDoX.HasValue) phong.BanDoX = request.BanDoX.Value;
        if (request.BanDoY.HasValue) phong.BanDoY = request.BanDoY.Value;

        // Cập nhật chi phí
        if (phong.ChiPhi == null)
        {
            phong.ChiPhi = new ChiPhiPhong { PhongTroId = phong.Id };
        }
        phong.ChiPhi.GiaDienKwh = request.GiaDienKwh!.Value;
        phong.ChiPhi.GiaNuocKhoi = request.GiaNuocKhoi!.Value;
        phong.ChiPhi.PhiInternetThang = request.PhiInternetThang!.Value;
        phong.ChiPhi.PhiDichVuThang = request.PhiDichVuThang!.Value;

        // Cập nhật tiện ích
        var allUpdateTienIchIds = new List<string>();
        if (request.TienIchIds != null) allUpdateTienIchIds.AddRange(request.TienIchIds);
        if (request.DanhSachTienIchIds != null) allUpdateTienIchIds.AddRange(request.DanhSachTienIchIds);
        allUpdateTienIchIds = allUpdateTienIchIds.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        if (allUpdateTienIchIds.Count > 0)
        {
            _phongTienIchRepo.DeleteRange(phong.DanhSachTienIch);
            var validTienIchs = await _tienIchRepo.ListAsync(new TienIchTheoIdsSpec(allUpdateTienIchIds), ct);

            foreach (var ti in validTienIchs)
            {
                phong.DanhSachTienIch.Add(new PhongTroTienIch
                {
                    PhongTroId = phong.Id,
                    TienIchId = ti.Id
                });
            }
        }

        // Cập nhật album ảnh nếu có gửi lên
        if (request.DanhSachHinhAnh != null && request.DanhSachHinhAnh.Count > 0)
        {
            _hinhAnhRepo.DeleteRange(phong.DanhSachHinhAnh);
            int order = 1;
            foreach (var imgUrl in request.DanhSachHinhAnh)
            {
                phong.DanhSachHinhAnh.Add(new HinhAnhPhong
                {
                    PhongTroId = phong.Id,
                    DuongDanAnh = imgUrl,
                    LaAnhChinh = order == 1,
                    ThuTuHienThi = order++
                });
            }
        }

        // Cập nhật tin đăng liên quan nếu có
        if (phong.DanhSachTinDang != null && phong.DanhSachTinDang.Count > 0)
        {
            var latestTin = phong.DanhSachTinDang.Where(t => !t.IsDeleted).OrderByDescending(t => t.CreatedAt).FirstOrDefault();
            if (latestTin != null)
            {
                if (request.SoNgayHienThi > 0)
                {
                    latestTin.SoNgayHienThi = request.SoNgayHienThi;
                }

                if (!request.GuiDuyetNgay)
                {
                    if (latestTin.TrangThai != TrangThaiTinDang.TuChoi)
                    {
                        latestTin.TrangThai = TrangThaiTinDang.TamDung;
                        latestTin.UpdatedAt = DateTime.UtcNow;
                    }
                }
                else
                {
                    if (latestTin.TrangThai == TrangThaiTinDang.TamDung || latestTin.TrangThai == TrangThaiTinDang.TuChoi)
                    {
                        latestTin.TrangThai = TrangThaiTinDang.ChoDuyet;
                        latestTin.LyDoTuChoi = null;
                        latestTin.GhiChuHuongDanSuaDoi = null;
                        latestTin.UpdatedAt = DateTime.UtcNow;
                    }
                }
            }
        }

        phong.UpdatedAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync(ct);
    }
}

// ---------- 4. Đổi trạng thái phòng ----------
public record DoiTrangThaiPhongCommand(string Id, TrangThaiPhong TrangThaiPhong) : IRequest<string>;

internal sealed class PhongDoiTrangThaiSpec : BaseSpecification<PhongTroEntity>
{
    public PhongDoiTrangThaiSpec(string id, string chuTroId)
    {
        EnableTracking();
        EnableSplitQuery();
        Where(p => p.Id == id && !p.IsDeleted && p.ChuTroId == chuTroId);
        Include("DanhSachHopDongThue");
        Include("DanhSachTinDang");
    }
}

public sealed class DoiTrangThaiPhongHandler : IRequestHandler<DoiTrangThaiPhongCommand, string>
{
    private readonly IRepository<PhongTroEntity> _phongRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public DoiTrangThaiPhongHandler(IRepository<PhongTroEntity> phongRepo, IUnitOfWork uow, ICurrentUserService currentUser)
    {
        _phongRepo = phongRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<string> Handle(DoiTrangThaiPhongCommand command, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var phong = await _phongRepo.FirstOrDefaultAsync(new PhongDoiTrangThaiSpec(command.Id, chuTroId), ct)
            ?? throw new NotFoundException($"Không tìm thấy phòng trọ có mã {command.Id}");

        if (command.TrangThaiPhong != TrangThaiPhong.DaChoThue)
        {
            var activeSignedContract = phong.DanhSachHopDongThue
                .FirstOrDefault(h => !h.IsDeleted && h.TrangThai == TrangThaiHopDong.DaKy && h.ChuTroDaKy);
            if (activeSignedContract != null)
            {
                throw new BadRequestException($"Phòng {command.Id} hiện đang có hợp đồng hiệu lực ({activeSignedContract.MaHopDong}). Vui lòng nhấn 'Trả phòng' để lập biên bản thanh lý hợp đồng và hoàn cọc trước khi mở lại phòng.");
            }
        }

        phong.TrangThai = command.TrangThaiPhong;
        phong.UpdatedAt = DateTime.UtcNow;

        var latestTin = phong.DanhSachTinDang?.OrderByDescending(t => t.CreatedAt).FirstOrDefault(t => !t.IsDeleted);
        if (latestTin != null)
        {
            if (command.TrangThaiPhong == TrangThaiPhong.DangSuaChua)
            {
                if (latestTin.TrangThai == TrangThaiTinDang.DangHienThi)
                {
                    latestTin.TrangThai = TrangThaiTinDang.TamDung;
                    latestTin.UpdatedAt = DateTime.UtcNow;
                }
            }
            else if (command.TrangThaiPhong == TrangThaiPhong.ConPhong || command.TrangThaiPhong == TrangThaiPhong.DaChoThue)
            {
                if (latestTin.TrangThai == TrangThaiTinDang.TamDung && ChuTroCommon.DaDuocAdminDuyetHopLe(latestTin) && (latestTin.NgayHetHan == null || latestTin.NgayHetHan > DateTime.UtcNow))
                {
                    latestTin.TrangThai = TrangThaiTinDang.DangHienThi;
                    latestTin.UpdatedAt = DateTime.UtcNow;
                }
            }
        }

        await _uow.SaveChangesAsync(ct);
        return phong.TrangThai.ToString();
    }
}

// ---------- 5. Xóa phòng trọ (Chuyển vào thùng rác) ----------
public record XoaPhongTroCommand(string Id) : IRequest;

internal sealed class PhongDeXoaSpec : BaseSpecification<PhongTroEntity>
{
    public PhongDeXoaSpec(string id, string chuTroId)
    {
        EnableTracking();
        Where(p => p.Id == id && p.ChuTroId == chuTroId);
        Include("DanhSachHopDongThue");
    }
}

internal sealed class TinDangTheoPhongIdSpec : BaseSpecification<TinDangEntity>
{
    public TinDangTheoPhongIdSpec(string phongTroId)
    {
        EnableTracking();
        Where(t => t.PhongTroId == phongTroId && !t.IsDeleted);
    }
}

internal sealed class YeuCauLienHeTheoPhongIdSpec : BaseSpecification<YeuCauLienHe>
{
    public YeuCauLienHeTheoPhongIdSpec(string phongTroId)
    {
        EnableTracking();
        Where(y => y.PhongTroId == phongTroId && !y.IsDeleted);
    }
}

public sealed class XoaPhongTroHandler : IRequestHandler<XoaPhongTroCommand>
{
    private readonly IRepository<PhongTroEntity> _phongRepo;
    private readonly IRepository<TinDangEntity> _tinDangRepo;
    private readonly IRepository<YeuCauLienHe> _yeuCauRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public XoaPhongTroHandler(
        IRepository<PhongTroEntity> phongRepo,
        IRepository<TinDangEntity> tinDangRepo,
        IRepository<YeuCauLienHe> yeuCauRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _phongRepo = phongRepo;
        _tinDangRepo = tinDangRepo;
        _yeuCauRepo = yeuCauRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task Handle(XoaPhongTroCommand command, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var phong = await _phongRepo.FirstOrDefaultAsync(new PhongDeXoaSpec(command.Id, chuTroId), ct);

        if (phong == null || phong.IsDeleted)
        {
            throw new NotFoundException($"Không tìm thấy phòng trọ có mã {command.Id} hoặc phòng đã được xóa trước đó.");
        }

        var coHopDongDangChay = phong.DanhSachHopDongThue.Any(h => (h.TrangThai == TrangThaiHopDong.DaKy || h.TrangThai == TrangThaiHopDong.ChoKy) && !h.IsDeleted);
        if (coHopDongDangChay || phong.TrangThai == TrangThaiPhong.DaChoThue)
        {
            throw new BadRequestException("Không thể xóa phòng trọ đang có khách thuê hoặc đang có hợp đồng hiệu lực/chờ ký. Vui lòng hoàn tất thanh lý trả phòng trước khi xóa.");
        }

        phong.IsDeleted = true;
        phong.UpdatedAt = DateTime.UtcNow;

        var tinDangs = await _tinDangRepo.ListAsync(new TinDangTheoPhongIdSpec(phong.Id), ct);
        foreach (var tin in tinDangs)
        {
            tin.IsDeleted = true;
            tin.TrangThai = TrangThaiTinDang.TamDung;
            tin.UpdatedAt = DateTime.UtcNow;
        }

        var yeuCaus = await _yeuCauRepo.ListAsync(new YeuCauLienHeTheoPhongIdSpec(phong.Id), ct);
        foreach (var yc in yeuCaus)
        {
            if (yc.TrangThai != TrangThaiLienHe.DaDong)
            {
                yc.TrangThai = TrangThaiLienHe.DaDong;
                yc.GhiChuNoiBoChuTro = "Tự động đóng do phòng trọ đã bị gỡ/xóa khỏi hệ thống.";
                yc.UpdatedAt = DateTime.UtcNow;
            }
        }

        await _uow.SaveChangesAsync(ct);
    }
}

// ---------- 6. Khôi phục phòng trọ từ Thùng rác ----------
public record KhoiPhucPhongTroCommand(string Id) : IRequest<string>;

internal sealed class PhongKhoiPhucSpec : BaseSpecification<PhongTroEntity>
{
    public PhongKhoiPhucSpec(string id, string chuTroId)
    {
        EnableTracking();
        Where(p => p.Id == id && p.ChuTroId == chuTroId);
    }
}

internal sealed class PhongTrungMaSpec : BaseSpecification<PhongTroEntity>
{
    public PhongTrungMaSpec(string chuTroId, string phongId, string maPhong)
    {
        Where(p => p.ChuTroId == chuTroId && !p.IsDeleted && p.Id != phongId && p.MaPhong == maPhong);
    }
}

internal sealed class TatCaTinDangCuaPhongSpec : BaseSpecification<TinDangEntity>
{
    public TatCaTinDangCuaPhongSpec(string phongTroId)
    {
        EnableTracking();
        Where(t => t.PhongTroId == phongTroId);
    }
}

public sealed class KhoiPhucPhongTroHandler : IRequestHandler<KhoiPhucPhongTroCommand, string>
{
    private readonly IRepository<PhongTroEntity> _phongRepo;
    private readonly IRepository<TinDangEntity> _tinDangRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public KhoiPhucPhongTroHandler(
        IRepository<PhongTroEntity> phongRepo,
        IRepository<TinDangEntity> tinDangRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _phongRepo = phongRepo;
        _tinDangRepo = tinDangRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<string> Handle(KhoiPhucPhongTroCommand command, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var phong = await _phongRepo.FirstOrDefaultAsync(new PhongKhoiPhucSpec(command.Id, chuTroId), ct)
            ?? throw new NotFoundException("Không tìm thấy phòng trọ cần khôi phục.");

        if (!phong.IsDeleted)
        {
            throw new BadRequestException("Phòng trọ này đang ở trạng thái hoạt động bình thường, không nằm trong thùng rác.");
        }

        var maBiTrung = await _phongRepo.AnyAsync(new PhongTrungMaSpec(chuTroId, phong.Id, phong.MaPhong), ct);
        if (maBiTrung)
        {
            phong.MaPhong = await ChuTroCommon.SinhMaPhongHopLeAsync(_phongRepo, chuTroId, ct);
        }

        phong.IsDeleted = false;
        phong.TrangThai = TrangThaiPhong.ConPhong;
        phong.UpdatedAt = DateTime.UtcNow;

        var tinDangs = await _tinDangRepo.ListAsync(new TatCaTinDangCuaPhongSpec(phong.Id), ct);
        foreach (var tin in tinDangs)
        {
            tin.IsDeleted = false;
            tin.TrangThai = TrangThaiTinDang.TamDung;
            tin.UpdatedAt = DateTime.UtcNow;
        }

        await _uow.SaveChangesAsync(ct);
        return phong.MaPhong;
    }
}

// ---------- 7. Xóa vĩnh viễn phòng trọ ----------
public record XoaPhongTroVinhVienCommand(string Id) : IRequest<string>;

internal sealed class HopDongTheoPhongIdSpec : BaseSpecification<HopDongThue>
{
    public HopDongTheoPhongIdSpec(string phongTroId)
    {
        Where(h => h.PhongTroId == phongTroId);
    }
}

internal sealed class HoaDonTheoPhongIdSpec : BaseSpecification<HoaDonTienTro>
{
    public HoaDonTheoPhongIdSpec(string phongTroId)
    {
        Where(h => h.PhongTroId == phongTroId);
    }
}

public sealed class XoaPhongTroVinhVienHandler : IRequestHandler<XoaPhongTroVinhVienCommand, string>
{
    private readonly IRepository<PhongTroEntity> _phongRepo;
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IRepository<HoaDonTienTro> _hoaDonRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public XoaPhongTroVinhVienHandler(
        IRepository<PhongTroEntity> phongRepo,
        IRepository<HopDongThue> hopDongRepo,
        IRepository<HoaDonTienTro> hoaDonRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _phongRepo = phongRepo;
        _hopDongRepo = hopDongRepo;
        _hoaDonRepo = hoaDonRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<string> Handle(XoaPhongTroVinhVienCommand command, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var phong = await _phongRepo.FirstOrDefaultAsync(new PhongKhoiPhucSpec(command.Id, chuTroId), ct)
            ?? throw new NotFoundException("Không tìm thấy phòng trọ để xóa vĩnh viễn.");

        var coHopDong = await _hopDongRepo.AnyAsync(new HopDongTheoPhongIdSpec(command.Id), ct);
        var coHoaDon = await _hoaDonRepo.AnyAsync(new HoaDonTheoPhongIdSpec(command.Id), ct);
        if (coHopDong || coHoaDon)
        {
            throw new BadRequestException($"Phòng {phong.MaPhong} đã từng phát sinh hợp đồng thuê hoặc hóa đơn thanh toán trong lịch sử. Theo quy định pháp lý và kế toán, phòng này chỉ được lưu trữ trong Thùng rác mà không thể xóa vĩnh viễn khỏi CSDL.");
        }

        var maPhongCu = phong.MaPhong;
        _phongRepo.Delete(phong);
        await _uow.SaveChangesAsync(ct);

        return maPhongCu;
    }
}

// ---------- 8. Dọn sạch thùng rác ----------
public record DonSachThungRacCommand : IRequest<DonSachThungRacResult>;

internal sealed class ThungRacPhongTroDeXoaSpec : BaseSpecification<PhongTroEntity>
{
    public ThungRacPhongTroDeXoaSpec(string chuTroId)
    {
        EnableTracking();
        Where(p => p.IsDeleted && p.ChuTroId == chuTroId);
    }
}

internal sealed class HopDongNhieuPhongSpec : BaseSpecification<HopDongThue>
{
    public HopDongNhieuPhongSpec(List<string> phongIds)
    {
        Where(h => phongIds.Contains(h.PhongTroId));
    }
}

internal sealed class HoaDonNhieuPhongSpec : BaseSpecification<HoaDonTienTro>
{
    public HoaDonNhieuPhongSpec(List<string> phongIds)
    {
        Where(h => phongIds.Contains(h.PhongTroId));
    }
}

public sealed class DonSachThungRacHandler : IRequestHandler<DonSachThungRacCommand, DonSachThungRacResult>
{
    private readonly IRepository<PhongTroEntity> _phongRepo;
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IRepository<HoaDonTienTro> _hoaDonRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public DonSachThungRacHandler(
        IRepository<PhongTroEntity> phongRepo,
        IRepository<HopDongThue> hopDongRepo,
        IRepository<HoaDonTienTro> hoaDonRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _phongRepo = phongRepo;
        _hopDongRepo = hopDongRepo;
        _hoaDonRepo = hoaDonRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<DonSachThungRacResult> Handle(DonSachThungRacCommand request, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);

        var phongTrongThungRac = (await _phongRepo.ListAsync(new ThungRacPhongTroDeXoaSpec(chuTroId), ct)).ToList();
        if (phongTrongThungRac.Count == 0)
        {
            return new DonSachThungRacResult("Thùng rác hiện đang trống.", 0, 0);
        }

        var ids = phongTrongThungRac.Select(p => p.Id).ToList();

        var hopDongs = await _hopDongRepo.ListAsync(new HopDongNhieuPhongSpec(ids), ct);
        var phongCoHopDongIds = hopDongs.Select(h => h.PhongTroId).Distinct().ToList();

        var hoaDons = await _hoaDonRepo.ListAsync(new HoaDonNhieuPhongSpec(ids), ct);
        var phongCoHoaDonIds = hoaDons.Select(h => h.PhongTroId).Distinct().ToList();

        var idsKhongTheXoa = phongCoHopDongIds.Union(phongCoHoaDonIds).ToHashSet();
        var phongCoTheXoa = phongTrongThungRac.Where(p => !idsKhongTheXoa.Contains(p.Id)).ToList();

        if (phongCoTheXoa.Count > 0)
        {
            _phongRepo.DeleteRange(phongCoTheXoa);
            await _uow.SaveChangesAsync(ct);
        }

        var soLuongGiuLai = phongTrongThungRac.Count - phongCoTheXoa.Count;
        var thongBao = $"Đã dọn sạch và xóa vĩnh viễn {phongCoTheXoa.Count} phòng khỏi hệ thống.";
        if (soLuongGiuLai > 0)
        {
            thongBao += $" Giữ lại {soLuongGiuLai} phòng do có lịch sử hợp đồng/hóa đơn theo quy định lưu trữ chứng từ.";
        }

        return new DonSachThungRacResult(thongBao, phongCoTheXoa.Count, soLuongGiuLai);
    }
}

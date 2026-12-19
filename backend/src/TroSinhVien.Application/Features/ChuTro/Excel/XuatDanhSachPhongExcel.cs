using MediatR;
using NetTopologySuite;
using NetTopologySuite.Geometries;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;
using PhongTroEntity = TroSinhVien.Domain.Entities.PhongTro;
using TinDangEntity = TroSinhVien.Domain.Entities.TinDang;

namespace TroSinhVien.Application.Features.ChuTro.Excel;

public record XuatDanhSachPhongExcelQuery : IRequest<byte[]>;

public sealed class XuatDanhSachPhongExcelHandler : IRequestHandler<XuatDanhSachPhongExcelQuery, byte[]>
{
    private readonly IExcelService _excelService;
    private readonly ICurrentUserService _currentUser;

    public XuatDanhSachPhongExcelHandler(IExcelService excelService, ICurrentUserService currentUser)
    {
        _excelService = excelService;
        _currentUser = currentUser;
    }

    public async Task<byte[]> Handle(XuatDanhSachPhongExcelQuery request, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        return await _excelService.XuatDanhSachPhongTroAsync(chuTroId);
    }
}

public record TaiTepMauNhapPhongExcelQuery : IRequest<byte[]>;

public sealed class TaiTepMauNhapPhongExcelHandler : IRequestHandler<TaiTepMauNhapPhongExcelQuery, byte[]>
{
    private readonly IExcelService _excelService;
    private readonly ICurrentUserService _currentUser;

    public TaiTepMauNhapPhongExcelHandler(IExcelService excelService, ICurrentUserService currentUser)
    {
        _excelService = excelService;
        _currentUser = currentUser;
    }

    public async Task<byte[]> Handle(TaiTepMauNhapPhongExcelQuery request, CancellationToken ct)
    {
        _ = ChuTroCommon.LayChuTroId(_currentUser);
        return await _excelService.TaoTepMauNhapPhongAsync();
    }
}

public record KiemTraTepNhapPhongExcelCommand(Stream? FileStream, string? FileName, long FileLength) : IRequest<KetQuaKiemTraExcelDto>;

public sealed class KiemTraTepNhapPhongExcelHandler : IRequestHandler<KiemTraTepNhapPhongExcelCommand, KetQuaKiemTraExcelDto>
{
    private readonly IExcelService _excelService;
    private readonly ICurrentUserService _currentUser;

    public KiemTraTepNhapPhongExcelHandler(IExcelService excelService, ICurrentUserService currentUser)
    {
        _excelService = excelService;
        _currentUser = currentUser;
    }

    public async Task<KetQuaKiemTraExcelDto> Handle(KiemTraTepNhapPhongExcelCommand request, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);

        if (request.FileStream == null || request.FileLength <= 0 || string.IsNullOrWhiteSpace(request.FileName))
        {
            throw new BadRequestException("Vui lòng chọn tệp Excel (.xlsx) cần tải lên kiểm tra.");
        }

        if (request.FileLength > 10 * 1024 * 1024)
        {
            throw new BadRequestException("Tệp Excel vượt quá dung lượng tối đa cho phép (10MB).");
        }

        var ext = Path.GetExtension(request.FileName).ToLowerInvariant();
        if (ext != ".xlsx")
        {
            throw new BadRequestException("Hệ thống chỉ hỗ trợ định dạng tệp bảng tính .xlsx chuẩn Excel.");
        }

        return await _excelService.PhanTichVaKiemTraTepNhapPhongAsync(request.FileStream, request.FileName, chuTroId, ct);
    }
}

public record XacNhanLuuPhongTuExcelCommand(XacNhanNhapExcelRequest Request) : IRequest<KetQuaNhapExcelDto>;

public sealed class XacNhanLuuPhongTuExcelHandler : IRequestHandler<XacNhanLuuPhongTuExcelCommand, KetQuaNhapExcelDto>
{
    private readonly IRepository<PhongTroEntity> _phongRepo;
    private readonly IRepository<KhuVuc> _khuVucRepo;
    private readonly IRepository<TruongHoc> _truongHocRepo;
    private readonly IRepository<TienIch> _tienIchRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public XacNhanLuuPhongTuExcelHandler(
        IRepository<PhongTroEntity> phongRepo,
        IRepository<KhuVuc> khuVucRepo,
        IRepository<TruongHoc> truongHocRepo,
        IRepository<TienIch> tienIchRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _phongRepo = phongRepo;
        _khuVucRepo = khuVucRepo;
        _truongHocRepo = truongHocRepo;
        _tienIchRepo = tienIchRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<KetQuaNhapExcelDto> Handle(XacNhanLuuPhongTuExcelCommand command, CancellationToken ct)
    {
        var chuTroId = ChuTroCommon.LayChuTroId(_currentUser);
        var allRows = command.Request?.DanhSachDong ?? new List<DongNhapPhongExcelDto>();
        if (allRows.Count == 0)
        {
            throw new BadRequestException("Không có dòng dữ liệu nào để nhập vào hệ thống.");
        }

        var existingRooms = await _phongRepo.ListAsync(new TatCaPhongCuaChuTroSpec(chuTroId), ct);
        var existingCodes = new HashSet<string>(
            existingRooms.Where(p => !string.IsNullOrWhiteSpace(p.MaPhong)).Select(p => p.MaPhong.Trim()),
            StringComparer.OrdinalIgnoreCase);

        int maxNum = 0;
        foreach (var code in existingCodes)
        {
            if (code.StartsWith("P", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(code.Substring(1), out int n) && n > maxNum)
            {
                maxNum = n;
            }
        }

        string NextCode()
        {
            int next = maxNum + 1;
            string candidate = $"P{next:D3}";
            while (existingCodes.Contains(candidate))
            {
                next++;
                candidate = $"P{next:D3}";
            }
            maxNum = next;
            existingCodes.Add(candidate);
            return candidate;
        }

        var khuVucs = await _khuVucRepo.GetAllAsync(ct);
        var defaultKhuVucId = khuVucs.FirstOrDefault()?.Id;
        var truongHocs = await _truongHocRepo.GetAllAsync(ct);
        var tienIchs = await _tienIchRepo.GetAllAsync(ct);
        var gf = NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);

        var createdCodes = new List<string>();
        int skippedCount = 0;

        foreach (var row in allRows)
        {
            if (!row.HopLe)
            {
                skippedCount++;
                continue;
            }

            // Kiểm tra bảo vệ lần cuối ở phía Server
            var tieuDe = row.TieuDe?.Trim() ?? string.Empty;
            var diaChi = row.DiaChiChiTiet?.Trim() ?? string.Empty;
            if (tieuDe.Length < 10 || tieuDe.Length > 200 ||
                string.IsNullOrWhiteSpace(diaChi) || diaChi.Length > 250 ||
                row.GiaThue < 100000 ||
                row.DienTich < 5 || row.DienTich > 500 ||
                row.GiaDienKwh <= 0 || row.GiaNuocKhoi <= 0 ||
                row.PhiInternetThang < 0 || row.PhiDichVuThang < 0)
            {
                skippedCount++;
                continue;
            }

            string maPhong;
            var rawCode = row.MaPhong?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(rawCode))
            {
                maPhong = NextCode();
            }
            else if (existingCodes.Contains(rawCode))
            {
                if (row.TuDongSinhMa)
                {
                    maPhong = NextCode();
                }
                else
                {
                    // Mã nhập tường minh bị trùng -> bỏ qua theo quy tắc báo lỗi trùng mã
                    skippedCount++;
                    continue;
                }
            }
            else
            {
                maPhong = rawCode;
                existingCodes.Add(maPhong);
            }

            // Ánh xạ Phường/Xã -> KhuVucId
            string? khuVucId = defaultKhuVucId;
            if (!string.IsNullOrWhiteSpace(row.TenPhuong))
            {
                var tp = row.TenPhuong.Trim();
                var matchedKv = khuVucs.FirstOrDefault(k =>
                    k.TenPhuong.Equals(tp, StringComparison.OrdinalIgnoreCase) ||
                    tp.Contains(k.TenPhuong, StringComparison.OrdinalIgnoreCase) ||
                    k.TenPhuong.Contains(tp, StringComparison.OrdinalIgnoreCase));
                if (matchedKv != null) khuVucId = matchedKv.Id;
            }

            // Ánh xạ Trường gần nhất -> TruongHocId & Tọa độ GPS
            string? truongHocId = null;
            double kinhDo = 105.7706;
            double viDo = 10.0299;
            if (!string.IsNullOrWhiteSpace(row.TenTruongGanNhat))
            {
                var tt = row.TenTruongGanNhat.Trim();
                var matchedSchool = truongHocs.FirstOrDefault(s =>
                    s.TenTruong.Equals(tt, StringComparison.OrdinalIgnoreCase) ||
                    (!string.IsNullOrWhiteSpace(s.TenVietTat) && s.TenVietTat.Equals(tt, StringComparison.OrdinalIgnoreCase)) ||
                    s.TenTruong.Contains(tt, StringComparison.OrdinalIgnoreCase) ||
                    (!string.IsNullOrWhiteSpace(s.TenVietTat) && tt.Contains(s.TenVietTat, StringComparison.OrdinalIgnoreCase)));
                if (matchedSchool != null)
                {
                    truongHocId = matchedSchool.Id;
                    if (matchedSchool.KinhDo != 0 && matchedSchool.ViDo != 0)
                    {
                        kinhDo = matchedSchool.KinhDo;
                        viDo = matchedSchool.ViDo;
                    }
                }
            }

            var phong = new PhongTroEntity
            {
                ChuTroId = chuTroId,
                MaPhong = maPhong,
                TieuDe = tieuDe,
                LoaiPhong = string.IsNullOrWhiteSpace(row.LoaiPhong) ? "Phòng trọ" : row.LoaiPhong.Trim(),
                SucChuaToiDa = row.SucChuaToiDa > 0 ? row.SucChuaToiDa : 2,
                TangLau = row.TangLau > 0 ? row.TangLau : 1,
                GiaThue = row.GiaThue,
                DienTich = row.DienTich,
                TienCoc = row.TienCoc > 0 ? row.TienCoc : row.GiaThue,
                KhuVucId = khuVucId,
                DiaChiChiTiet = diaChi,
                TruongHocId = truongHocId,
                KhoangCachTruongKm = 1.0,
                KinhDo = kinhDo,
                ViDo = viDo,
                ToaDo = gf.CreatePoint(new Coordinate(kinhDo, viDo)),
                MoTa = row.MoTa,
                ThoiHanHopDongToiThieuThang = 6,
                TrangThai = TrangThaiPhong.ConPhong,
                LuotXem = 0,
                CreatedAt = DateTime.UtcNow
            };

            phong.ChiPhi = new ChiPhiPhong
            {
                PhongTroId = phong.Id,
                GiaDienKwh = row.GiaDienKwh,
                GiaNuocKhoi = row.GiaNuocKhoi,
                PhiInternetThang = row.PhiInternetThang,
                PhiDichVuThang = row.PhiDichVuThang
            };

            phong.DanhSachHinhAnh.Add(new HinhAnhPhong
            {
                PhongTroId = phong.Id,
                DuongDanAnh = "assets/img/room-1.jpg",
                LaAnhChinh = true,
                ThuTuHienThi = 1
            });

            if (!string.IsNullOrWhiteSpace(row.TienIchChuoi))
            {
                var parts = row.TienIchChuoi
                    .Split(new[] { ',', ';', '|' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(x => x.Trim())
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase);

                var addedTienIchIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var part in parts)
                {
                    var matchedTi = tienIchs.FirstOrDefault(t =>
                        t.TenTienIch.Equals(part, StringComparison.OrdinalIgnoreCase) ||
                        t.MaTienIch.Equals(part, StringComparison.OrdinalIgnoreCase) ||
                        t.TenTienIch.Contains(part, StringComparison.OrdinalIgnoreCase));
                    if (matchedTi != null && addedTienIchIds.Add(matchedTi.Id))
                    {
                        phong.DanhSachTienIch.Add(new PhongTroTienIch
                        {
                            PhongTroId = phong.Id,
                            TienIchId = matchedTi.Id
                        });
                    }
                }
            }

            // Tạo TinDang ở chế độ Bản nháp (TamDung) theo đúng yêu cầu
            phong.DanhSachTinDang.Add(new TinDangEntity
            {
                PhongTroId = phong.Id,
                TrangThai = TrangThaiTinDang.TamDung,
                NgayDang = null,
                SoNgayHienThi = 30,
                NgayHetHan = DateTime.UtcNow.AddDays(30),
                CreatedAt = DateTime.UtcNow
            });

            await _phongRepo.AddAsync(phong, ct);
            createdCodes.Add(maPhong);
        }

        if (createdCodes.Count == 0)
        {
            throw new BadRequestException("Không có dòng dữ liệu hợp lệ nào được lưu. Vui lòng kiểm tra lại các dòng bị lỗi hoặc trùng mã phòng.");
        }

        await _uow.SaveChangesAsync(ct);

        return new KetQuaNhapExcelDto
        {
            SoPhongDaTao = createdCodes.Count,
            SoDongBoQua = skippedCount,
            DanhSachMaPhongMoi = createdCodes,
            ThongBao = $"Đã nhập thành công {createdCodes.Count} phòng trọ từ tệp Excel (tin đăng đang để ở chế độ Bản nháp)!"
        };
    }
}



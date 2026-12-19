using System.Globalization;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Infrastructure.Persistence;

namespace TroSinhVien.Infrastructure.Services;

/// <summary>
/// Dịch vụ kết xuất dữ liệu bảng tính Excel (.xlsx) chuẩn ClosedXML
/// </summary>
public class ClosedXmlExcelService : IExcelService
{
    private readonly ApplicationDbContext _context;

    public ClosedXmlExcelService(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Xuất danh sách toàn bộ phòng trọ của một chủ trọ ra tệp Excel (.xlsx)
    /// </summary>
    public async Task<byte[]> XuatDanhSachPhongTroAsync(string chuTroId)
    {
        var phongs = await _context.PhongTros
            .AsNoTracking()
            .AsSplitQuery()
            .Include(p => p.ChiPhi)
            .Include(p => p.KhuVuc)
            .Include(p => p.TruongHoc)
            .Include(p => p.DanhSachTienIch)
                .ThenInclude(pti => pti.TienIch)
            .Include(p => p.DanhSachTinDang)
            .Include(p => p.DanhSachHopDongThue)
            .Where(p => !p.IsDeleted && p.ChuTroId == chuTroId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("DanhSachPhongTro");

        var headers = new[]
        {
            "STT", "Mã phòng", "Tiêu đề phòng", "Loại phòng", "Giá thuê (VNĐ/tháng)",
            "Diện tích (m²)", "Tiền cọc (VNĐ)", "Giá điện (VNĐ/kWh)", "Giá nước (VNĐ/m³)",
            "Phí Internet (VNĐ/tháng)", "Phí dịch vụ (VNĐ/tháng)", "Phường/Xã",
            "Quận/Huyện", "Địa chỉ chi tiết", "Trường gần nhất", "Tiện ích có sẵn", "Sức chứa tối đa", "Tầng lầu", "Mô tả thêm",
            "Tình trạng phòng", "Trạng thái tin", "Lượt xem", "Ngày tạo"
        };

        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#059669"); // Emerald green
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        }
        ws.Row(1).Height = 26;

        int row = 2;
        int stt = 1;
        foreach (var p in phongs)
        {
            var tienIchStr = string.Join(", ", p.DanhSachTienIch.Where(t => t.TienIch != null).Select(t => t.TienIch!.TenTienIch));
            var tinDang = p.DanhSachTinDang.Where(t => !t.IsDeleted).OrderByDescending(t => t.CreatedAt).FirstOrDefault();

            bool daChoThue = p.TrangThai == TrangThaiPhong.DaChoThue || p.DanhSachHopDongThue.Any(h => !h.IsDeleted && h.TrangThai == TrangThaiHopDong.DaKy && h.ChuTroDaKy);
            string tinhTrangStr = daChoThue ? "Đã cho thuê" : (p.TrangThai == TrangThaiPhong.DangSuaChua ? "Đang sửa chữa" : "Còn phòng");

            string tinDangStr = tinDang == null ? "Chưa đăng" : tinDang.TrangThai switch
            {
                TrangThaiTinDang.DangHienThi => "Đang hiển thị",
                TrangThaiTinDang.ChoDuyet => "Chờ duyệt",
                TrangThaiTinDang.HetHan => "Hết hạn",
                TrangThaiTinDang.TamDung => "Tạm dừng",
                TrangThaiTinDang.TuChoi => "Bị từ chối",
                _ => tinDang.TrangThai.ToString()
            };

            var maHienThi = !string.IsNullOrWhiteSpace(p.MaPhong) ? p.MaPhong : p.Id;
            var createdVn = p.CreatedAt.Kind == DateTimeKind.Utc ? p.CreatedAt.AddHours(7) : p.CreatedAt;

            ws.Cell(row, 1).Value = stt++;
            ws.Cell(row, 2).Value = maHienThi;
            ws.Cell(row, 3).Value = p.TieuDe;
            ws.Cell(row, 4).Value = p.LoaiPhong;
            ws.Cell(row, 5).Value = p.GiaThue;
            ws.Cell(row, 6).Value = p.DienTich;
            ws.Cell(row, 7).Value = p.TienCoc;
            ws.Cell(row, 8).Value = p.ChiPhi?.GiaDienKwh ?? 3500;
            ws.Cell(row, 9).Value = p.ChiPhi?.GiaNuocKhoi ?? 20000;
            ws.Cell(row, 10).Value = p.ChiPhi?.PhiInternetThang ?? 0;
            ws.Cell(row, 11).Value = p.ChiPhi?.PhiDichVuThang ?? 0;
            ws.Cell(row, 12).Value = p.KhuVuc?.TenPhuong ?? "";
            ws.Cell(row, 13).Value = p.KhuVuc?.QuanHuyen ?? "";
            ws.Cell(row, 14).Value = p.DiaChiChiTiet ?? "";
            ws.Cell(row, 15).Value = p.TruongHoc?.TenVietTat ?? "";
            ws.Cell(row, 16).Value = tienIchStr;
            ws.Cell(row, 17).Value = p.SucChuaToiDa;
            ws.Cell(row, 18).Value = p.TangLau ?? 1;
            ws.Cell(row, 19).Value = p.MoTa ?? "";
            ws.Cell(row, 20).Value = tinhTrangStr;
            ws.Cell(row, 21).Value = tinDangStr;
            ws.Cell(row, 22).Value = p.LuotXem;
            ws.Cell(row, 23).Value = createdVn.ToString("dd/MM/yyyy HH:mm");

            row++;
        }

        ws.Column(5).Style.NumberFormat.Format = "#,##0";
        ws.Column(6).Style.NumberFormat.Format = "0.0";
        ws.Column(7).Style.NumberFormat.Format = "#,##0";
        ws.Column(8).Style.NumberFormat.Format = "#,##0";
        ws.Column(9).Style.NumberFormat.Format = "#,##0";
        ws.Column(10).Style.NumberFormat.Format = "#,##0";
        ws.Column(11).Style.NumberFormat.Format = "#,##0";

        var range = ws.Range(1, 1, Math.Max(2, row - 1), headers.Length);
        range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        range.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        ws.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    /// <summary>
    /// Tạo tệp Excel mẫu chuẩn (.xlsx) để chủ trọ điền danh sách phòng cần nhập hàng loạt
    /// </summary>
    public Task<byte[]> TaoTepMauNhapPhongAsync()
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("MauNhapPhongTro");

        var headers = new[]
        {
            "Mã phòng (Để trống tự sinh)",
            "Tiêu đề phòng *",
            "Loại phòng",
            "Giá thuê (VNĐ/tháng) *",
            "Diện tích (m²) *",
            "Tiền cọc (VNĐ)",
            "Giá điện (VNĐ/kWh) *",
            "Giá nước (VNĐ/m³) *",
            "Phí Internet (VNĐ/tháng) *",
            "Phí dịch vụ (VNĐ/tháng) *",
            "Phường/Xã",
            "Quận/Huyện",
            "Địa chỉ chi tiết *",
            "Trường gần nhất",
            "Tiện ích có sẵn",
            "Sức chứa tối đa",
            "Tầng lầu",
            "Mô tả thêm"
        };

        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#059669");
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        }
        ws.Row(1).Height = 26;

        var samples = new object[][]
        {
            new object[] { "", "Phòng trọ ban công thoáng mát gần ĐH Cần Thơ", "Phòng trọ", 2200000, 24, 2200000, 3500, 18000, 0, 20000, "Xuân Khánh", "Ninh Kiều", "Hẻm 51 Đường 3/2, P. Xuân Khánh, Q. Ninh Kiều", "ĐH Cần Thơ", "Wi-Fi, Điều hòa, WC riêng, Giờ giấc tự do", 2, 2, "Phòng mới sơn sửa sạch sẽ, có sẵn kệ bếp và máy lạnh." },
            new object[] { "", "Căn hộ mini có gác lửng đầy đủ nội thất", "Chung cư mini", 3200000, 28, 3200000, 3500, 18000, 50000, 30000, "An Khánh", "Ninh Kiều", "Đường Nguyễn Văn Cừ, P. An Khánh, Q. Ninh Kiều", "ĐH Y Dược", "Wi-Fi, Điều hòa, WC riêng, Gác lửng, Tủ lạnh", 3, 1, "Khu vực an ninh, có camera 24/7 và nhà để xe rộng rãi." }
        };

        for (int r = 0; r < samples.Length; r++)
        {
            var rowValues = samples[r];
            for (int c = 0; c < rowValues.Length; c++)
            {
                var cell = ws.Cell(r + 2, c + 1);
                var val = rowValues[c];
                if (val is int iv) cell.Value = iv;
                else if (val is double dv) cell.Value = dv;
                else cell.Value = val?.ToString() ?? string.Empty;
            }
        }

        ws.Column(4).Style.NumberFormat.Format = "#,##0";
        ws.Column(5).Style.NumberFormat.Format = "0.0";
        ws.Column(6).Style.NumberFormat.Format = "#,##0";
        ws.Column(7).Style.NumberFormat.Format = "#,##0";
        ws.Column(8).Style.NumberFormat.Format = "#,##0";
        ws.Column(9).Style.NumberFormat.Format = "#,##0";
        ws.Column(10).Style.NumberFormat.Format = "#,##0";

        var range = ws.Range(1, 1, samples.Length + 1, headers.Length);
        range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        range.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        ws.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return Task.FromResult(ms.ToArray());
    }

    /// <summary>
    /// Đọc tệp Excel (.xlsx) và kiểm tra đối soát lỗi từng dòng dữ liệu
    /// </summary>
    public async Task<KetQuaKiemTraExcelDto> PhanTichVaKiemTraTepNhapPhongAsync(
        Stream fileStream,
        string fileName,
        string chuTroId,
        CancellationToken ct = default)
    {
        XLWorkbook workbook;
        try
        {
            workbook = new XLWorkbook(fileStream);
        }
        catch (Exception)
        {
            throw new BadRequestException("Không thể đọc tệp Excel. Vui lòng đảm bảo tệp có định dạng .xlsx hợp lệ.");
        }

        using (workbook)
        {
            var ws = workbook.Worksheets.FirstOrDefault()
                ?? throw new BadRequestException("Tệp Excel không chứa trang tính (Worksheet) nào.");

            var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;
            var lastCol = ws.LastColumnUsed()?.ColumnNumber() ?? 0;
            if (lastRow < 2 || lastCol < 2)
            {
                throw new BadRequestException("Tệp Excel chưa có dòng dữ liệu phòng trọ nào (dữ liệu bắt đầu từ dòng 2).");
            }

            // Ánh xạ cột linh hoạt theo tiêu đề dòng 1 (tương thích cả file mẫu 18 cột lẫn file xuất 23 cột có cột STT đầu tiên)
            var headerMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int col = 1; col <= lastCol; col++)
            {
                var h = ws.Cell(1, col).GetString().Trim().ToLowerInvariant();
                if (!string.IsNullOrEmpty(h))
                {
                    headerMap[h] = col;
                }
            }

            bool hasSttColumn = ws.Cell(1, 1).GetString().Trim().Equals("STT", StringComparison.OrdinalIgnoreCase);
            int offset = hasSttColumn ? 1 : 0;

            int FindCol(int default1BasedWithoutStt, params string[] keywords)
            {
                foreach (var kv in headerMap)
                {
                    foreach (var kw in keywords)
                    {
                        if (kv.Key.Contains(kw, StringComparison.OrdinalIgnoreCase))
                            return kv.Value;
                    }
                }
                return default1BasedWithoutStt + offset;
            }

            int colMaPhong = FindCol(1, "mã phòng", "ma phong");
            int colTieuDe = FindCol(2, "tiêu đề", "tên phòng", "tieu de");
            int colLoaiPhong = FindCol(3, "loại phòng", "loai phong");
            int colGiaThue = FindCol(4, "giá thuê", "gia thue");
            int colDienTich = FindCol(5, "diện tích", "dien tich");
            int colTienCoc = FindCol(6, "tiền cọc", "tien coc");
            int colGiaDien = FindCol(7, "giá điện", "gia dien");
            int colGiaNuoc = FindCol(8, "giá nước", "gia nuoc");
            int colPhiNet = FindCol(9, "internet", "wifi", "wi-fi");
            int colPhiDichVu = FindCol(10, "dịch vụ", "dich vu");
            int colPhuong = FindCol(11, "phường", "xã", "khu vực");
            int colQuan = FindCol(12, "quận", "huyện");
            int colDiaChi = FindCol(13, "địa chỉ", "dia chi");
            int colTruong = FindCol(14, "trường", "truong");
            int colTienIch = FindCol(15, "tiện ích", "tien ich");
            int colSucChua = FindCol(16, "sức chứa", "suc chua");
            int colTangLau = FindCol(17, "tầng", "tang lau");
            int colMoTa = FindCol(18, "mô tả", "mo ta");

            // Lấy toàn bộ mã phòng hiện có của chủ trọ (bao gồm cả trong Thùng rác do Unique Index ChuTroId + MaPhong)
            var existingCodes = await _context.PhongTros
                .AsNoTracking()
                .Where(p => p.ChuTroId == chuTroId)
                .Select(p => p.MaPhong)
                .ToListAsync(ct);

            var existingSet = new HashSet<string>(
                existingCodes.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()),
                StringComparer.OrdinalIgnoreCase);

            int maxNum = 0;
            foreach (var code in existingSet)
            {
                if (code.StartsWith("P", StringComparison.OrdinalIgnoreCase) &&
                    int.TryParse(code.Substring(1), out int n) && n > maxNum)
                {
                    maxNum = n;
                }
            }

            // Thu thập trước các mã phòng được nhập tường minh trong file để mã tự sinh không đụng phải
            var explicitCodesInFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int r = 2; r <= lastRow; r++)
            {
                var rawCode = ws.Cell(r, colMaPhong).GetString().Trim();
                if (!string.IsNullOrWhiteSpace(rawCode))
                {
                    explicitCodesInFile.Add(rawCode);
                    if (rawCode.StartsWith("P", StringComparison.OrdinalIgnoreCase) &&
                        int.TryParse(rawCode.Substring(1), out int n) && n > maxNum)
                    {
                        maxNum = n;
                    }
                }
            }

            var seenExplicitCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var generatedCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            string NextAvailableCode()
            {
                int next = maxNum + 1;
                string candidate = $"P{next:D3}";
                while (existingSet.Contains(candidate) || explicitCodesInFile.Contains(candidate) || generatedCodes.Contains(candidate))
                {
                    next++;
                    candidate = $"P{next:D3}";
                }
                maxNum = next;
                generatedCodes.Add(candidate);
                return candidate;
            }

            var rows = new List<DongNhapPhongExcelDto>();

            for (int r = 2; r <= lastRow; r++)
            {
                // Bỏ qua dòng hoàn toàn trống
                bool isEmptyRow = true;
                for (int c = 1; c <= Math.Min(lastCol, 18 + offset); c++)
                {
                    if (!ws.Cell(r, c).IsEmpty() && !string.IsNullOrWhiteSpace(ws.Cell(r, c).GetString()))
                    {
                        isEmptyRow = false;
                        break;
                    }
                }
                if (isEmptyRow) continue;

                var errors = new List<string>();
                var rawMaPhong = ws.Cell(r, colMaPhong).GetString().Trim();
                bool autoCode = false;
                string finalMaPhong;

                if (string.IsNullOrWhiteSpace(rawMaPhong))
                {
                    finalMaPhong = NextAvailableCode();
                    autoCode = true;
                }
                else
                {
                    finalMaPhong = rawMaPhong;
                    if (finalMaPhong.Length > 30)
                    {
                        errors.Add("Mã phòng tối đa 30 ký tự");
                    }
                    else if (existingSet.Contains(finalMaPhong))
                    {
                        errors.Add($"Mã phòng '{finalMaPhong}' đã tồn tại trong danh sách phòng của bạn");
                    }
                    else if (!seenExplicitCodes.Add(finalMaPhong))
                    {
                        errors.Add($"Mã phòng '{finalMaPhong}' bị trùng lặp trong cùng tệp Excel");
                    }
                }

                var tieuDe = ws.Cell(r, colTieuDe).GetString().Trim();
                if (string.IsNullOrWhiteSpace(tieuDe))
                {
                    errors.Add("Thiếu tiêu đề phòng");
                }
                else if (tieuDe.Length < 10 || tieuDe.Length > 200)
                {
                    errors.Add("Tiêu đề phòng phải từ 10 đến 200 ký tự");
                }

                var loaiPhong = ws.Cell(r, colLoaiPhong).GetString().Trim();
                if (string.IsNullOrWhiteSpace(loaiPhong)) loaiPhong = "Phòng trọ";

                decimal giaThue = 0;
                if (!TryReadDecimal(ws.Cell(r, colGiaThue), out giaThue, out bool giaTrong) || giaTrong)
                {
                    errors.Add("Giá thuê không hợp lệ hoặc để trống");
                }
                else if (giaThue < 100000)
                {
                    errors.Add("Giá thuê phải từ 100.000đ trở lên");
                }

                double dienTich = 0;
                if (!TryReadDouble(ws.Cell(r, colDienTich), out dienTich, out bool dtTrong) || dtTrong)
                {
                    errors.Add("Diện tích không hợp lệ hoặc để trống");
                }
                else if (dienTich < 5 || dienTich > 500)
                {
                    errors.Add("Diện tích phải từ 5 đến 500 m²");
                }

                decimal tienCoc = 0;
                if (!TryReadDecimal(ws.Cell(r, colTienCoc), out tienCoc, out bool cocTrong))
                {
                    errors.Add("Tiền cọc không đúng định dạng số");
                }
                else if (cocTrong || tienCoc == 0)
                {
                    tienCoc = giaThue > 0 ? giaThue : 0;
                }
                else if (tienCoc < 0)
                {
                    errors.Add("Tiền cọc không được âm");
                }

                decimal giaDien = 0;
                if (!TryReadDecimal(ws.Cell(r, colGiaDien), out giaDien, out bool dienTrong) || dienTrong || giaDien <= 0)
                {
                    errors.Add("Giá điện bắt buộc phải lớn hơn 0 đ/kWh");
                }

                decimal giaNuoc = 0;
                if (!TryReadDecimal(ws.Cell(r, colGiaNuoc), out giaNuoc, out bool nuocTrong) || nuocTrong || giaNuoc <= 0)
                {
                    errors.Add("Giá nước bắt buộc phải lớn hơn 0 đ/m³");
                }

                decimal phiInternet = 0;
                if (!TryReadDecimal(ws.Cell(r, colPhiNet), out phiInternet, out bool netTrong) || netTrong || phiInternet < 0)
                {
                    errors.Add("Phí Internet bắt buộc nhập (>= 0, nhập 0 nếu miễn phí)");
                }

                decimal phiDichVu = 0;
                if (!TryReadDecimal(ws.Cell(r, colPhiDichVu), out phiDichVu, out bool dvTrong) || dvTrong || phiDichVu < 0)
                {
                    errors.Add("Phí dịch vụ bắt buộc nhập (>= 0, nhập 0 nếu đã bao gồm)");
                }

                var tenPhuong = ws.Cell(r, colPhuong).GetString().Trim();
                var quanHuyen = ws.Cell(r, colQuan).GetString().Trim();
                var diaChi = ws.Cell(r, colDiaChi).GetString().Trim();
                if (string.IsNullOrWhiteSpace(diaChi))
                {
                    errors.Add("Thiếu địa chỉ chi tiết");
                }
                else if (diaChi.Length > 250)
                {
                    errors.Add("Địa chỉ chi tiết tối đa 250 ký tự");
                }

                var tenTruong = ws.Cell(r, colTruong).GetString().Trim();
                var tienIchChuoi = ws.Cell(r, colTienIch).GetString().Trim();

                int sucChua = 2;
                if (TryReadDouble(ws.Cell(r, colSucChua), out double scVal, out bool scTrong) && !scTrong)
                {
                    sucChua = Math.Clamp((int)Math.Round(scVal), 1, 20);
                }

                int tangLau = 1;
                if (TryReadDouble(ws.Cell(r, colTangLau), out double tlVal, out bool tlTrong) && !tlTrong)
                {
                    tangLau = Math.Clamp((int)Math.Round(tlVal), 1, 50);
                }

                var moTa = ws.Cell(r, colMoTa).GetString().Trim();

                rows.Add(new DongNhapPhongExcelDto
                {
                    SoDong = r,
                    MaPhong = finalMaPhong,
                    TuDongSinhMa = autoCode,
                    TieuDe = tieuDe,
                    LoaiPhong = loaiPhong,
                    GiaThue = giaThue,
                    DienTich = dienTich,
                    TienCoc = tienCoc,
                    GiaDienKwh = giaDien,
                    GiaNuocKhoi = giaNuoc,
                    PhiInternetThang = phiInternet,
                    PhiDichVuThang = phiDichVu,
                    TenPhuong = string.IsNullOrWhiteSpace(tenPhuong) ? null : tenPhuong,
                    QuanHuyen = string.IsNullOrWhiteSpace(quanHuyen) ? null : quanHuyen,
                    DiaChiChiTiet = diaChi,
                    TenTruongGanNhat = string.IsNullOrWhiteSpace(tenTruong) ? null : tenTruong,
                    TienIchChuoi = string.IsNullOrWhiteSpace(tienIchChuoi) ? null : tienIchChuoi,
                    SucChuaToiDa = sucChua,
                    TangLau = tangLau,
                    MoTa = string.IsNullOrWhiteSpace(moTa) ? null : moTa,
                    TinhTrangPhong = "Còn phòng",
                    HopLe = errors.Count == 0,
                    DanhSachLoi = errors
                });
            }

            if (rows.Count == 0)
            {
                throw new BadRequestException("Tệp Excel không có dòng dữ liệu nào để kiểm tra.");
            }

            int validCount = rows.Count(x => x.HopLe);
            return new KetQuaKiemTraExcelDto
            {
                TenTep = fileName,
                TongSoDong = rows.Count,
                SoDongHopLe = validCount,
                SoDongLoi = rows.Count - validCount,
                DanhSachDong = rows
            };
        }
    }

    private static bool TryReadDecimal(IXLCell cell, out decimal value, out bool isEmpty)
    {
        value = 0;
        if (cell.IsEmpty())
        {
            isEmpty = true;
            return true;
        }

        if (cell.DataType == XLDataType.Number)
        {
            isEmpty = false;
            value = (decimal)cell.GetDouble();
            return true;
        }

        var raw = cell.GetString().Trim();
        if (string.IsNullOrWhiteSpace(raw))
        {
            isEmpty = true;
            return true;
        }

        isEmpty = false;
        var clean = raw.Replace("đ", "", StringComparison.OrdinalIgnoreCase)
                       .Replace("vnd", "", StringComparison.OrdinalIgnoreCase)
                       .Replace(" ", "")
                       .Replace(".", "")
                       .Replace(",", "");
        return decimal.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out value);
    }

    private static bool TryReadDouble(IXLCell cell, out double value, out bool isEmpty)
    {
        value = 0;
        if (cell.IsEmpty())
        {
            isEmpty = true;
            return true;
        }

        if (cell.DataType == XLDataType.Number)
        {
            isEmpty = false;
            value = cell.GetDouble();
            return true;
        }

        var raw = cell.GetString().Trim();
        if (string.IsNullOrWhiteSpace(raw))
        {
            isEmpty = true;
            return true;
        }

        isEmpty = false;
        var clean = raw.Replace(",", ".");
        return double.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out value);
    }
}

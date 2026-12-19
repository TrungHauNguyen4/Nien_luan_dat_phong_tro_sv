using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Features.ChuTro.Dashboard;
using TroSinhVien.Application.Features.ChuTro.Excel;
using TroSinhVien.Application.Features.ChuTro.HopDong;
using TroSinhVien.Application.Features.ChuTro.LienHe;
using TroSinhVien.Application.Features.ChuTro.PhanAnh;
using TroSinhVien.Application.Features.ChuTro.Phong;
using TroSinhVien.Application.Features.ChuTro.ThongBao;
using TroSinhVien.Application.Features.ChuTro.TinDang;
using TroSinhVien.Domain.Enums;

namespace TroSinhVien.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "ChuTro")]
public class ChuTroController : BaseApiController
{
    #region 1. BẢNG ĐIỀU KHIỂN & THỐNG KÊ (DASHBOARD)
    /// <summary>
    /// Thống kê dữ liệu tổng quan cho Dashboard chủ trọ (Tỷ lệ lấp đầy, doanh thu, liên hệ mới, biểu đồ 6 tháng)
    /// </summary>
    [HttpGet("dashboard")]
    public async Task<IActionResult> LayThongKeDashboard([FromQuery] string? ky = "thang", CancellationToken ct = default)
    {
        var dto = await Mediator.Send(new LayThongKeDashboardQuery(ky), ct);
        return Ok(new { ThanhCong = true, DuLieu = dto });
    }

    /// <summary>
    /// Thống kê chi tiết chuyên sâu cho trang Thống kê & Excel (landlord-stats.html):
    /// Doanh thu thực tế theo kỳ (Tháng, Quý, Năm), so sánh tăng trưởng kỳ trước, doanh thu tiềm năng, biểu đồ và hiệu quả từng phòng.
    /// </summary>
    [HttpGet("thong-ke")]
    public async Task<IActionResult> LayThongKeChiTiet([FromQuery] string? ky = "thang", CancellationToken ct = default)
    {
        var dto = await Mediator.Send(new LayThongKeChiTietQuery(ky), ct);
        return Ok(new { ThanhCong = true, DuLieu = dto });
    }
    #endregion

    #region 2. QUẢN LÝ PHÒNG TRỌ (CRUD 7 NHÓM THÔNG TIN)
    /// <summary>
    /// Lấy danh sách toàn bộ phòng trọ của chủ trọ có tìm kiếm, lọc theo trạng thái và phân trang
    /// </summary>
    [HttpGet("phong-tro")]
    public async Task<IActionResult> LayDanhSachPhongTro(
        [FromQuery] string? tuKhoa,
        [FromQuery] TrangThaiPhong? trangThai,
        [FromQuery] int trang = 1,
        [FromQuery] int soLuong = 10,
        CancellationToken ct = default)
    {
        var r = await Mediator.Send(new LayDanhSachPhongTroChuTroQuery(tuKhoa, trangThai, trang, soLuong), ct);
        return Ok(new
        {
            ThanhCong = true,
            TongSoLuong = r.TongSoLuong,
            TrangHienTai = r.TrangHienTai,
            TongSoTrang = r.TongSoTrang,
            DuLieu = r.DuLieu
        });
    }

    /// <summary>
    /// Lấy chi tiết thông tin phòng trọ của chủ trọ (7 nhóm thông tin đầy đủ để nạp vào form)
    /// </summary>
    [HttpGet("phong-tro/{id}")]
    public async Task<IActionResult> LayChiTietPhongTro(string id, CancellationToken ct = default)
    {
        var dto = await Mediator.Send(new LayChiTietPhongTroChuTroQuery(id), ct);
        return Ok(new { ThanhCong = true, DuLieu = dto });
    }

    /// <summary>
    /// Gợi ý mã phòng trọ tiếp theo khả dụng không trùng trong danh sách của chủ trọ hiện tại
    /// </summary>
    [HttpGet("phong-tro/ma-tiep-theo")]
    public async Task<IActionResult> LayMaPhongTiepTheo(CancellationToken ct = default)
    {
        var maGoiY = await Mediator.Send(new LayMaPhongTiepTheoQuery(), ct);
        return Ok(new { ThanhCong = true, MaGoiY = maGoiY });
    }

    /// <summary>
    /// Kiểm tra tính khả dụng của mã phòng theo thời gian thực (tránh trùng mã trong cùng chủ trọ)
    /// </summary>
    [HttpGet("phong-tro/kiem-tra-ma")]
    public async Task<IActionResult> KiemTraMaPhong([FromQuery] string ma, CancellationToken ct = default)
    {
        var r = await Mediator.Send(new KiemTraMaPhongQuery(ma), ct);
        return Ok(new
        {
            ThanhCong = true,
            HopLe = r.HopLe,
            ThongBao = r.ThongBao,
            MaGoiY = r.MaGoiY
        });
    }

    /// <summary>
    /// Tải lên ảnh thực tế cho phòng trọ (hỗ trợ JPG, PNG, WEBP tối đa 5MB/ảnh)
    /// </summary>
    [HttpPost("upload-anh")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadAnhPhong([FromForm] List<IFormFile> files, CancellationToken ct = default)
    {
        var items = new List<UploadFileItem>();
        try
        {
            if (files != null)
            {
                foreach (var f in files)
                {
                    items.Add(new UploadFileItem(f.OpenReadStream(), f.FileName, f.Length));
                }
            }
            var uploadedUrls = await Mediator.Send(new UploadAnhPhongCommand(items), ct);
            return Ok(new
            {
                ThanhCong = true,
                ThongBao = $"Đã tải lên thành công {uploadedUrls.Count} ảnh.",
                DuLieu = uploadedUrls
            });
        }
        finally
        {
            foreach (var item in items)
            {
                await item.Stream.DisposeAsync();
            }
        }
    }

    /// <summary>
    /// Thêm mới phòng trọ tiếp nhận đầy đủ 7 nhóm thông tin từ landlord-room-form.html
    /// </summary>
    [HttpPost("phong-tro")]
    public async Task<IActionResult> TaoPhongTro([FromBody] TaoPhongTroRequest request, CancellationToken ct = default)
    {
        var r = await Mediator.Send(new TaoPhongTroCommand(request), ct);
        return Ok(new
        {
            ThanhCong = true,
            ThongBao = "Thêm phòng trọ mới thành công!",
            Id = r.Id,
            MaPhong = r.MaPhong
        });
    }

    /// <summary>
    /// Cập nhật thông tin phòng trọ của chủ trọ
    /// </summary>
    [HttpPut("phong-tro/{id}")]
    public async Task<IActionResult> CapNhatPhongTro(string id, [FromBody] CapNhatPhongTroRequest request, CancellationToken ct = default)
    {
        await Mediator.Send(new CapNhatPhongTroCommand(id, request), ct);
        return Ok(new { ThanhCong = true, ThongBao = "Cập nhật thông tin phòng trọ thành công!" });
    }

    /// <summary>
    /// Đổi nhanh trạng thái hoạt động của phòng (Còn phòng / Đã cho thuê / Đang sửa chữa)
    /// </summary>
    [HttpPatch("phong-tro/{id}/trang-thai")]
    public async Task<IActionResult> DoiTrangThaiPhong(string id, [FromBody] DoiTrangThaiPhongRequest request, CancellationToken ct = default)
    {
        var trangThai = await Mediator.Send(new DoiTrangThaiPhongCommand(id, request.TrangThaiPhong), ct);
        return Ok(new { ThanhCong = true, ThongBao = "Đổi trạng thái phòng thành công!", TrangThai = trangThai });
    }

    /// <summary>
    /// Xóa phòng trọ (kiểm tra an toàn: không cho xóa nếu có hợp đồng đang có hiệu lực)
    /// </summary>
    [HttpDelete("phong-tro/{id}")]
    public async Task<IActionResult> XoaPhongTro(string id, CancellationToken ct = default)
    {
        await Mediator.Send(new XoaPhongTroCommand(id), ct);
        return Ok(new { ThanhCong = true, ThongBao = "Đã chuyển phòng trọ vào Thùng rác. Bạn có thể khôi phục hoặc xóa vĩnh viễn tại mục Thùng rác." });
    }

    /// <summary>
    /// Lấy danh sách các phòng trọ đã chuyển vào Thùng rác của chủ trọ
    /// </summary>
    [HttpGet("phong-tro/thung-rac")]
    public async Task<IActionResult> LayDanhSachThungRac(CancellationToken ct = default)
    {
        var list = await Mediator.Send(new LayDanhSachThungRacQuery(), ct);
        return Ok(new
        {
            ThanhCong = true,
            TongSoLuong = list.Count,
            DuLieu = list
        });
    }

    /// <summary>
    /// Khôi phục phòng trọ từ Thùng rác về danh sách hoạt động
    /// </summary>
    [HttpPost("phong-tro/{id}/khoi-phuc")]
    public async Task<IActionResult> KhoiPhucPhongTro(string id, CancellationToken ct = default)
    {
        var maPhong = await Mediator.Send(new KhoiPhucPhongTroCommand(id), ct);
        return Ok(new
        {
            ThanhCong = true,
            ThongBao = $"Khôi phục phòng trọ thành công! Mã phòng hiện tại: {maPhong}",
            MaPhong = maPhong
        });
    }

    /// <summary>
    /// Xóa vĩnh viễn 1 phòng trọ khỏi CSDL (giải phóng hoàn toàn mã phòng nếu chưa từng có hợp đồng/hóa đơn)
    /// </summary>
    [HttpDelete("phong-tro/{id}/vinh-vien")]
    public async Task<IActionResult> XoaPhongTroVinhVien(string id, CancellationToken ct = default)
    {
        var maPhongCu = await Mediator.Send(new XoaPhongTroVinhVienCommand(id), ct);
        return Ok(new
        {
            ThanhCong = true,
            ThongBao = $"Đã xóa vĩnh viễn phòng trọ {maPhongCu} khỏi hệ thống. Mã phòng {maPhongCu} đã được giải phóng hoàn toàn."
        });
    }

    /// <summary>
    /// Dọn sạch toàn bộ phòng trong Thùng rác đủ điều kiện xóa vĩnh viễn
    /// </summary>
    [HttpDelete("phong-tro/thung-rac/don-sach")]
    public async Task<IActionResult> DonSachThungRac(CancellationToken ct = default)
    {
        var r = await Mediator.Send(new DonSachThungRacCommand(), ct);
        return Ok(new
        {
            ThanhCong = true,
            ThongBao = r.ThongBao,
            SoLuongDaXoa = r.SoLuongDaXoa,
            SoLuongGiuLai = r.SoLuongGiuLai
        });
    }
    #endregion

    #region 3. QUẢN LÝ TIN ĐĂNG (LISTINGS)
    /// <summary>
    /// Lấy danh sách tin đăng của các phòng thuộc quyền quản lý của chủ trọ
    /// </summary>
    [HttpGet("tin-dang")]
    public async Task<IActionResult> LayDanhSachTinDang([FromQuery] TrangThaiTinDang? trangThai, CancellationToken ct = default)
    {
        var list = await Mediator.Send(new LayDanhSachTinDangChuTroQuery(trangThai), ct);
        return Ok(new { ThanhCong = true, TongSoLuong = list.Count, DuLieu = list });
    }

    /// <summary>
    /// Tạm dừng hoặc kích hoạt lại hiển thị tin đăng
    /// </summary>
    [HttpPatch("tin-dang/{id}/trang-thai")]
    public async Task<IActionResult> DoiTrangThaiTinDang(string id, [FromBody] DoiTrangThaiTinDangRequest request, CancellationToken ct = default)
    {
        var trangThai = await Mediator.Send(new DoiTrangThaiTinDangChuTroCommand(id, request), ct);
        return Ok(new { ThanhCong = true, ThongBao = "Đổi trạng thái tin đăng thành công!", TrangThai = trangThai });
    }

    /// <summary>
    /// Gia hạn thời gian hiển thị tin đăng (+30, 60, 90 ngày)
    /// </summary>
    [HttpPost("tin-dang/{id}/gia-han")]
    public async Task<IActionResult> GiaHanTinDang(string id, [FromBody] GiaHanTinDangRequest request, CancellationToken ct = default)
    {
        var exp = await Mediator.Send(new GiaHanTinDangChuTroCommand(id, request), ct);
        return Ok(new { ThanhCong = true, ThongBao = "Gia hạn tin đăng thành công!", NgayHetHanMoi = exp });
    }
    #endregion

    #region 4. YÊU CẦU LIÊN HỆ & LỊCH HẸN (INQUIRIES)
    /// <summary>
    /// Hộp thư yêu cầu liên hệ / đặt lịch hẹn xem phòng từ sinh viên
    /// </summary>
    [HttpGet("yeu-cau-lien-he")]
    public async Task<IActionResult> LayDanhSachYeuCauLienHe([FromQuery] TrangThaiLienHe? trangThai, CancellationToken ct = default)
    {
        var list = await Mediator.Send(new LayDanhSachYeuCauLienHeChuTroQuery(trangThai), ct);
        return Ok(new { ThanhCong = true, TongSoLuong = list.Count, DuLieu = list });
    }

    /// <summary>
    /// Xử lý yêu cầu liên hệ: đổi trạng thái, xác nhận lịch hẹn chính thức, lưu ghi chú nội bộ
    /// </summary>
    [HttpPut("yeu-cau-lien-he/{id}")]
    public async Task<IActionResult> CapNhatYeuCauLienHe(string id, [FromBody] CapNhatYeuCauLienHeRequest request, CancellationToken ct = default)
    {
        await Mediator.Send(new CapNhatYeuCauLienHeChuTroCommand(id, request), ct);
        return Ok(new { ThanhCong = true, ThongBao = "Cập nhật yêu cầu liên hệ thành công!" });
    }

    /// <summary>
    /// Xóa cuộc hẹn / yêu cầu liên hệ khỏi hệ thống (đặc biệt khi đã hủy hoặc đã đóng để tối ưu bộ nhớ)
    /// </summary>
    [HttpDelete("yeu-cau-lien-he/{id}")]
    public async Task<IActionResult> XoaYeuCauLienHe(string id, CancellationToken ct = default)
    {
        await Mediator.Send(new XoaYeuCauLienHeChuTroCommand(id), ct);
        return Ok(new { ThanhCong = true, ThongBao = "Đã xóa yêu cầu liên hệ thành công!" });
    }

    /// <summary>
    /// Xóa toàn bộ các cuộc hẹn đã đóng / hoàn tất để giải phóng dữ liệu
    /// </summary>
    [HttpDelete("yeu-cau-lien-he/don-dep")]
    public async Task<IActionResult> DonDepCuocHenDaDong(CancellationToken ct = default)
    {
        var count = await Mediator.Send(new DonDepCacCuocHenDaDongCommand(), ct);
        return Ok(new { ThanhCong = true, ThongBao = $"Đã dọn dẹp {count} cuộc hẹn đã đóng.", SoLuongDaXoa = count });
    }
    #endregion

    #region 5. XUẤT & NHẬP DANH SÁCH PHÒNG EXCEL VỚI CLOSEDXML
    /// <summary>
    /// Xuất danh sách toàn bộ phòng trọ của chủ trọ hiện tại ra tệp .xlsx
    /// </summary>
    [HttpGet("excel/xuat-phong")]
    public async Task<IActionResult> XuatDanhSachPhongExcel(CancellationToken ct = default)
    {
        var bytes = await Mediator.Send(new XuatDanhSachPhongExcelQuery(), ct);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Danh_Sach_Phong_Tro_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
    }

    /// <summary>
    /// Tải tệp Excel mẫu chuẩn (.xlsx) để chủ trọ điền danh sách phòng cần nhập hàng loạt
    /// </summary>
    [HttpGet("excel/tai-mau")]
    public async Task<IActionResult> TaiTepMauNhapPhongExcel(CancellationToken ct = default)
    {
        var bytes = await Mediator.Send(new TaiTepMauNhapPhongExcelQuery(), ct);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Mau_Nhap_Phong_Tro_TroSinhVien.xlsx");
    }

    /// <summary>
    /// Bước 2 & 3: Tải tệp Excel (.xlsx) lên để máy chủ kiểm tra cấu trúc và đối soát lỗi từng dòng
    /// </summary>
    [HttpPost("excel/kiem-tra-file")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> KiemTraTepNhapPhongExcel(IFormFile? file, CancellationToken ct = default)
    {
        var uploaded = file ?? (Request.HasFormContentType && Request.Form.Files.Count > 0 ? Request.Form.Files[0] : null);
        Stream? stream = uploaded?.OpenReadStream();
        try
        {
            var result = await Mediator.Send(new KiemTraTepNhapPhongExcelCommand(stream, uploaded?.FileName, uploaded?.Length ?? 0), ct);
            return Ok(new
            {
                ThanhCong = true,
                ThongBao = $"Đã kiểm tra {result.TongSoDong} dòng: {result.SoDongHopLe} dòng hợp lệ, {result.SoDongLoi} dòng có lỗi.",
                DuLieu = result
            });
        }
        finally
        {
            if (stream != null)
            {
                await stream.DisposeAsync();
            }
        }
    }

    /// <summary>
    /// Bước 4: Xác nhận lưu các dòng phòng trọ hợp lệ từ bảng xem trước Excel vào CSDL (Tin đăng ở chế độ Bản nháp)
    /// </summary>
    [HttpPost("excel/xac-nhan-nhap")]
    public async Task<IActionResult> XacNhanNhapPhongTuExcel([FromBody] XacNhanNhapExcelRequest request, CancellationToken ct = default)
    {
        var result = await Mediator.Send(new XacNhanLuuPhongTuExcelCommand(request), ct);
        return Ok(new
        {
            ThanhCong = true,
            ThongBao = result.ThongBao,
            SoPhongDaTao = result.SoPhongDaTao,
            SoDongBoQua = result.SoDongBoQua,
            DanhSachMaPhongMoi = result.DanhSachMaPhongMoi,
            DuLieu = result
        });
    }
    #endregion

    #region 6. QUẢN LÝ HỢP ĐỒNG & THANH LÝ TRẢ PHÒNG
    /// <summary>
    /// Lấy danh sách hợp đồng thuê các phòng trọ của chủ trọ
    /// </summary>
    [HttpGet("hop-dong")]
    public async Task<IActionResult> LayDanhSachHopDong([FromQuery] string? phongTroId, [FromQuery] string? trangThai, CancellationToken ct = default)
    {
        var dtos = await Mediator.Send(new LayDanhSachHopDongChuTroQuery(phongTroId, trangThai), ct);
        return Ok(new
        {
            ThanhCong = true,
            ThongBao = "Lấy danh sách hợp đồng thuê thành công!",
            TongSoLuong = dtos.Count,
            DuLieu = dtos
        });
    }

    /// <summary>
    /// Lấy chi tiết hợp đồng thuê kèm hồ sơ CT01 và biên bản bàn giao
    /// </summary>
    [HttpGet("hop-dong/{id}")]
    public async Task<IActionResult> LayChiTietHopDong(string id, CancellationToken ct = default)
    {
        var dto = await Mediator.Send(new LayChiTietHopDongChuTroQuery(id), ct);
        return Ok(new
        {
            ThanhCong = true,
            ThongBao = "Lấy chi tiết hợp đồng thành công!",
            DuLieu = dto
        });
    }

    /// <summary>
    /// Chủ trọ duyệt và ký xác nhận hợp đồng & biên bản bàn giao
    /// </summary>
    [HttpPost("hop-dong/{id}/ky-xac-nhan")]
    public async Task<IActionResult> ChuTroKyXacNhanHopDong(string id, CancellationToken ct = default)
    {
        var r = await Mediator.Send(new ChuTroKyXacNhanHopDongCommand(id), ct);
        return Ok(new
        {
            ThanhCong = true,
            ThongBao = r.ThongBao,
            TrangThai = r.TrangThai,
            ChuTroDaKy = r.ChuTroDaKy
        });
    }

    /// <summary>
    /// Chủ trọ gửi yêu cầu thông báo kèm tệp PDF hợp đồng tới Ban Quản trị để kiểm duyệt và kích hoạt ký số niêm phong Blockchain
    /// </summary>
    [HttpPost("hop-dong/{id}/yeu-cau-niem-phong-blockchain")]
    [Consumes("multipart/form-data", "application/json")]
    public async Task<IActionResult> YeuCauNiemPhongBlockchain(string id, CancellationToken ct = default)
    {
        IFormFile? file = null;
        if (Request.HasFormContentType && Request.Form.Files.Count > 0)
        {
            file = Request.Form.Files["fileHopDongPdf"] ?? Request.Form.Files[0];
        }

        Stream? stream = null;
        if (file != null)
        {
            stream = file.OpenReadStream();
        }

        try
        {
            var r = await Mediator.Send(new YeuCauNiemPhongBlockchainChuTroCommand(id, stream, file?.FileName, file?.Length ?? 0), ct);
            return Ok(new
            {
                ThanhCong = true,
                ThongBao = r.ThongBao,
                r.YeuCauNiemPhongBlockchain,
                r.AdminDaDuyetNiemPhong,
                r.DaNiemPhongBlockchain,
                r.DuongDanFilePdf,
                r.TepPdfTenGoc,
                r.BlockchainDataHash
            });
        }
        finally
        {
            if (stream != null)
                await stream.DisposeAsync();
        }
    }

    /// <summary>
    /// Tải / Xem tệp PDF hợp đồng của Chủ trọ
    /// </summary>
    [HttpGet("hop-dong/{id}/tep-pdf")]
    public async Task<IActionResult> XemTepPdfHopDong(string id, CancellationToken ct = default)
    {
        var f = await Mediator.Send(new XemTepPdfHopDongChuTroQuery(id), ct);
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{f.SafeAsciiName}\"; filename*=UTF-8''{f.EncodedName}");
        return PhysicalFile(f.PhysicalPath, "application/pdf", enableRangeProcessing: true);
    }

    /// <summary>
    /// Chủ trọ chốt thuê và khởi tạo hồ sơ hợp đồng cho sinh viên (trạng thái Chờ ký, Chủ trọ chưa ký sẵn)
    /// </summary>
    [HttpPost("tao-hop-dong")]
    public async Task<IActionResult> TaoHopDongChoSinhVien([FromBody] TaoHopDongChuTroRequest dto, CancellationToken ct = default)
    {
        var r = await Mediator.Send(new TaoHopDongChoSinhVienCommand(dto), ct);
        return Ok(new
        {
            ThanhCong = true,
            ThongBao = r.ThongBao,
            HopDongId = r.HopDongId,
            MaHopDong = r.MaHopDong
        });
    }

    /// <summary>
    /// Chủ trọ cập nhật danh mục thiết bị bàn giao phòng cho hợp đồng
    /// </summary>
    [HttpPut("hop-dong/{id}/thiet-bi-ban-giao")]
    public async Task<IActionResult> CapNhatThietBiBanGiao(string id, [FromBody] CapNhatThietBiBanGiaoRequest dto, CancellationToken ct = default)
    {
        var r = await Mediator.Send(new CapNhatThietBiBanGiaoCommand(id, dto), ct);
        return Ok(new
        {
            ThanhCong = true,
            ThongBao = r.ThongBao,
            DanhSachThietBiJson = r.DanhSachThietBiJson
        });
    }

    /// <summary>
    /// Chủ trọ xác nhận trả phòng, chốt biên bản thanh lý, hoàn cọc và cập nhật trạng thái phòng
    /// </summary>
    [HttpPost("hop-dong/{id}/thanh-ly-tra-phong")]
    public async Task<IActionResult> ThanhLyTraPhong(string id, [FromBody] ThanhLyTraPhongDto dto, CancellationToken ct = default)
    {
        var r = await Mediator.Send(new ThanhLyTraPhongChuTroCommand(id, dto), ct);
        return Ok(new
        {
            ThanhCong = true,
            ThongBao = r.ThongBao,
            TrangThaiPhong = r.TrangThaiPhong,
            TienCocHoanLai = r.TienCocHoanLai,
            DuLieu = r.DuLieu
        });
    }

    /// <summary>
    /// Chủ trọ điều chỉnh ngày hiệu lực hợp đồng (trước khi ký khóa hoặc theo thỏa thuận)
    /// </summary>
    [HttpPut("hop-dong/{id}/thoi-han")]
    public async Task<IActionResult> CapNhatThoiHanHopDongChuTro(string id, [FromBody] CapNhatThoiHanHopDongDto dto, CancellationToken ct = default)
    {
        var r = await Mediator.Send(new CapNhatThoiHanHopDongChuTroCommand(id, dto), ct);
        return Ok(new
        {
            ThanhCong = true,
            ThongBao = r.ThongBao,
            NgayBatDau = r.NgayBatDau,
            NgayKetThuc = r.NgayKetThuc,
            NgayDongTienHangThang = r.NgayDongTienHangThang
        });
    }

    /// <summary>
    /// Chủ trọ duyệt/từ chối yêu cầu gia hạn hoặc chủ động gia hạn trực tiếp (tạo hợp đồng kế thừa #HD-...-GH1 ở trạng thái ChoKy)
    /// </summary>
    [HttpPost("hop-dong/{id}/gia-han")]
    public async Task<IActionResult> GiaHanHopDongChuTro(string id, [FromBody] GiaHanHopDongChuTroDto dto, CancellationToken ct = default)
    {
        var r = await Mediator.Send(new GiaHanHopDongChuTroCommand(id, dto), ct);
        return Ok(new
        {
            ThanhCong = true,
            ThongBao = r.ThongBao,
            DaGiaHan = r.DaGiaHan,
            HopDongCuId = r.HopDongCuId,
            HopDongMoiId = r.HopDongMoiId,
            MaHopDongMoi = r.MaHopDongMoi,
            NgayBatDauMoi = r.NgayBatDauMoi,
            NgayKetThucMoi = r.NgayKetThucMoi,
            GiaThueMoi = r.GiaThueMoi
        });
    }
    #endregion

    #region 7. QUẢN LÝ PHÒNG ĐANG CHO THUÊ & NHẮN TIN / PHẢN ÁNH NGƯỜI THUÊ
    /// <summary>
    /// Lấy danh sách chi tiết các phòng đang cho thuê kèm hồ sơ người thuê, hợp đồng & tình trạng sự cố
    /// </summary>
    [HttpGet("phong-dang-thue")]
    public async Task<IActionResult> LayDanhSachPhongDangChoThue(CancellationToken ct = default)
    {
        var r = await Mediator.Send(new LayDanhSachPhongDangChoThueQuery(), ct);
        return Ok(new
        {
            ThanhCong = true,
            TongSoPhongDangThue = r.TongSoPhongDangThue,
            TongDoanhThuThang = r.TongDoanhThuThang,
            TongTienCocDangGiu = r.TongTienCocDangGiu,
            TongPhanAnhCanXuLy = r.TongPhanAnhCanXuLy,
            DuLieu = r.DuLieu
        });
    }

    /// <summary>
    /// Lấy danh sách tất cả phản ánh & cuộc trò chuyện trực tiếp của người thuê tại các phòng thuộc Chủ trọ
    /// </summary>
    [HttpGet("phan-anh")]
    public async Task<IActionResult> LayDanhSachPhanAnhChuTro([FromQuery] string? phongTroId = null, [FromQuery] string? trangThai = null, CancellationToken ct = default)
    {
        var r = await Mediator.Send(new LayDanhSachPhanAnhChuTroQuery(phongTroId, trangThai), ct);
        return Ok(new
        {
            ThanhCong = true,
            TongSoLuong = r.TongSoLuong,
            SoChuaGiaiQuyet = r.SoChuaGiaiQuyet,
            DuLieu = r.DuLieu
        });
    }

    /// <summary>
    /// Xem chi tiết một cuộc trò chuyện / phản ánh của người thuê
    /// </summary>
    [HttpGet("phan-anh/{id}")]
    public async Task<IActionResult> LayChiTietPhanAnhChuTro(string id, CancellationToken ct = default)
    {
        var dto = await Mediator.Send(new LayChiTietPhanAnhChuTroQuery(id), ct);
        return Ok(new
        {
            ThanhCong = true,
            DuLieu = dto
        });
    }

    /// <summary>
    /// Chủ trọ chủ động mở cuộc trò chuyện trực tiếp với người đang thuê phòng
    /// </summary>
    [HttpPost("phan-anh/mo-tro-chuyen")]
    public async Task<IActionResult> MoTroChuyenVoiNguoiThue([FromBody] MoTroChuyenTrucTiepDto dto, CancellationToken ct = default)
    {
        var r = await Mediator.Send(new MoTroChuyenVoiNguoiThueCommand(dto), ct);
        return Ok(new
        {
            ThanhCong = true,
            ThongBao = r.ThongBao,
            Id = r.Id,
            DuLieu = r.DuLieu
        });
    }

    /// <summary>
    /// Chủ trọ gửi tin nhắn trực tiếp / phản hồi trong phiếu phản ánh của người thuê
    /// </summary>
    [HttpPost("phan-anh/{id}/binh-luan")]
    public async Task<IActionResult> ThemBinhLuanPhanAnhChuTro(string id, [FromBody] ThemBinhLuanDto dto, CancellationToken ct = default)
    {
        var r = await Mediator.Send(new ThemBinhLuanPhanAnhChuTroCommand(id, dto), ct);
        return Ok(new
        {
            ThanhCong = true,
            ThongBao = r.ThongBao,
            BinhLuanId = r.BinhLuanId,
            DuLieu = r.DuLieu
        });
    }

    /// <summary>
    /// Chủ trọ cập nhật trạng thái xử lý phản ánh (Đang xử lý / Đã giải quyết)
    /// </summary>
    [HttpPatch("phan-anh/{id}/trang-thai")]
    public async Task<IActionResult> CapNhatTrangThaiPhanAnhChuTro(string id, [FromBody] CapNhatTrangThaiPhanAnhChuTroDto dto, CancellationToken ct = default)
    {
        var r = await Mediator.Send(new CapNhatTrangThaiPhanAnhChuTroCommand(id, dto), ct);
        return Ok(new
        {
            ThanhCong = true,
            ThongBao = r.ThongBao,
            TrangThai = r.TrangThai
        });
    }
    #endregion

    #region 8. BẢNG TIN XÓM TRỌ (CHỦ TRỌ ĐĂNG KHÔNG CẦN ADMIN DUYỆT)
    /// <summary>
    /// Lấy danh sách các thông báo xóm trọ do chủ trọ này tạo
    /// </summary>
    [HttpGet("thong-bao")]
    public async Task<IActionResult> LayDanhSachThongBao(
        [FromQuery] string? tuKhoa = null,
        [FromQuery] string? loaiThongBao = null,
        [FromQuery] string? mucDoUuTien = null,
        [FromQuery] string? phongTroId = null,
        [FromQuery] string? trangThai = null,
        CancellationToken ct = default)
    {
        var r = await Mediator.Send(new LayDanhSachThongBaoChuTroQuery(tuKhoa, loaiThongBao, mucDoUuTien, phongTroId, trangThai), ct);
        return Ok(new
        {
            thanhCong = true,
            thongBao = "Lấy danh sách thông báo xóm trọ thành công!",
            thongKe = r.ThongKe,
            duLieu = r.DuLieu
        });
    }

    /// <summary>
    /// Lấy chi tiết một thông báo xóm trọ
    /// </summary>
    [HttpGet("thong-bao/{id}")]
    public async Task<IActionResult> LayChiTietThongBao(string id, CancellationToken ct = default)
    {
        var dto = await Mediator.Send(new LayChiTietThongBaoChuTroQuery(id), ct);
        return Ok(new
        {
            thanhCong = true,
            duLieu = dto
        });
    }

    /// <summary>
    /// Thêm mới thông báo xóm trọ
    /// </summary>
    [HttpPost("thong-bao")]
    public async Task<IActionResult> TaoThongBao([FromBody] TaoThongBaoXomTroRequest request, CancellationToken ct = default)
    {
        var r = await Mediator.Send(new TaoThongBaoChuTroCommand(request), ct);
        return Ok(new
        {
            thanhCong = true,
            thongBao = "Đăng thông báo xóm trọ thành công!",
            thongBaoId = r.Id
        });
    }

    /// <summary>
    /// Cập nhật thông báo xóm trọ
    /// </summary>
    [HttpPut("thong-bao/{id}")]
    public async Task<IActionResult> CapNhatThongBao(string id, [FromBody] CapNhatThongBaoXomTroRequest request, CancellationToken ct = default)
    {
        await Mediator.Send(new CapNhatThongBaoChuTroCommand(id, request), ct);
        return Ok(new
        {
            thanhCong = true,
            thongBao = "Cập nhật thông báo thành công!"
        });
    }

    /// <summary>
    /// Bật/tắt ghim thông báo lên đầu trang
    /// </summary>
    [HttpPatch("thong-bao/{id}/ghim")]
    public async Task<IActionResult> GhimThongBao(string id, CancellationToken ct = default)
    {
        var r = await Mediator.Send(new GhimThongBaoChuTroCommand(id), ct);
        return Ok(new
        {
            thanhCong = true,
            thongBao = r.ThongBao,
            ghimDauTrang = r.GhimDauTrang
        });
    }

    /// <summary>
    /// Xóa mềm thông báo
    /// </summary>
    [HttpDelete("thong-bao/{id}")]
    public async Task<IActionResult> XoaThongBao(string id, CancellationToken ct = default)
    {
        await Mediator.Send(new XoaThongBaoChuTroCommand(id), ct);
        return Ok(new
        {
            thanhCong = true,
            thongBao = "Đã xóa thông báo xóm trọ."
        });
    }

    /// <summary>
    /// Tải lên ảnh đính kèm cho thông báo xóm trọ
    /// </summary>
    [HttpPost("thong-bao/upload-anh")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadAnhThongBao(IFormFile file, CancellationToken ct = default)
    {
        await using var stream = file?.OpenReadStream();
        var url = await Mediator.Send(new UploadAnhThongBaoCommand(stream, file?.FileName, file?.Length ?? 0, file?.ContentType), ct);
        return Ok(new
        {
            thanhCong = true,
            thongBao = "Tải ảnh thông báo thành công!",
            duongDan = url
        });
    }
    #endregion
}

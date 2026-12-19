using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Features.SinhVien.DanhGia;
using TroSinhVien.Application.Features.SinhVien.Dashboard;
using TroSinhVien.Application.Features.SinhVien.HoaDon;
using TroSinhVien.Application.Features.SinhVien.HopDong;
using TroSinhVien.Application.Features.SinhVien.LichHen;
using TroSinhVien.Application.Features.SinhVien.PhanAnh;
using TroSinhVien.Application.Features.SinhVien.ThongBao;

namespace TroSinhVien.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SinhVien")]
public class SinhVienController : BaseApiController
{
    #region 1. TỔNG QUAN THUÊ TRỌ (DASHBOARD SINH VIÊN)

    /// <summary>
    /// Lấy toàn bộ dữ liệu tổng quan cho trang Dashboard sinh viên thuê trọ
    /// </summary>
    [HttpGet("dashboard")]
    public async Task<IActionResult> LayDashboardSinhVien()
    {
        var result = await Mediator.Send(new LayDashboardSinhVienQuery());
        return Ok(new
        {
            thanhCong = true,
            thongBao = "Lấy dữ liệu Dashboard sinh viên thành công!",
            duLieu = result
        });
    }

    #endregion

    #region 2. HỢP ĐỒNG & THỦ TỤC 3 BƯỚC NHẬN PHÒNG (CT01, KÝ HĐ, BÀN GIAO)

    /// <summary>
    /// Sinh viên tải lên ảnh giấy tờ tùy thân (CCCD mặt trước, mặt sau, thẻ sinh viên, ảnh bàn giao)
    /// </summary>
    [HttpPost("upload-anh")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadAnhGiayTo([FromForm] List<IFormFile> files)
    {
        var items = files.Select(f => new UploadFileItem(f.OpenReadStream(), f.FileName, f.Length)).ToList();
        try
        {
            var uploadedUrls = await Mediator.Send(new UploadAnhGiayToCommand(items));
            return Ok(new
            {
                thanhCong = true,
                thongBao = $"Đã tải lên thành công {uploadedUrls.Count} ảnh giấy tờ.",
                duLieu = uploadedUrls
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
    /// Sinh viên tiến hành đặt phòng và khởi tạo hợp đồng thuê (từ lịch hẹn đã xác nhận hoặc trực tiếp)
    /// </summary>
    [HttpPost("dat-phong")]
    public async Task<IActionResult> DatPhongVaKhoiTaoHopDong([FromBody] DatPhongRequestDto dto)
    {
        var result = await Mediator.Send(new DatPhongVaKhoiTaoHopDongCommand(dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao = result.ThongBao,
            duLieu = result.DuLieu
        });
    }

    /// <summary>
    /// Lấy toàn bộ lịch sử các hợp đồng thuê phòng (kể cả hợp đồng đã kết thúc) của sinh viên
    /// </summary>
    [HttpGet("hop-dong/lich-su")]
    public async Task<IActionResult> LayDanhSachHopDongLuuTru()
    {
        var list = await Mediator.Send(new LayDanhSachHopDongLuuTruQuery());
        return Ok(new
        {
            thanhCong = true,
            tongSoLuong = list.Count,
            duLieu = list
        });
    }

    /// <summary>
    /// Xem chi tiết một hợp đồng cụ thể trong lịch sử của sinh viên
    /// </summary>
    [HttpGet("hop-dong/{id}")]
    public async Task<IActionResult> LayChiTietHopDongLuuTru(string id)
    {
        var dto = await Mediator.Send(new LayChiTietHopDongSinhVienQuery(id));
        return Ok(new
        {
            thanhCong = true,
            duLieu = dto
        });
    }

    /// <summary>
    /// Tải tệp PDF của hợp đồng thuê trọ đã tạo
    /// </summary>
    [HttpGet("hop-dong/{id}/tep-pdf")]
    public async Task<IActionResult> XemTepPdfHopDongSinhVien(string id)
    {
        var res = await Mediator.Send(new XemTepPdfHopDongSinhVienQuery(id));
        Response.Headers["Content-Disposition"] = "inline; filename*=UTF-8''" + res.EncodedName;
        return PhysicalFile(res.PhysicalPath, "application/pdf", res.SafeAsciiName);
    }

    /// <summary>
    /// Lấy chi tiết hợp đồng thuê đang còn hiệu lực gần nhất của sinh viên
    /// </summary>
    [HttpGet("hop-dong")]
    public async Task<IActionResult> LayHopDongHienTai()
    {
        var res = await Mediator.Send(new LayHopDongHienTaiSinhVienQuery());
        return Ok(new
        {
            thanhCong = true,
            thongBao = res.ThongBao,
            duLieu = res.DuLieu
        });
    }

    /// <summary>
    /// Bước 1: Khai báo và cập nhật hồ sơ tạm trú theo biểu mẫu CT01 (TC-A08)
    /// </summary>
    [HttpPut("thu-tuc/tam-tru-ct01")]
    public async Task<IActionResult> CapNhatHoSoTamTruCT01([FromBody] CapNhatTamTruCt01Dto dto)
    {
        var result = await Mediator.Send(new KhaiBaoTamTruCt01Command(dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao = result.ThongBao,
            duLieu = result.DuLieu
        });
    }

    /// <summary>
    /// Cập nhật ngày bắt đầu, ngày kết thúc & kỳ thanh toán hợp đồng trước khi Chủ trọ ký khóa
    /// </summary>
    [HttpPut("thu-tuc/thoi-han-hop-dong")]
    public async Task<IActionResult> CapNhatThoiHanHopDong([FromBody] CapNhatThoiHanHopDongDto dto)
    {
        var result = await Mediator.Send(new CapNhatThoiHanHopDongSinhVienCommand(dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao = result.ThongBao,
            duLieu = result.DuLieu
        });
    }

    /// <summary>
    /// Bước 2: Ký xác nhận hợp đồng điện tử (TC-A09)
    /// </summary>
    [HttpPost("thu-tuc/ky-hop-dong")]
    public async Task<IActionResult> KyHopDongDienTu([FromBody] KyHopDongDto dto)
    {
        var result = await Mediator.Send(new KyHopDongSinhVienCommand(dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao = result.ThongBao,
            ngayKy = result.DuLieu.NgayKy,
            trangThai = result.DuLieu.TrangThai
        });
    }

    /// <summary>
    /// Lấy biên bản bàn giao phòng trọ đang liên kết với hợp đồng hiện tại
    /// </summary>
    [HttpGet("thu-tuc/bien-ban-ban-giao")]
    public async Task<IActionResult> LayBienBanBanGiao()
    {
        var dto = await Mediator.Send(new LayBienBanBanGiaoQuery());
        return Ok(new
        {
            thanhCong = true,
            thongBao = "Lấy biên bản bàn giao thành công!",
            duLieu = dto
        });
    }

    /// <summary>
    /// Bước 3: Đồng ý và ký biên bản bàn giao phòng trọ (TC-A10)
    /// </summary>
    [HttpPost("thu-tuc/ky-bien-ban-ban-giao")]
    public async Task<IActionResult> KyBienBanBanGiao([FromBody] KyBienBanBanGiaoDto dto)
    {
        var result = await Mediator.Send(new KyBienBanBanGiaoCommand(dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao = result.ThongBao,
            duLieu = result.DuLieu
        });
    }

    /// <summary>
    /// Sinh viên gửi thông báo yêu cầu trả phòng (báo trước tối thiểu 15-30 ngày)
    /// </summary>
    [HttpPost("hop-dong/yeu-cau-tra-phong")]
    public async Task<IActionResult> YeuCauTraPhong([FromBody] YeuCauTraPhongDto dto)
    {
        var result = await Mediator.Send(new YeuCauTraPhongCommand(dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao = result.ThongBao,
            ngayDuKien = result.NgayDuKien,
            duLieu = result.DuLieu
        });
    }

    /// <summary>
    /// Sinh viên hủy bỏ yêu cầu trả phòng đã gửi
    /// </summary>
    [HttpPost("hop-dong/huy-yeu-cau-tra-phong")]
    public async Task<IActionResult> HuyYeuCauTraPhong()
    {
        var thongBao = await Mediator.Send(new HuyYeuCauTraPhongCommand());
        return Ok(new
        {
            thanhCong = true,
            thongBao
        });
    }

    /// <summary>
    /// Sinh viên gửi yêu cầu gia hạn hợp đồng đang hiệu lực
    /// </summary>
    [HttpPost("hop-dong/yeu-cau-gia-han")]
    public async Task<IActionResult> YeuCauGiaHanHopDong([FromBody] YeuCauGiaHanHopDongDto dto)
    {
        var duLieu = await Mediator.Send(new YeuCauGiaHanHopDongCommand(dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao = "Đã gửi yêu cầu gia hạn hợp đồng tới Chủ trọ thành công!",
            duLieu
        });
    }

    /// <summary>
    /// Sinh viên hủy yêu cầu gia hạn hợp đồng đang chờ duyệt
    /// </summary>
    [HttpPost("hop-dong/huy-yeu-cau-gia-han")]
    public async Task<IActionResult> HuyYeuCauGiaHanHopDong()
    {
        var duLieu = await Mediator.Send(new HuyYeuCauGiaHanHopDongCommand());
        return Ok(new
        {
            thanhCong = true,
            thongBao = "Đã hủy yêu cầu gia hạn hợp đồng.",
            duLieu
        });
    }

    #endregion

    #region 3. HỆ THỐNG TICKET PHẢN ÁNH BẤT CẬP & SỰ CỐ (TRAO ĐỔI 2 CHIỀU)

    /// <summary>
    /// Lấy danh sách phiếu phản ánh của sinh viên
    /// </summary>
    [HttpGet("phan-anh")]
    public async Task<IActionResult> LayDanhSachPhanAnh([FromQuery] string? trangThai)
    {
        var result = await Mediator.Send(new LayDanhSachPhanAnhSinhVienQuery(trangThai));
        return Ok(new
        {
            thanhCong = true,
            thongBao = result.ThongBao,
            tongSoLuong = result.TongSoLuong,
            duLieu = result.DuLieu
        });
    }

    /// <summary>
    /// Xem chi tiết một phiếu phản ánh và dòng thời gian trao đổi 2 chiều
    /// </summary>
    [HttpGet("phan-anh/{id}")]
    public async Task<IActionResult> LayChiTietPhanAnh(string id)
    {
        var result = await Mediator.Send(new LayChiTietPhanAnhSinhVienQuery(id));
        return Ok(new
        {
            thanhCong = true,
            thongBao = "Lấy chi tiết phản ánh thành công!",
            duLieu = result
        });
    }

    /// <summary>
    /// Gửi phiếu phản ánh bất cập / sự cố mới & mở luồng nhắn tin trực tiếp với Chủ trọ
    /// </summary>
    [HttpPost("phan-anh")]
    public async Task<IActionResult> TaoPhanAnhMoi([FromBody] TaoPhanAnhSuCoDto dto)
    {
        var result = await Mediator.Send(new TaoPhanAnhSinhVienCommand(dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao = result.ThongBao,
            id = result.Id,
            maPhieu = result.MaPhieu,
            duLieu = result.DuLieu
        });
    }

    /// <summary>
    /// Mở nhanh cuộc trò chuyện trực tiếp với Chủ trọ của phòng đang thuê
    /// </summary>
    [HttpPost("phan-anh/mo-tro-chuyen")]
    public async Task<IActionResult> MoTroChuyenVoiChuTro([FromBody] MoTroChuyenTrucTiepDto? dto)
    {
        var result = await Mediator.Send(new MoTroChuyenSinhVienCommand(dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao = result.ThongBao,
            id = result.Id,
            duLieu = result.DuLieu
        });
    }

    /// <summary>
    /// Gửi bình luận / tin nhắn trao đổi trong phiếu phản ánh (giao tiếp 2 chiều)
    /// </summary>
    [HttpPost("phan-anh/{id}/binh-luan")]
    public async Task<IActionResult> ThemBinhLuan(string id, [FromBody] ThemBinhLuanDto dto)
    {
        var result = await Mediator.Send(new ThemBinhLuanSinhVienCommand(id, dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao = result.ThongBao,
            binhLuanId = result.BinhLuanId,
            duLieu = result.DuLieu
        });
    }

    /// <summary>
    /// Sinh viên xác nhận vấn đề đã khắc phục xong -> Đóng phiếu & Đánh giá mức độ hài lòng
    /// </summary>
    [HttpPost("phan-anh/{id}/xac-nhan-hoan-thanh")]
    public async Task<IActionResult> XacNhanHoanThanhPhanAnh(string id, [FromBody] DanhGiaHaiLongPhanAnhDto dto)
    {
        var thongBao = await Mediator.Send(new XacNhanHoanThanhPhanAnhCommand(id, dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao
        });
    }

    /// <summary>
    /// Khiếu nại chuyển tiếp lên Quản trị viên nếu chủ trọ chậm trễ
    /// </summary>
    [HttpPost("phan-anh/{id}/khieu-nai-quan-tri")]
    public async Task<IActionResult> KhieuNaiLenQuanTri(string id)
    {
        var thongBao = await Mediator.Send(new KhieuNaiQuanTriPhanAnhCommand(id));
        return Ok(new
        {
            thanhCong = true,
            thongBao
        });
    }

    #endregion

    #region 4. LỊCH HẸN & BÁO CÁO VI PHẠM

    /// <summary>
    /// Lấy danh sách lịch hẹn xem phòng của sinh viên
    /// </summary>
    [HttpGet("lich-hen")]
    public async Task<IActionResult> LayDanhSachLichHen()
    {
        var result = await Mediator.Send(new LayDanhSachLichHenSinhVienQuery());
        return Ok(new
        {
            thanhCong = true,
            thongBao = result.ThongBao,
            tongSoLuong = result.TongSoLuong,
            duLieu = result.DuLieu
        });
    }

    /// <summary>
    /// Sinh viên xác nhận tham gia lịch hẹn xem phòng sau khi chủ trọ đã xác nhận (Xác nhận 2 chiều)
    /// </summary>
    [HttpPost("lich-hen/{id}/xac-nhan")]
    public async Task<IActionResult> SinhVienXacNhanLichHen(string id)
    {
        var result = await Mediator.Send(new XacNhanLichHenSinhVienCommand(id));
        return Ok(new
        {
            thanhCong = true,
            thongBao = result.ThongBao,
            chuTroDaXacNhan = result.ChuTroDaXacNhan,
            sinhVienDaXacNhan = result.SinhVienDaXacNhan,
            caHaiDaXacNhan = result.CaHaiDaXacNhan
        });
    }

    /// <summary>
    /// Hủy lịch hẹn xem phòng
    /// </summary>
    [HttpPost("lich-hen/{id}/huy")]
    public async Task<IActionResult> HuyLichHen(string id)
    {
        var thongBao = await Mediator.Send(new HuyLichHenSinhVienCommand(id));
        return Ok(new
        {
            thanhCong = true,
            thongBao
        });
    }

    /// <summary>
    /// Xóa lịch hẹn xem phòng khỏi hệ thống (dành cho sinh viên muốn dọn dẹp các lịch đã hủy/đã đóng)
    /// </summary>
    [HttpDelete("lich-hen/{id}")]
    public async Task<IActionResult> XoaLichHenSinhVien(string id)
    {
        var thongBao = await Mediator.Send(new XoaLichHenSinhVienCommand(id));
        return Ok(new
        {
            thanhCong = true,
            thongBao
        });
    }

    /// <summary>
    /// Gửi báo cáo vi phạm phòng trọ / tin đăng cho Quản trị viên
    /// </summary>
    [HttpPost("bao-cao-vi-pham")]
    public async Task<IActionResult> GuiBaoCaoViPham([FromBody] TaoBaoCaoViPhamDto dto)
    {
        var result = await Mediator.Send(new GuiBaoCaoViPhamSinhVienCommand(dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao = result.ThongBao,
            baoCaoId = result.BaoCaoId
        });
    }

    #endregion

    #region 5. HÓA ĐƠN TIỀN TRỌ & ĐIỆN NƯỚC HÀNG THÁNG

    /// <summary>
    /// Lấy danh sách hóa đơn tiền trọ và điện nước của sinh viên
    /// </summary>
    [HttpGet("hoa-don")]
    public async Task<IActionResult> LayDanhSachHoaDon()
    {
        var list = await Mediator.Send(new LayDanhSachHoaDonSinhVienQuery());
        return Ok(new
        {
            thanhCong = true,
            thongBao = "Lấy danh sách hóa đơn thành công!",
            duLieu = list
        });
    }

    /// <summary>
    /// Xem chi tiết một hóa đơn tiền trọ
    /// </summary>
    [HttpGet("hoa-don/{id}")]
    public async Task<IActionResult> LayChiTietHoaDon(string id)
    {
        var dto = await Mediator.Send(new LayChiTietHoaDonSinhVienQuery(id));
        return Ok(new
        {
            thanhCong = true,
            duLieu = dto
        });
    }

    /// <summary>
    /// Xác nhận thanh toán hóa đơn (chuyển khoản / tiền mặt)
    /// </summary>
    [HttpPost("hoa-don/{id}/thanh-toan")]
    public async Task<IActionResult> ThanhToanHoaDon(string id, [FromBody] ThanhToanHoaDonDto dto)
    {
        var thongBao = await Mediator.Send(new ThanhToanHoaDonSinhVienCommand(id, dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao
        });
    }

    #endregion

    #region 6. THÔNG BÁO XÓM TRỌ

    /// <summary>
    /// Lấy danh sách thông báo xóm trọ (toàn khu trọ hoặc phòng hiện tại)
    /// </summary>
    [HttpGet("thong-bao-xom-tro")]
    public async Task<IActionResult> LayThongBaoXomTro(
        [FromQuery] string? loaiThongBao = null,
        [FromQuery] string? mucDoUuTien = null,
        [FromQuery] string? phamVi = null,
        [FromQuery] string? tuKhoa = null)
    {
        var list = await Mediator.Send(new LayThongBaoXomTroSinhVienQuery(loaiThongBao, mucDoUuTien, phamVi, tuKhoa));
        return Ok(new
        {
            thanhCong = true,
            duLieu = list
        });
    }

    [HttpPost("thong-bao-xom-tro/{id}/da-doc")]
    public async Task<IActionResult> DanhDauDaDocThongBaoXomTro(string id, CancellationToken ct = default)
    {
        await Mediator.Send(new TroSinhVien.Application.Features.ThongBao.DanhDauDaDocThongBaoXomTroCommand(id), ct);
        return Ok(new
        {
            thanhCong = true,
            thongBao = "Đã đánh dấu đã đọc thông báo xóm trọ."
        });
    }

    #endregion

    #region 7. ĐÁNH GIÁ & REVIEW PHÒNG TRỌ

    /// <summary>
    /// Lấy danh sách đánh giá phòng trọ do sinh viên hiện tại đã viết
    /// </summary>
    [HttpGet("danh-gia")]
    public async Task<IActionResult> LayDanhGiaCuaSinhVien()
    {
        var list = await Mediator.Send(new LayDanhGiaCuaSinhVienQuery());
        return Ok(new
        {
            thanhCong = true,
            duLieu = list
        });
    }

    /// <summary>
    /// Viết đánh giá phòng trọ mới
    /// </summary>
    [HttpPost("danh-gia")]
    public async Task<IActionResult> TaoDanhGiaPhongTro([FromBody] TaoDanhGiaPhongTroDto dto)
    {
        var result = await Mediator.Send(new TaoDanhGiaSinhVienCommand(dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao = result.ThongBao,
            danhGiaId = result.DanhGiaId
        });
    }

    #endregion
}

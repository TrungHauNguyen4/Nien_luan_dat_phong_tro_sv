using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Features.PhongTro.Commands;
using TroSinhVien.Application.Features.PhongTro.Queries;
using TroSinhVien.Application.Features.PhongTro.YeuThich;

namespace TroSinhVien.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PhongTroController : BaseApiController
{
    /// <summary>Lấy danh sách phòng trọ tổng quát (hỗ trợ hiển thị trang chủ)</summary>
    [HttpGet]
    public async Task<IActionResult> LayDanhSachPhongTro(CancellationToken ct)
    {
        var danhSach = await Mediator.Send(new LayDanhSachPhongTroQuery(), ct);
        return Ok(new { ThanhCong = true, TongSoLuong = danhSach.Count, DuLieu = danhSach });
    }

    /// <summary>Tìm kiếm và lọc phòng trọ đa tiêu chí (Giá, Diện tích, Khu vực, Bán kính GPS, Tiện ích, Sắp xếp, Phân trang)</summary>
    [HttpGet("tim-kiem")]
    public async Task<IActionResult> TimKiemPhongTro([FromQuery] TimKiemPhongTroRequest request, CancellationToken ct)
        => Ok(new { ThanhCong = true, DuLieu = await Mediator.Send(new TimKiemPhongTroQuery(request), ct) });

    /// <summary>Lấy chi tiết thông tin phòng trọ theo mã Id (tăng lượt xem)</summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> LayChiTietPhongTro(string id, CancellationToken ct)
    {
        var r = await Mediator.Send(new LayChiTietPhongTroQuery(id), ct);
        return Ok(new { ThanhCong = true, DuLieu = r.PhongTro, PhongTuongTu = r.PhongTuongTu });
    }

    /// <summary>So sánh đối đầu 1 đến 4 phòng trọ theo ma trận thông số kỹ thuật và tiện ích</summary>
    [HttpGet("so-sanh")]
    public async Task<IActionResult> SoSanhPhongTro([FromQuery] string? ids, [FromQuery] List<string>? danhSachId, CancellationToken ct)
    {
        var r = await Mediator.Send(new SoSanhPhongTroQuery(ids, danhSachId), ct);
        return Ok(new { ThanhCong = true, TongSoPhongSoSanh = r.TongSoPhong, DuLieu = r.KetQua });
    }

    /// <summary>Tìm kiếm phòng trọ gần trường học theo khoảng cách tọa độ GPS (Spatial Distance)</summary>
    [HttpGet("gantruong/{truongHocId}")]
    public async Task<IActionResult> TimPhongGanTruong(string truongHocId, [FromQuery] double banKinhKm = 2.0, CancellationToken ct = default)
    {
        var r = await Mediator.Send(new TimPhongGanTruongQuery(truongHocId, banKinhKm), ct);
        return Ok(new
        {
            ThanhCong = true,
            TruongHoc = r.TruongHoc,
            BanKinhKm = r.BanKinhKm,
            TongSoTimThay = r.DanhSach.Count,
            DuLieu = r.DanhSach
        });
    }

    /// <summary>Lấy danh sách phòng trọ đã lưu yêu thích của người dùng hiện tại</summary>
    [HttpGet("yeu-thich")]
    [HttpGet("yeu-thich/danh-sach")]
    public async Task<IActionResult> LayDanhSachYeuThich(CancellationToken ct)
    {
        var danhSach = await Mediator.Send(new LayDanhSachYeuThichQuery(), ct);
        return Ok(new { ThanhCong = true, TongSoLuong = danhSach.Count, DuLieu = danhSach });
    }

    /// <summary>Lấy danh sách mã phòng đã lưu yêu thích (để Frontend gán icon tim đỏ)</summary>
    [HttpGet("yeu-thich/ids")]
    [Authorize]
    public async Task<IActionResult> LayDanhSachIdYeuThich(CancellationToken ct)
        => Ok(new { ThanhCong = true, DuLieu = await Mediator.Send(new LayDanhSachIdYeuThichQuery(), ct) });

    /// <summary>Thêm phòng trọ vào danh sách yêu thích</summary>
    [HttpPost("{id}/yeu-thich")]
    [Authorize]
    public async Task<IActionResult> ThemYeuThich(string id, CancellationToken ct)
        => Ok(new { ThanhCong = true, ThongBao = await Mediator.Send(new ThemYeuThichCommand(id), ct) });

    /// <summary>Xóa phòng trọ khỏi danh sách yêu thích</summary>
    [HttpDelete("{id}/yeu-thich")]
    [Authorize]
    public async Task<IActionResult> XoaYeuThich(string id, CancellationToken ct)
    {
        await Mediator.Send(new XoaYeuThichCommand(id), ct);
        return Ok(new { ThanhCong = true, ThongBao = "Đã xóa phòng khỏi danh sách yêu thích!" });
    }

    /// <summary>Đặt lịch hẹn xem phòng trọ</summary>
    [HttpPost("{id}/dat-lich")]
    public async Task<IActionResult> DatLichHenXemPhong(string id, [FromBody] DatLichHenRequestDto dto, CancellationToken ct)
    {
        var maYeuCau = await Mediator.Send(new DatLichHenCommand(
            id, dto.HoTen, dto.SoDienThoai, dto.Email, dto.TruongHoc,
            dto.KhungGio, dto.NgayHen, dto.SoNguoiO, dto.GhiChu, dto.LoiNhan), ct);

        return Ok(new
        {
            ThanhCong = true,
            MaYeuCau = maYeuCau,
            ThongBao = "Đặt lịch hẹn xem phòng thành công! Chủ trọ sẽ liên hệ bạn trong thời gian sớm nhất."
        });
    }

    /// <summary>Lấy danh sách đánh giá công khai của phòng trọ</summary>
    [HttpGet("{id}/danh-gia")]
    public async Task<IActionResult> LayDanhGiaPhongTro(string id, CancellationToken ct)
    {
        var list = await Mediator.Send(new LayDanhGiaPhongTroQuery(id), ct);
        return Ok(new { thanhCong = true, tongSo = list.Count, duLieu = list });
    }

    /// <summary>Gửi báo cáo vi phạm tin đăng / phòng trọ (hỗ trợ cả khách và mọi vai trò)</summary>
    [HttpPost("{id}/bao-cao")]
    public async Task<IActionResult> BaoCaoPhongTro(string id, [FromBody] TaoBaoCaoViPhamDto dto, CancellationToken ct)
    {
        var baoCaoId = await Mediator.Send(new BaoCaoPhongTroCommand(id, dto.PhongTroId, dto.LyDo, dto.MoTaChiTiet), ct);
        return Ok(new
        {
            thanhCong = true,
            thongBao = "Gửi báo cáo vi phạm thành công! Ban quản trị sẽ xác minh và xử lý nghiêm các trường hợp sai lệch.",
            baoCaoId
        });
    }

    /// <summary>Lấy thống kê số liệu thực tế cho trang chủ</summary>
    [HttpGet("thong-ke-trang-chu")]
    public async Task<IActionResult> LayThongKeTrangChu(CancellationToken ct)
        => Ok(new { thanhCong = true, duLieu = await Mediator.Send(new LayThongKeTrangChuQuery(), ct) });
}

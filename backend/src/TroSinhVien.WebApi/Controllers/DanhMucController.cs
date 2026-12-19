using Microsoft.AspNetCore.Mvc;
using TroSinhVien.Application.Features.DanhMuc.Queries;

namespace TroSinhVien.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DanhMucController : BaseApiController
{
    /// <summary>Lấy danh mục tiện ích phòng trọ</summary>
    [HttpGet("tienich")]
    public async Task<IActionResult> LayDanhSachTienIch(CancellationToken ct)
        => Ok(new { ThanhCong = true, DuLieu = await Mediator.Send(new LayDanhSachTienIchQuery(), ct) });

    /// <summary>Lấy danh mục khu vực hành chính (phường/xã, quận/huyện)</summary>
    [HttpGet("khuvuc")]
    public async Task<IActionResult> LayDanhSachKhuVuc(CancellationToken ct)
        => Ok(new { ThanhCong = true, DuLieu = await Mediator.Send(new LayDanhSachKhuVucQuery(), ct) });

    /// <summary>Lấy danh mục trường học đại học, cao đẳng</summary>
    [HttpGet("truonghoc")]
    public async Task<IActionResult> LayDanhSachTruongHoc(CancellationToken ct)
        => Ok(new { ThanhCong = true, DuLieu = await Mediator.Send(new LayDanhMucTruongHocQuery(), ct) });

    /// <summary>Lấy danh mục các loại phòng trọ</summary>
    [HttpGet("loaiphong")]
    public async Task<IActionResult> LayDanhSachLoaiPhong(CancellationToken ct)
        => Ok(new { ThanhCong = true, DuLieu = await Mediator.Send(new LayDanhSachLoaiPhongQuery(), ct) });
}

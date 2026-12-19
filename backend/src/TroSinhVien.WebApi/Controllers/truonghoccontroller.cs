using Microsoft.AspNetCore.Mvc;
using TroSinhVien.Application.Features.DanhMuc.Queries;

namespace TroSinhVien.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TruongHocController : BaseApiController
{
    /// <summary>Lấy danh sách trường đại học / cao đẳng</summary>
    [HttpGet]
    public async Task<IActionResult> LayDanhSachTruongHoc(CancellationToken ct)
        => Ok(new { ThanhCong = true, DuLieu = await Mediator.Send(new LayDanhSachTruongHocQuery(), ct) });
}

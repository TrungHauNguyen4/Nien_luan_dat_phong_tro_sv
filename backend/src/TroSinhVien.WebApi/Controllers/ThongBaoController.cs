using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TroSinhVien.Application.Features.ThongBao;

namespace TroSinhVien.WebApi.Controllers;

[Authorize]
[Route("api/thong-bao")]
public class ThongBaoController : BaseApiController
{
    [HttpGet]
    public async Task<IActionResult> LayDanhSach(
        [FromQuery] bool chuaDoc = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        var result = await Mediator.Send(new LayDanhSachThongBaoCaNhanQuery(chuaDoc, page, pageSize), ct);
        return Ok(new
        {
            thanhCong = true,
            duLieu = result.DuLieu,
            soChuaDoc = result.SoChuaDoc,
            tongSo = result.TongSo
        });
    }

    [HttpGet("so-chua-doc")]
    public async Task<IActionResult> DemChuaDoc(CancellationToken ct = default)
    {
        var count = await Mediator.Send(new DemThongBaoChuaDocQuery(), ct);
        return Ok(new
        {
            thanhCong = true,
            soChuaDoc = count
        });
    }

    [HttpPatch("{id}/da-doc")]
    public async Task<IActionResult> DanhDauDaDoc(string id, CancellationToken ct = default)
    {
        await Mediator.Send(new DanhDauDaDocThongBaoCommand(id), ct);
        return Ok(new
        {
            thanhCong = true,
            thongBao = "Đã đánh dấu đã đọc."
        });
    }

    [HttpPatch("doc-tat-ca")]
    public async Task<IActionResult> DocTatCa(CancellationToken ct = default)
    {
        var count = await Mediator.Send(new DanhDauDocTatCaThongBaoCommand(), ct);
        return Ok(new
        {
            thanhCong = true,
            soDaCapNhat = count,
            thongBao = "Đã đánh dấu tất cả thông báo là đã đọc."
        });
    }

    [HttpGet("cai-dat")]
    public async Task<IActionResult> LayCaiDat(CancellationToken ct = default)
    {
        var dto = await Mediator.Send(new LayCaiDatThongBaoQuery(), ct);
        return Ok(new
        {
            thanhCong = true,
            duLieu = dto
        });
    }

    [HttpPut("cai-dat")]
    public async Task<IActionResult> CapNhatCaiDat([FromBody] CapNhatCaiDatThongBaoRequest request, CancellationToken ct = default)
    {
        var dto = await Mediator.Send(new CapNhatCaiDatThongBaoCommand(request), ct);
        return Ok(new
        {
            thanhCong = true,
            thongBao = "Đã lưu cài đặt thông báo!",
            duLieu = dto
        });
    }
}

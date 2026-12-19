using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Features.Admin.BaoCaoViPham;
using TroSinhVien.Application.Features.Admin.Blockchain;
using TroSinhVien.Application.Features.Admin.DanhMuc;
using TroSinhVien.Application.Features.Admin.Dashboard;
using TroSinhVien.Application.Features.Admin.NguoiDung;
using TroSinhVien.Application.Features.Admin.PhanAnh;
using TroSinhVien.Application.Features.Admin.TinDang;

namespace TroSinhVien.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "QuanTri")]
public class AdminController : BaseApiController
{
    #region 1. TỔNG QUAN HỆ THỐNG (ADMIN DASHBOARD)

    /// <summary>
    /// Thống kê toàn diện hệ thống sàn cho Dashboard Quản trị viên
    /// </summary>
    [HttpGet("dashboard")]
    public async Task<IActionResult> LayThongKeAdminDashboard()
    {
        var result = await Mediator.Send(new LayThongKeAdminDashboardQuery());
        return Ok(new
        {
            thanhCong = true,
            thongBao = "Lấy dữ liệu Dashboard Quản trị viên thành công!",
            duLieu = result
        });
    }

    #endregion

    #region 2. HÀNG ĐỢI KIỂM DUYỆT TIN ĐĂNG (MODERATION QUEUE)

    /// <summary>
    /// Lấy danh sách tin đăng trong hàng đợi kiểm duyệt
    /// </summary>
    [HttpGet("kiem-duyet/tin-dang")]
    public async Task<IActionResult> LayDanhSachTinKiemDuyet(
        [FromQuery] string? trangThai,
        [FromQuery] string? tuKhoa,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10)
    {
        var result = await Mediator.Send(new LayDanhSachTinKiemDuyetQuery(trangThai, tuKhoa, pageNumber, pageSize));
        return Ok(new
        {
            thanhCong = true,
            thongBao = result.ThongBao,
            tongSoLuong = result.TongSoLuong,
            trangHienTai = result.TrangHienTai,
            soLuongMoiTrang = result.SoLuongMoiTrang,
            duLieu = result.DuLieu
        });
    }

    /// <summary>
    /// Xem chi tiết tin đăng chờ duyệt
    /// </summary>
    [HttpGet("kiem-duyet/tin-dang/{id}")]
    public async Task<IActionResult> LayChiTietTinKiemDuyet(string id)
    {
        var dto = await Mediator.Send(new LayChiTietTinKiemDuyetQuery(id));
        return Ok(new
        {
            thanhCong = true,
            thongBao = "Lấy chi tiết tin đăng kiểm duyệt thành công!",
            duLieu = dto
        });
    }

    /// <summary>
    /// Phê duyệt tin đăng (Kích hoạt hiển thị lên sàn)
    /// </summary>
    [HttpPost("kiem-duyet/tin-dang/{id}/duyet")]
    public async Task<IActionResult> PheDuyetTinDang(string id, [FromBody] PheDuyetTinDangDto dto)
    {
        var result = await Mediator.Send(new PheDuyetTinDangCommand(id, dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao = result.ThongBao,
            ngayHetHan = result.NgayHetHan
        });
    }

    /// <summary>
    /// Từ chối tin đăng kèm lý do và ghi chú hướng dẫn sửa đổi
    /// </summary>
    [HttpPost("kiem-duyet/tin-dang/{id}/tu-choi")]
    public async Task<IActionResult> TuChoiTinDang(string id, [FromBody] TuChoiTinDangDto dto)
    {
        var thongBao = await Mediator.Send(new TuChoiTinDangCommand(id, dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao
        });
    }

    #endregion

    #region 3. BÁO CÁO VI PHẠM (PHÒNG ẢO, SAI LỆCH THÔNG TIN)

    /// <summary>
    /// Lấy danh sách báo cáo vi phạm phòng trọ từ người dùng
    /// </summary>
    [HttpGet("bao-cao-vi-pham")]
    public async Task<IActionResult> LayDanhSachBaoCaoViPham([FromQuery] bool? daXuLy)
    {
        var result = await Mediator.Send(new LayDanhSachBaoCaoViPhamQuery(daXuLy));
        return Ok(new
        {
            thanhCong = true,
            thongBao = result.ThongBao,
            tongSoLuong = result.TongSoLuong,
            duLieu = result.DuLieu
        });
    }

    /// <summary>
    /// Xử lý báo cáo vi phạm (Bác bỏ hoặc Gỡ bỏ tin đăng & cảnh cáo)
    /// </summary>
    [HttpPost("bao-cao-vi-pham/{id}/xu-ly")]
    public async Task<IActionResult> XuLyBaoCaoViPham(string id, [FromBody] XuLyBaoCaoViPhamDto dto)
    {
        var result = await Mediator.Send(new XuLyBaoCaoViPhamCommand(id, dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao = result.ThongBao,
            ketQua = result.KetQua
        });
    }

    #endregion

    #region 4. PHẢN ÁNH BẤT CẬP GỬI ĐẾN QUẢN TRỊ VIÊN

    /// <summary>
    /// Lấy danh sách phản ánh gửi tới Quản trị viên hoặc được sinh viên khiếu nại lên
    /// </summary>
    [HttpGet("phan-anh")]
    public async Task<IActionResult> LayDanhSachPhanAnhQuanTri()
    {
        var result = await Mediator.Send(new LayDanhSachPhanAnhAdminQuery());
        return Ok(new
        {
            thanhCong = true,
            thongBao = result.ThongBao,
            tongSoLuong = result.TongSoLuong,
            duLieu = result.DuLieu
        });
    }

    /// <summary>
    /// Quản trị viên gửi phản hồi / bình luận điều phối trong phiếu phản ánh
    /// </summary>
    [HttpPost("phan-anh/{id}/phan-hoi")]
    public async Task<IActionResult> PhanHoiPhanAnh(string id, [FromBody] ThemBinhLuanDto dto)
    {
        var thongBao = await Mediator.Send(new PhanHoiPhanAnhAdminCommand(id, dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao
        });
    }

    #endregion

    #region 5. QUẢN LÝ NGƯỜI DÙNG HỆ THỐNG

    /// <summary>
    /// Lấy danh sách người dùng hệ thống (tìm kiếm, lọc vai trò, trạng thái)
    /// </summary>
    [HttpGet("nguoi-dung")]
    public async Task<IActionResult> LayDanhSachNguoiDung(
        [FromQuery] string? vaiTro,
        [FromQuery] int? trangThaiTaiKhoan,
        [FromQuery] string? tuKhoa,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 15)
    {
        var result = await Mediator.Send(new LayDanhSachNguoiDungAdminQuery(vaiTro, trangThaiTaiKhoan, tuKhoa, pageNumber, pageSize));
        return Ok(new
        {
            thanhCong = true,
            thongBao = result.ThongBao,
            tongSoLuong = result.TongSoLuong,
            trangHienTai = result.TrangHienTai,
            soLuongMoiTrang = result.SoLuongMoiTrang,
            duLieu = result.DuLieu
        });
    }

    /// <summary>
    /// Tạo tài khoản mới từ trang Quản trị
    /// </summary>
    [HttpPost("nguoi-dung")]
    public async Task<IActionResult> TaoNguoiDungMoi([FromBody] TaoNguoiDungAdminDto dto)
    {
        var result = await Mediator.Send(new TaoNguoiDungAdminCommand(dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao = result.ThongBao,
            userId = result.UserId
        });
    }

    /// <summary>
    /// Khóa / Mở khóa tài khoản người dùng
    /// </summary>
    [HttpPatch("nguoi-dung/{id}/trang-thai")]
    public async Task<IActionResult> DoiTrangThaiTaiKhoan(string id, [FromBody] DoiTrangThaiTaiKhoanDto dto)
    {
        var result = await Mediator.Send(new DoiTrangThaiTaiKhoanAdminCommand(id, dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao = result.ThongBao,
            trangThaiMoi = result.TrangThaiMoi
        });
    }

    /// <summary>
    /// Cập nhật thông tin người dùng từ Quản trị viên
    /// </summary>
    [HttpPut("nguoi-dung/{id}")]
    public async Task<IActionResult> CapNhatNguoiDung(string id, [FromBody] SuaNguoiDungAdminDto dto)
    {
        var result = await Mediator.Send(new CapNhatNguoiDungAdminCommand(id, dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao = result.ThongBao,
            duLieu = result.DuLieu
        });
    }

    /// <summary>
    /// Xóa tài khoản người dùng (Soft Delete an toàn)
    /// </summary>
    [HttpDelete("nguoi-dung/{id}")]
    public async Task<IActionResult> XoaNguoiDung(string id)
    {
        var thongBao = await Mediator.Send(new XoaNguoiDungAdminCommand(id));
        return Ok(new
        {
            thanhCong = true,
            thongBao
        });
    }

    #endregion

    #region 6. QUẢN TRỊ DANH MỤC MASTER DATA (KHU VỰC, TRƯỜNG HỌC, TIỆN ÍCH)

    // --- KHU VỰC ---
    [HttpGet("danhmuc/khu-vuc")]
    public async Task<IActionResult> LayDanhMucKhuVuc()
    {
        var list = await Mediator.Send(new LayDanhMucKhuVucAdminQuery());
        return Ok(new { thanhCong = true, duLieu = list });
    }

    [HttpPost("danhmuc/khu-vuc")]
    public async Task<IActionResult> TaoKhuVuc([FromBody] KhuVucCrudDto dto)
    {
        var item = await Mediator.Send(new TaoKhuVucCommand(dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao = "Thêm khu vực mới thành công!",
            duLieu = item
        });
    }

    [HttpDelete("danhmuc/khu-vuc/{id}")]
    public async Task<IActionResult> XoaKhuVuc(string id)
    {
        var thongBao = await Mediator.Send(new XoaKhuVucCommand(id));
        return Ok(new { thanhCong = true, thongBao });
    }

    [HttpPut("danhmuc/khu-vuc/{id}")]
    public async Task<IActionResult> CapNhatKhuVuc(string id, [FromBody] KhuVucCrudDto dto)
    {
        var item = await Mediator.Send(new CapNhatKhuVucCommand(id, dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao = "Cập nhật khu vực thành công!",
            duLieu = item
        });
    }

    // --- TRƯỜNG HỌC ---
    [HttpGet("danhmuc/truong-hoc")]
    public async Task<IActionResult> LayDanhMucTruongHoc()
    {
        var list = await Mediator.Send(new LayDanhMucTruongHocAdminQuery());
        return Ok(new { thanhCong = true, duLieu = list });
    }

    [HttpPost("danhmuc/truong-hoc")]
    public async Task<IActionResult> TaoTruongHoc([FromBody] TruongHocCrudDto dto)
    {
        var item = await Mediator.Send(new TaoTruongHocCommand(dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao = "Thêm trường học thành công!",
            duLieu = item
        });
    }

    [HttpPut("danhmuc/truong-hoc/{id}")]
    public async Task<IActionResult> CapNhatTruongHoc(string id, [FromBody] TruongHocCrudDto dto)
    {
        var item = await Mediator.Send(new CapNhatTruongHocCommand(id, dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao = "Cập nhật trường học thành công!",
            duLieu = item
        });
    }

    [HttpDelete("danhmuc/truong-hoc/{id}")]
    public async Task<IActionResult> XoaTruongHoc(string id)
    {
        var thongBao = await Mediator.Send(new XoaTruongHocCommand(id));
        return Ok(new { thanhCong = true, thongBao });
    }

    // --- TIỆN ÍCH ---
    [HttpGet("danhmuc/tien-ich")]
    public async Task<IActionResult> LayDanhMucTienIch()
    {
        var list = await Mediator.Send(new LayDanhMucTienIchAdminQuery());
        return Ok(new { thanhCong = true, duLieu = list });
    }

    [HttpPost("danhmuc/tien-ich")]
    public async Task<IActionResult> TaoTienIch([FromBody] TienIchCrudDto dto)
    {
        var item = await Mediator.Send(new TaoTienIchCommand(dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao = "Thêm tiện ích thành công!",
            duLieu = item
        });
    }

    [HttpPut("danhmuc/tien-ich/{id}")]
    public async Task<IActionResult> CapNhatTienIch(string id, [FromBody] TienIchCrudDto dto)
    {
        var item = await Mediator.Send(new CapNhatTienIchCommand(id, dto));
        return Ok(new
        {
            thanhCong = true,
            thongBao = "Cập nhật tiện ích thành công!",
            duLieu = item
        });
    }

    [HttpDelete("danhmuc/tien-ich/{id}")]
    public async Task<IActionResult> XoaTienIch(string id)
    {
        var thongBao = await Mediator.Send(new XoaTienIchCommand(id));
        return Ok(new { thanhCong = true, thongBao });
    }

    #endregion

    #region 7. KIỂM DUYỆT & NIÊM PHONG HỢP ĐỒNG BLOCKCHAIN (SEPOLIA)

    /// <summary>
    /// Danh sách hợp đồng thuê gửi yêu cầu niêm phong Blockchain
    /// </summary>
    [HttpGet("kiem-duyet/hop-dong-blockchain")]
    public async Task<IActionResult> LayDanhSachHopDongNiemPhong([FromQuery] string? trangThai)
    {
        var result = await Mediator.Send(new LayDanhSachHopDongNiemPhongQuery(trangThai));
        return Ok(new
        {
            ThanhCong = result.ThanhCong,
            TongSoLuong = result.TongSoLuong,
            DuLieu = result.DuLieu
        });
    }

    /// <summary>
    /// Lấy chi tiết hồ sơ hợp đồng để Admin kiểm duyệt (dạng bản xuất PDF / Dossier)
    /// </summary>
    [HttpGet("kiem-duyet/hop-dong-blockchain/{id}")]
    public async Task<IActionResult> LayChiTietHopDongNiemPhong(string id)
    {
        var dto = await Mediator.Send(new LayChiTietHopDongNiemPhongQuery(id));
        return Ok(new
        {
            ThanhCong = true,
            DuLieu = dto
        });
    }

    /// <summary>
    /// Bước 1: Admin kiểm duyệt và chấp thuận hồ sơ hợp đồng (Kích hoạt nút Niêm phong Blockchain sáng lên)
    /// </summary>
    [HttpPost("kiem-duyet/hop-dong-blockchain/{id}/duyet")]
    public async Task<IActionResult> DuyetHoSoHopDongNiemPhong(string id)
    {
        var result = await Mediator.Send(new DuyetHoSoHopDongNiemPhongCommand(id));
        return Ok(new
        {
            ThanhCong = result.ThanhCong,
            ThongBao = result.ThongBao,
            result.Id,
            result.MaHopDong,
            result.AdminDaDuyetNiemPhong,
            result.DaNiemPhongBlockchain
        });
    }

    /// <summary>
    /// Bước 2: Admin xác nhận trên Hộp thoại của trang -> Tiến hành ký số ECDSA và niêm phong On-Chain Sepolia
    /// </summary>
    [HttpPost("kiem-duyet/hop-dong-blockchain/{id}/niem-phong")]
    public async Task<IActionResult> TienHanhNiemPhongBlockchain(string id)
    {
        var result = await Mediator.Send(new TienHanhNiemPhongBlockchainCommand(id));
        if (result.OnChainTuTruoc)
        {
            return Ok(new
            {
                ThanhCong = true,
                ThongBao = result.ThongBao,
                BlockchainTxHash = result.TransactionHash,
                BlockchainDataHash = result.DataHash,
                BlockchainBlockNumber = result.BlockNumber,
                BlockchainTimestamp = result.Timestamp
            });
        }

        return Ok(new
        {
            ThanhCong = true,
            ThongBao = result.ThongBao,
            result.Id,
            result.MaHopDong,
            result.DaNiemPhongBlockchain,
            TransactionHash = result.TransactionHash,
            DataHash = result.DataHash,
            BlockNumber = result.BlockNumber,
            result.Signer,
            result.Timestamp,
            result.ExplorerUrl
        });
    }

    /// <summary>
    /// Lấy dữ liệu mô hình cây phân cấp Hợp đồng Blockchain: Chủ trọ -> Sinh viên -> Danh sách hợp đồng
    /// </summary>
    [HttpGet("cay-hop-dong-blockchain")]
    public async Task<IActionResult> LayCayHopDongBlockchain()
    {
        var result = await Mediator.Send(new LayCayHopDongBlockchainQuery());
        return Ok(new { ThanhCong = true, DuLieu = result });
    }

    /// <summary>
    /// Tải / Xem tệp PDF hợp đồng gốc được lưu trữ trên server
    /// </summary>
    [HttpGet("hop-dong/{id}/tep-pdf")]
    public async Task<IActionResult> XemTepPdfHopDong(string id)
    {
        var result = await Mediator.Send(new XemTepPdfHopDongAdminQuery(id));
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{result.SafeAsciiName}\"; filename*=UTF-8''{result.EncodedName}");
        return PhysicalFile(result.PhysicalPath, "application/pdf", enableRangeProcessing: true);
    }

    /// <summary>
    /// Tra cứu công khai tính toàn vẹn của hợp đồng từ Blockchain (0 Gas, không cần đăng nhập)
    /// </summary>
    [AllowAnonymous]
    [HttpGet("xac-thuc-hop-dong/{hash}")]
    public async Task<IActionResult> XacThucHopDongCongKhai(string hash)
    {
        var result = await Mediator.Send(new XacThucHopDongCongKhaiQuery(hash));
        return Ok(new
        {
            ThanhCong = result.HopLe,
            DuLieu = result
        });
    }

    /// <summary>
    /// Kéo thả / Tải lên tệp PDF để giám định trực tiếp tính toàn vẹn On-Chain (0 Gas, không cần đăng nhập)
    /// </summary>
    [AllowAnonymous]
    [HttpPost("xac-thuc-hop-dong/kiem-tra-file")]
    public async Task<IActionResult> XacThucFileHopDongCongKhai()
    {
        IFormFile? file = null;
        if (Request.HasFormContentType && Request.Form.Files.Count > 0)
        {
            file = Request.Form.Files["file"] ?? Request.Form.Files[0];
        }

        if (file == null || file.Length == 0)
        {
            return BadRequest(new { ThanhCong = false, ThongBao = "Vui lòng chọn hoặc kéo thả tệp PDF cần giám định." });
        }

        var ext = Path.GetExtension(file.FileName).ToLower();
        if (ext != ".pdf")
        {
            return BadRequest(new { ThanhCong = false, ThongBao = "Hệ thống chỉ hỗ trợ giám định tệp định dạng PDF (.pdf)." });
        }

        if (file.Length > 20 * 1024 * 1024)
        {
            return BadRequest(new { ThanhCong = false, ThongBao = "Dung lượng tệp PDF không được vượt quá 20MB." });
        }

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms);
        var fileBytes = ms.ToArray();

        var result = await Mediator.Send(new XacThucFileHopDongCongKhaiCommand(fileBytes, file.FileName, file.Length));

        return Ok(new
        {
            ThanhCong = result.ThanhCong,
            DuLieu = result.DuLieu,
            FileHash = result.FileHash,
            FileName = result.FileName,
            FileSize = result.FileSize
        });
    }

    #endregion
}

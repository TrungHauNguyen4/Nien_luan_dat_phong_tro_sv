namespace TroSinhVien.Domain.Enums;

/// <summary>
/// Trạng thái xử lý phiếu phản ánh bất cập / sự cố
/// </summary>
public enum TrangThaiPhanAnh
{
    Moi = 1,                 // mới gửi
    DangXuLy = 2,            // chủ trọ hoặc admin đang xử lý
    DaGiaiQuyet = 3,         // đã khắc phục xong
    KhieuNaiQuanTri = 4      // sinh viên khiếu nại lên admin
}

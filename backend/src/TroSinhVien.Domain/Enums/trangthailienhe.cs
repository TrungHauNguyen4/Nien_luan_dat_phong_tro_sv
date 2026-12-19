namespace TroSinhVien.Domain.Enums;

/// <summary>
/// Trạng thái xử lý yêu cầu liên hệ / lịch hẹn xem phòng
/// </summary>
public enum TrangThaiLienHe
{
    Moi = 1,             // new
    DangXuLy = 2,        // processing
    DaPhanHoi = 3,       // replied
    DaDong = 4           // closed
}

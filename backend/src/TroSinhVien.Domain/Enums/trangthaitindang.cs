namespace TroSinhVien.Domain.Enums;

/// <summary>
/// Trạng thái kiểm duyệt và hiển thị của tin đăng
/// </summary>
public enum TrangThaiTinDang
{
    ChoDuyet = 1,        // pending
    DangHienThi = 2,     // active
    TuChoi = 3,          // rejected
    HetHan = 4,          // expired
    TamDung = 5          // stopped / paused
}

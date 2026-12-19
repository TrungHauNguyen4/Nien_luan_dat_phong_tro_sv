namespace TroSinhVien.Domain.Enums;

/// <summary>
/// Trạng thái hợp đồng thuê phòng trọ
/// </summary>
public enum TrangThaiHopDong
{
    BanNhap = 1,         // draft
    ChoKy = 2,           // awaiting signature
    DaKy = 3,            // active & signed
    DaChamDut = 4        // terminated
}

namespace TroSinhVien.Application.Common.Interfaces;

/// <summary>
/// Dịch vụ tạo và gửi thông báo cá nhân đến người dùng
/// </summary>
public interface INotificationService
{
    Task TaoThongBaoAsync(
        string nguoiNhanId,
        string loai,
        string tieuDe,
        string noiDung,
        string? duongDan = null,
        string? thamChieuId = null,
        CancellationToken ct = default);

    Task TaoThongBaoNhieuNguoiAsync(
        IEnumerable<string> nguoiNhanIds,
        string loai,
        string tieuDe,
        string noiDung,
        string? duongDan = null,
        string? thamChieuId = null,
        CancellationToken ct = default);
}

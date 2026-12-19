namespace TroSinhVien.Application.Common.Interfaces;

/// <summary>
/// Kênh đẩy thông báo realtime (SignalR) tới từng người dùng
/// </summary>
public interface IRealtimeNotificationPublisher
{
    Task PushToUserAsync(string userId, object payload, CancellationToken ct = default);
    Task PushToUsersAsync(IEnumerable<string> userIds, object payload, CancellationToken ct = default);
}

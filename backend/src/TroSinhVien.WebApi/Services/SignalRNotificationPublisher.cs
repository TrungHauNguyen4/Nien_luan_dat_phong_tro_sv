using Microsoft.AspNetCore.SignalR;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.WebApi.Hubs;

namespace TroSinhVien.WebApi.Services;

public sealed class SignalRNotificationPublisher : IRealtimeNotificationPublisher
{
    private readonly IHubContext<NotificationHub> _hubContext;

    public SignalRNotificationPublisher(IHubContext<NotificationHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task PushToUserAsync(string userId, object payload, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(userId)) return Task.CompletedTask;
        return _hubContext.Clients.Group(NotificationHub.UserGroup(userId))
            .SendAsync("thongBaoMoi", payload, ct);
    }

    public Task PushToUsersAsync(IEnumerable<string> userIds, object payload, CancellationToken ct = default)
    {
        var groups = userIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .Select(NotificationHub.UserGroup)
            .ToList();

        if (groups.Count == 0) return Task.CompletedTask;
        return _hubContext.Clients.Groups(groups).SendAsync("thongBaoMoi", payload, ct);
    }
}

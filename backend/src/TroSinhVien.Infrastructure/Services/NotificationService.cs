using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;

namespace TroSinhVien.Infrastructure.Services;

/// <summary>
/// Tạo thông báo cá nhân vào DB và đẩy realtime qua SignalR (nếu người dùng không tắt push)
/// </summary>
public sealed class NotificationService : INotificationService
{
    private readonly IApplicationDbContext _db;
    private readonly IRealtimeNotificationPublisher _realtime;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        IApplicationDbContext db,
        IRealtimeNotificationPublisher realtime,
        ILogger<NotificationService> logger)
    {
        _db = db;
        _realtime = realtime;
        _logger = logger;
    }

    public Task TaoThongBaoAsync(
        string nguoiNhanId,
        string loai,
        string tieuDe,
        string noiDung,
        string? duongDan = null,
        string? thamChieuId = null,
        CancellationToken ct = default)
        => TaoThongBaoNhieuNguoiAsync(new[] { nguoiNhanId }, loai, tieuDe, noiDung, duongDan, thamChieuId, ct);

    public async Task TaoThongBaoNhieuNguoiAsync(
        IEnumerable<string> nguoiNhanIds,
        string loai,
        string tieuDe,
        string noiDung,
        string? duongDan = null,
        string? thamChieuId = null,
        CancellationToken ct = default)
    {
        var ids = nguoiNhanIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .ToList();

        if (ids.Count == 0) return;

        var nowUtc = DateTime.UtcNow;
        var cleanTitle = tieuDe.Length > 250 ? tieuDe[..250] : tieuDe;
        var cleanBody = noiDung.Length > 1000 ? noiDung[..1000] : noiDung;

        // Kiểm tra cài đặt thông báo (nếu người dùng có cài đặt ChiNhanTinKhanCap hoặc tắt push)
        var settings = await _db.CaiDatThongBaos
            .AsNoTracking()
            .Where(c => ids.Contains(c.NguoiDungId))
            .ToDictionaryAsync(c => c.NguoiDungId, ct);

        var entities = new List<ThongBaoNguoiDung>(ids.Count);
        var pushTargets = new List<(string UserId, ThongBaoNguoiDung Entity)>();

        foreach (var uid in ids)
        {
            var entity = new ThongBaoNguoiDung
            {
                Id = "ntf-" + Guid.NewGuid().ToString("N")[..8],
                NguoiNhanId = uid,
                Loai = loai,
                TieuDe = cleanTitle,
                NoiDung = cleanBody,
                DuongDan = duongDan,
                ThamChieuId = thamChieuId,
                DaDoc = false,
                CreatedAt = nowUtc,
                UpdatedAt = nowUtc,
                IsDeleted = false
            };
            entities.Add(entity);

            var allowPush = !settings.TryGetValue(uid, out var cfg) || cfg.NhanThongBaoDay;
            if (allowPush)
            {
                pushTargets.Add((uid, entity));
            }
        }

        await _db.ThongBaoNguoiDungs.AddRangeAsync(entities, ct);
        await _db.SaveChangesAsync(ct);

        foreach (var (uid, entity) in pushTargets)
        {
            try
            {
                await _realtime.PushToUserAsync(uid, new
                {
                    id = entity.Id,
                    loai = entity.Loai,
                    tieuDe = entity.TieuDe,
                    noiDung = entity.NoiDung,
                    duongDan = entity.DuongDan,
                    daDoc = false,
                    createdAt = DateTime.SpecifyKind(entity.CreatedAt, DateTimeKind.Utc)
                }, ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Không thể đẩy thông báo realtime cho người dùng {UserId}", uid);
            }
        }
    }
}

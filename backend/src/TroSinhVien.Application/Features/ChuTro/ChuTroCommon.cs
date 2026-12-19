using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;
using TroSinhVien.Domain.Specifications;
using PhongTroEntity = TroSinhVien.Domain.Entities.PhongTro;
using TinDangEntity = TroSinhVien.Domain.Entities.TinDang;

namespace TroSinhVien.Application.Features.ChuTro;

internal static class ChuTroCommon
{
    public static string LayChuTroId(ICurrentUserService currentUser)
    {
        if (string.IsNullOrEmpty(currentUser.UserId))
            throw new UnauthorizedException("Phiên đăng nhập không hợp lệ.");
        return currentUser.UserId;
    }

    public static bool DaDuocAdminDuyetHopLe(TinDangEntity? tin)
    {
        return tin != null &&
               tin.TrangThai != TrangThaiTinDang.ChoDuyet &&
               tin.TrangThai != TrangThaiTinDang.TuChoi &&
               string.IsNullOrWhiteSpace(tin.LyDoTuChoi) &&
               tin.NgayDang.HasValue;
    }

    public static async Task<string> SinhMaPhongHopLeAsync(IRepository<PhongTroEntity> phongRepo, string chuTroId, CancellationToken ct = default)
    {
        var phongs = await phongRepo.ListAsync(new TatCaPhongCuaChuTroSpec(chuTroId), ct);
        var listMaPhongs = phongs.Select(p => p.MaPhong).ToList();

        int maxNum = 0;
        foreach (var ma in listMaPhongs)
        {
            if (!string.IsNullOrEmpty(ma) && ma.StartsWith("P", StringComparison.OrdinalIgnoreCase))
            {
                var numPart = ma.Substring(1);
                if (int.TryParse(numPart, out int n) && n > maxNum)
                {
                    maxNum = n;
                }
            }
        }

        int nextNum = maxNum + 1;
        string candidate = $"P{nextNum:D3}";
        while (listMaPhongs.Contains(candidate, StringComparer.OrdinalIgnoreCase))
        {
            nextNum++;
            candidate = $"P{nextNum:D3}";
        }

        return candidate;
    }

    public static DateTime GetVietnamNow() => DateTime.SpecifyKind(DateTime.UtcNow.AddHours(7), DateTimeKind.Unspecified);

    public static DateTime GetVietnamToday() => GetVietnamNow().Date;

    public static bool TryParseCalendarDate(string? raw, out DateTime parsedDate)
    {
        parsedDate = default;
        if (string.IsNullOrWhiteSpace(raw)) return false;

        var s = raw.Trim();
        if (s.Length >= 10 && s[4] == '-' && s[7] == '-')
        {
            var datePart = s.Substring(0, 10);
            if (DateTime.TryParseExact(datePart, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var isoDate))
            {
                parsedDate = DateTime.SpecifyKind(isoDate.Date, DateTimeKind.Unspecified);
                return true;
            }
        }

        string[] formats = { "yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "yyyy/MM/dd" };
        if (DateTime.TryParseExact(s, formats, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var exact))
        {
            parsedDate = DateTime.SpecifyKind(exact.Date, DateTimeKind.Unspecified);
            return true;
        }

        if (DateTime.TryParse(s, new System.Globalization.CultureInfo("vi-VN"), System.Globalization.DateTimeStyles.None, out var vi))
        {
            parsedDate = DateTime.SpecifyKind(vi.Date, DateTimeKind.Unspecified);
            return true;
        }

        return false;
    }
}

// ===== Specifications cơ bản cho Chủ trọ =====

internal sealed class TatCaPhongCuaChuTroSpec : BaseSpecification<PhongTroEntity>
{
    public TatCaPhongCuaChuTroSpec(string chuTroId)
    {
        Where(p => p.ChuTroId == chuTroId);
    }
}

internal sealed class PhongTroChuTroTheoMaSpec : BaseSpecification<PhongTroEntity>
{
    public PhongTroChuTroTheoMaSpec(string chuTroId, string maPhong)
    {
        Where(p => p.ChuTroId == chuTroId && p.MaPhong == maPhong);
    }
}

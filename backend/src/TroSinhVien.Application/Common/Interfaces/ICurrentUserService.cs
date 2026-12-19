namespace TroSinhVien.Application.Common.Interfaces;

/// <summary>Thông tin người dùng đang đăng nhập (lấy từ JWT), để Handler không phụ thuộc HttpContext.</summary>
public interface ICurrentUserService
{
    string? UserId { get; }
    string? UserName { get; }
    string? Role { get; }
    bool IsAuthenticated { get; }
}


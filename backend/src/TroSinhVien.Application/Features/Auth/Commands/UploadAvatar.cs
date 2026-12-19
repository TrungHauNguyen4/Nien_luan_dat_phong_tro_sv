using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Interfaces;

namespace TroSinhVien.Application.Features.Auth.Commands;

/// <summary>Content = null khi không có tệp được gửi lên.</summary>
public record UploadAvatarCommand(Stream? Content, string? FileName, long Length) : IRequest<UploadAvatarResult>;

public record UploadAvatarResult(string DuongDanAnh, NguoiDungDto NguoiDung);

public sealed class UploadAvatarHandler : IRequestHandler<UploadAvatarCommand, UploadAvatarResult>
{
    private const long ToiDa = 5 * 1024 * 1024;
    private static readonly string[] DuoiChoPhep = { ".jpg", ".jpeg", ".png", ".webp" };

    private readonly IRepository<NguoiDung> _nguoiDungs;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;
    private readonly IFileStorageService _storage;

    public UploadAvatarHandler(IRepository<NguoiDung> nguoiDungs, IUnitOfWork uow, ICurrentUserService currentUser, IFileStorageService storage)
    {
        _nguoiDungs = nguoiDungs;
        _uow = uow;
        _currentUser = currentUser;
        _storage = storage;
    }

    public async Task<UploadAvatarResult> Handle(UploadAvatarCommand request, CancellationToken ct)
    {
        var userId = AuthMapper.LayUserId(_currentUser);
        var u = await _nguoiDungs.FirstOrDefaultAsync(new NguoiDungTheoIdSpec(userId, chiChuaXoa: true, tracking: true), ct)
            ?? throw new NotFoundException("Không tìm thấy tài khoản người dùng.");

        if (request.Content is null || request.Length == 0)
            throw new BadRequestException("Vui lòng chọn một tệp ảnh đại diện hợp lệ.");

        if (request.Length > ToiDa)
            throw new BadRequestException("Dung lượng ảnh đại diện tối đa là 5MB.");

        var ext = Path.GetExtension(request.FileName ?? string.Empty).ToLower();
        if (!DuoiChoPhep.Contains(ext))
            throw new BadRequestException("Định dạng ảnh không được hỗ trợ. Vui lòng chọn file .JPG, .PNG hoặc .WEBP.");

        var fileName = $"avt_{userId}_{DateTime.UtcNow:yyyyMMddHHmmss}{ext}";
        var url = await _storage.SaveAsync(request.Content, "avatars", fileName, ct);

        u.AnhDaiDien = url;
        u.UpdatedAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync(ct);

        return new UploadAvatarResult(url, AuthMapper.ToDto(u));
    }
}


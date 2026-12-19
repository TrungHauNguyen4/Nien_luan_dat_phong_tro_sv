using TroSinhVien.Application.Common.Interfaces;

namespace TroSinhVien.WebApi.Services;

/// <summary>Lưu tệp vào wwwroot/uploads/{folder}.</summary>
public class LocalFileStorageService : IFileStorageService
{
    private readonly IWebHostEnvironment _env;

    public LocalFileStorageService(IWebHostEnvironment env)
    {
        _env = env;
    }

    private string GetUploadsRoot()
    {
        var webRoot = string.IsNullOrEmpty(_env.WebRootPath)
            ? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot")
            : _env.WebRootPath;
        return Path.GetFullPath(Path.Combine(webRoot, "uploads"));
    }

    public async Task<string> SaveAsync(Stream content, string folder, string fileName, CancellationToken cancellationToken = default)
    {
        var safeFolder = Path.GetFileName(folder.Trim().Trim('/', '\\'));
        var safeFileName = Path.GetFileName(fileName);
        if (string.IsNullOrWhiteSpace(safeFolder) || string.IsNullOrWhiteSpace(safeFileName))
            throw new ArgumentException("Tên thư mục hoặc tên tệp không hợp lệ.");

        var uploadsRoot = GetUploadsRoot();
        var uploadFolder = Path.GetFullPath(Path.Combine(uploadsRoot, safeFolder));
        if (!uploadFolder.StartsWith(uploadsRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Đường dẫn lưu trữ không hợp lệ.");

        Directory.CreateDirectory(uploadFolder);

        var filePath = Path.GetFullPath(Path.Combine(uploadFolder, safeFileName));
        if (!filePath.StartsWith(uploadFolder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Tên tệp không hợp lệ.");

        await using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await content.CopyToAsync(stream, cancellationToken);
        }

        return $"/uploads/{safeFolder}/{safeFileName}";
    }

    public string GetPhysicalPath(string relativePath)
    {
        var webRoot = Path.GetFullPath(string.IsNullOrEmpty(_env.WebRootPath)
            ? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot")
            : _env.WebRootPath);

        var cleanRel = (relativePath ?? string.Empty).TrimStart('/', '\\').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(webRoot, cleanRel));
        if (!fullPath.StartsWith(webRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Đường dẫn tệp không hợp lệ.");

        return fullPath;
    }

    public bool Exists(string relativePath)
    {
        return File.Exists(GetPhysicalPath(relativePath));
    }

    public Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
            return Task.CompletedTask;

        try
        {
            var fullPath = GetPhysicalPath(relativePath);
            var uploadsRoot = GetUploadsRoot();
            if (fullPath.StartsWith(uploadsRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }
        catch
        {
            // Bỏ qua lỗi xóa tệp để không làm hỏng nghiệp vụ chính
        }

        return Task.CompletedTask;
    }
}


namespace TroSinhVien.Application.Common.Interfaces;

/// <summary>Lưu tệp tải lên; trả về đường dẫn tương đối công khai (ví dụ /uploads/avatars/abc.png).</summary>
public interface IFileStorageService
{
    Task<string> SaveAsync(Stream content, string folder, string fileName, CancellationToken cancellationToken = default);
    Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default);
    string GetPhysicalPath(string relativePath);
    bool Exists(string relativePath);
}



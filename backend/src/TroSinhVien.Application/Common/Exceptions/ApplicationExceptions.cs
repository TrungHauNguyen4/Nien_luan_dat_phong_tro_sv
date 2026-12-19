namespace TroSinhVien.Application.Common.Exceptions;

/// <summary>Không tìm thấy tài nguyên (HTTP 404).</summary>
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}

/// <summary>Chưa đăng nhập / phiên không hợp lệ (HTTP 401).</summary>
public class UnauthorizedException : Exception
{
    public UnauthorizedException(string message = "Không tìm thấy phiên đăng nhập hợp lệ.") : base(message) { }
}

/// <summary>Không có quyền thực hiện thao tác (HTTP 403).</summary>
public class ForbiddenException : Exception
{
    public ForbiddenException(string message = "Bạn không có quyền thực hiện thao tác này.") : base(message) { }
}

/// <summary>Xung đột dữ liệu / vi phạm quy tắc nghiệp vụ (HTTP 409).</summary>
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}

/// <summary>Yêu cầu không hợp lệ về mặt nghiệp vụ (HTTP 400).</summary>
public class BadRequestException : Exception
{
    public BadRequestException(string message) : base(message) { }
}

/// <summary>Lỗi kết nối hoặc phản hồi từ dịch vụ bên ngoài như Blockchain Sepolia (HTTP 502).</summary>
public class BadGatewayException : Exception
{
    public BadGatewayException(string message) : base(message) { }
}

/// <summary>Dữ liệu đầu vào không hợp lệ từ FluentValidation (HTTP 400).</summary>
public class ValidationException : Exception
{
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public ValidationException(IReadOnlyDictionary<string, string[]> errors)
        : base("Dữ liệu đầu vào không hợp lệ.")
    {
        Errors = errors;
    }
}


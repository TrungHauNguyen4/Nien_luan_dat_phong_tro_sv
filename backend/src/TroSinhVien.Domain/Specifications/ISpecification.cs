using System.Linq.Expressions;

namespace TroSinhVien.Domain.Specifications;

/// <summary>
/// Đặc tả truy vấn (Specification pattern): gói điều kiện lọc, sắp xếp, include, phân trang; không phụ thuộc EF Core.
/// </summary>
public interface ISpecification<T>
{
    Expression<Func<T, bool>>? Criteria { get; }
    IReadOnlyList<OrderClause<T>> OrderClauses { get; }

    /// <summary>Sắp xếp tùy biến (ưu tiên hơn OrderClauses khi khác null).</summary>
    Func<IQueryable<T>, IOrderedQueryable<T>>? CustomOrder { get; }

    IReadOnlyList<Expression<Func<T, object>>> Includes { get; }

    /// <summary>Đường dẫn include dạng chuỗi, hỗ trợ lồng nhau, ví dụ "DanhSachTienIch.TienIch".</summary>
    IReadOnlyList<string> IncludePaths { get; }

    int? Skip { get; }
    int? Take { get; }

    /// <summary>true = entity được theo dõi (tracking) để cập nhật; mặc định false (chỉ đọc).</summary>
    bool Tracking { get; }

    /// <summary>true = tách truy vấn khi có nhiều collection include (tránh cartesian explosion).</summary>
    bool SplitQuery { get; }
}

/// <summary>Một mệnh đề sắp xếp (OrderBy / ThenBy).</summary>
public sealed record OrderClause<T>(Expression<Func<T, object?>> KeySelector, bool Descending);

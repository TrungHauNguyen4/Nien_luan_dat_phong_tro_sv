using Microsoft.EntityFrameworkCore;
using TroSinhVien.Domain.Specifications;

namespace TroSinhVien.Infrastructure.Persistence.Specifications;

/// <summary>Áp dụng ISpecification lên IQueryable của EF Core.</summary>
public static class SpecificationEvaluator
{
    public static IQueryable<T> Apply<T>(IQueryable<T> query, ISpecification<T> specification) where T : class
    {
        if (!specification.Tracking)
            query = query.AsNoTracking();

        if (specification.SplitQuery)
            query = query.AsSplitQuery();

        foreach (var include in specification.Includes)
            query = query.Include(include);

        foreach (var path in specification.IncludePaths)
            query = query.Include(path);

        if (specification.Criteria is not null)
            query = query.Where(specification.Criteria);

        if (specification.CustomOrder is not null)
        {
            query = specification.CustomOrder(query);
        }
        else
        {
            IOrderedQueryable<T>? ordered = null;
            foreach (var clause in specification.OrderClauses)
            {
                ordered = ordered is null
                    ? (clause.Descending ? query.OrderByDescending(clause.KeySelector) : query.OrderBy(clause.KeySelector))
                    : (clause.Descending ? ordered.ThenByDescending(clause.KeySelector) : ordered.ThenBy(clause.KeySelector));
            }
            query = ordered ?? query;
        }

        if (specification.Skip.HasValue) query = query.Skip(specification.Skip.Value);
        if (specification.Take.HasValue) query = query.Take(specification.Take.Value);

        return query;
    }

    /// <summary>Chỉ áp điều kiện lọc (dùng cho đếm tổng, bỏ qua include/sắp xếp/phân trang).</summary>
    public static IQueryable<T> ApplyCriteria<T>(IQueryable<T> query, ISpecification<T> specification) where T : class
    {
        query = query.AsNoTracking();
        return specification.Criteria is null ? query : query.Where(specification.Criteria);
    }
}

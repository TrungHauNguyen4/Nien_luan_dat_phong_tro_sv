using System.Linq.Expressions;

namespace TroSinhVien.Domain.Specifications;

public abstract class BaseSpecification<T> : ISpecification<T>
{
    private readonly List<OrderClause<T>> _orderClauses = new();
    private readonly List<Expression<Func<T, object>>> _includes = new();
    private readonly List<string> _includePaths = new();

    public Expression<Func<T, bool>>? Criteria { get; private set; }
    public IReadOnlyList<OrderClause<T>> OrderClauses => _orderClauses;
    public Func<IQueryable<T>, IOrderedQueryable<T>>? CustomOrder { get; private set; }
    public IReadOnlyList<Expression<Func<T, object>>> Includes => _includes;
    public IReadOnlyList<string> IncludePaths => _includePaths;
    public int? Skip { get; private set; }
    public int? Take { get; private set; }
    public bool Tracking { get; private set; }
    public bool SplitQuery { get; private set; }

    /// <summary>Thêm điều kiện lọc; gọi nhiều lần sẽ được ghép bằng AND.</summary>
    protected void Where(Expression<Func<T, bool>> criteria)
        => Criteria = Criteria is null ? criteria : And(Criteria, criteria);

    /// <summary>Thêm khóa sắp xếp tăng dần (khóa đầu tiên là OrderBy, các khóa sau là ThenBy).</summary>
    protected void OrderBy(Expression<Func<T, object?>> keySelector) =>
        _orderClauses.Add(new OrderClause<T>(keySelector, false));

    /// <summary>Thêm khóa sắp xếp giảm dần.</summary>
    protected void OrderByDescending(Expression<Func<T, object?>> keySelector) =>
        _orderClauses.Add(new OrderClause<T>(keySelector, true));

    /// <summary>Sắp xếp tùy biến bằng LINQ thuần (dùng khi khóa sắp xếp là biểu thức phức tạp/động).</summary>
    protected void OrderByCustom(Func<IQueryable<T>, IOrderedQueryable<T>> order) => CustomOrder = order;

    protected void Include(Expression<Func<T, object>> include) => _includes.Add(include);
    protected void Include(string path) => _includePaths.Add(path);

    protected void ApplyPaging(int skip, int take)
    {
        Skip = skip;
        Take = take;
    }

    protected void Limit(int take) => Take = take;

    /// <summary>Bật theo dõi thay đổi để entity trả về có thể được sửa và lưu.</summary>
    protected void EnableTracking() => Tracking = true;

    protected void EnableSplitQuery() => SplitQuery = true;

    private static Expression<Func<T, bool>> And(Expression<Func<T, bool>> left, Expression<Func<T, bool>> right)
    {
        var parameter = Expression.Parameter(typeof(T), "x");
        var l = new ReplaceParameterVisitor(left.Parameters[0], parameter).Visit(left.Body)!;
        var r = new ReplaceParameterVisitor(right.Parameters[0], parameter).Visit(right.Body)!;
        return Expression.Lambda<Func<T, bool>>(Expression.AndAlso(l, r), parameter);
    }

    private sealed class ReplaceParameterVisitor : ExpressionVisitor
    {
        private readonly ParameterExpression _from;
        private readonly ParameterExpression _to;

        public ReplaceParameterVisitor(ParameterExpression from, ParameterExpression to)
        {
            _from = from;
            _to = to;
        }

        protected override Expression VisitParameter(ParameterExpression node)
            => node == _from ? _to : base.VisitParameter(node);
    }
}

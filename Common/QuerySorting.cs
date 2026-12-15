using System.Linq.Expressions;

namespace MiniMES_API.Common;

public static class QuerySorting
{
    public static IOrderedQueryable<T> Apply<T>(
        IQueryable<T> query,
        string? sortField,
        string? sortDir,
        string tieBreakerField,
        string[] allowedSortFields,
        params (string Field, bool Descending)[] defaultSortFields)
    {
        var requestedField = allowedSortFields.FirstOrDefault(field =>
            string.Equals(field, sortField, StringComparison.OrdinalIgnoreCase));

        if (requestedField is null && !string.IsNullOrWhiteSpace(sortField))
        {
            var matchingFields = allowedSortFields
                .Where(field => field.EndsWith(sortField, StringComparison.OrdinalIgnoreCase))
                .Take(2)
                .ToArray();
            if (matchingFields.Length == 1)
            {
                requestedField = matchingFields[0];
            }
        }

        var descending = string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);
        var validDirection = string.IsNullOrWhiteSpace(sortDir) ||
                             string.Equals(sortDir, "asc", StringComparison.OrdinalIgnoreCase) ||
                             descending;

        if (requestedField is not null && validDirection)
        {
            var ordered = OrderByProperty(query, requestedField, descending, thenBy: false);
            return string.Equals(requestedField, tieBreakerField, StringComparison.OrdinalIgnoreCase)
                ? ordered
                : OrderByProperty(ordered, tieBreakerField, descending: false, thenBy: true);
        }

        IOrderedQueryable<T>? defaultOrdered = null;
        foreach (var (field, isDescending) in defaultSortFields)
        {
            defaultOrdered = OrderByProperty(
                defaultOrdered ?? query,
                field,
                isDescending,
                thenBy: defaultOrdered is not null);
        }

        return defaultOrdered ?? OrderByProperty(query, tieBreakerField, descending: false, thenBy: false);
    }

    private static IOrderedQueryable<T> OrderByProperty<T>(
        IQueryable<T> query,
        string propertyName,
        bool descending,
        bool thenBy)
    {
        var property = typeof(T).GetProperty(propertyName)
            ?? throw new InvalidOperationException($"Sort property '{propertyName}' was not found on {typeof(T).Name}.");
        var parameter = Expression.Parameter(typeof(T), "item");
        var selector = Expression.Lambda(Expression.Property(parameter, property), parameter);
        var methodName = (thenBy, descending) switch
        {
            (false, false) => nameof(Queryable.OrderBy),
            (false, true) => nameof(Queryable.OrderByDescending),
            (true, false) => nameof(Queryable.ThenBy),
            _ => nameof(Queryable.ThenByDescending)
        };
        var method = typeof(Queryable).GetMethods()
            .Single(candidate => candidate.Name == methodName &&
                                 candidate.IsGenericMethodDefinition &&
                                 candidate.GetParameters().Length == 2)
            .MakeGenericMethod(typeof(T), property.PropertyType);

        return (IOrderedQueryable<T>)method.Invoke(null, [query, selector])!;
    }
}


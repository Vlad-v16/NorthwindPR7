using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace NorthwindPR7.Services;

public class SqlQueryLog
{
    private readonly List<string> _queries = new();

    public IReadOnlyList<string> Queries => _queries;

    public void Add(string sql) => _queries.Add(sql);

    public void Clear() => _queries.Clear();
}

public class SqlCaptureInterceptor : DbCommandInterceptor
{
    private readonly SqlQueryLog _log;

    public SqlCaptureInterceptor(SqlQueryLog log)
    {
        _log = log;
    }

    private void Record(DbCommand command)
    {
        var parameters = command.Parameters
            .Cast<DbParameter>()
            .Select(p => $"{p.ParameterName}={p.Value ?? "NULL"}")
            .ToList();

        var entry = parameters.Count > 0
            ? $"-- Params: {string.Join(", ", parameters)}\n{command.CommandText.Trim()}"
            : command.CommandText.Trim();

        _log.Add(entry);
    }

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        Record(command);
        return base.ReaderExecuting(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        Record(command);
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> NonQueryExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
    {
        Record(command);
        return base.NonQueryExecuting(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Record(command);
        return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
    }

    public override InterceptionResult<object> ScalarExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<object> result)
    {
        Record(command);
        return base.ScalarExecuting(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<object> result,
        CancellationToken cancellationToken = default)
    {
        Record(command);
        return base.ScalarExecutingAsync(command, eventData, result, cancellationToken);
    }
}

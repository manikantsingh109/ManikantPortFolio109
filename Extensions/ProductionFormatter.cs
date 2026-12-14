using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Console;

namespace ManikantPortFolio.Extensions;

// Exception messages and EF's formatted state may contain SQL values, SMTP addresses or tokens.
public sealed class ProductionFormatter() : ConsoleFormatter("portfolio")
{
    public override void Write<TState>(in LogEntry<TState> entry, IExternalScopeProvider? scopes, TextWriter writer)
    {
        var error = entry.Exception;
        // Our log templates contain only fixed diagnostics and generated trace IDs.
        // For framework events keep the template, never its bound request or SQL fields.
        var message = entry.Category.StartsWith("ManikantPortFolio", StringComparison.Ordinal)
            ? entry.Formatter(entry.State, error)
            : (entry.State as IEnumerable<KeyValuePair<string, object?>>)
                ?.FirstOrDefault(pair => pair.Key == "{OriginalFormat}").Value as string
                ?? $"Event {entry.EventId}";
        writer.WriteLine($"{entry.LogLevel}: {entry.Category} {message}");
        if (error != null)
            WriteError(writer, error);
    }

    static void WriteError(TextWriter writer, Exception error)
    {
        writer.WriteLine($"{error.GetType().FullName} (0x{error.HResult:X8})");
        if (error is SqlException sql)
            foreach (SqlError detail in sql.Errors)
                writer.WriteLine($"SQL Server error {detail.Number}, state {detail.State}, line {detail.LineNumber}");
        if (error is ProfileUnavailableException)
            writer.WriteLine("Expected exactly one published profile. Check Items and the selected database.");
        if (error.StackTrace is { } stack)
            foreach (var frame in stack.Split('\n'))
            {
                var source = frame.IndexOf(" in ", StringComparison.Ordinal);
                writer.WriteLine(source < 0 ? frame.TrimEnd() : frame[..source]);
            }
        if (error is AggregateException group)
            foreach (var child in group.InnerExceptions)
                WriteError(writer, child);
        else if (error.InnerException != null)
            WriteError(writer, error.InnerException);
    }
}

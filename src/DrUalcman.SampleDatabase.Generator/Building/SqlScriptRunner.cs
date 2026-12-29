using AmbesaSql.Entities.Interfaces.SQL;
using AmbesaSql.Entities.Sql;

namespace DrUalcman.SampleDatabase.Generator.Building;

/// <summary>
/// Runs the scripts of the build and stops it at the first statement that fails or gives a warning: a copy is built without a single
/// <c>Warning:</c>, which is how it proves that everything in it works in its edition.
/// </summary>
public sealed class SqlScriptRunner(ISqlExecutor executor)
{
    public const string WARNING_MARK = "Warning:";
    private const int STATEMENT_LENGTH_SHOWN = 400;

    public async Task<IReadOnlyList<SqlStatementResult>> RunAsync(string script, string whatItDoes)
    {
        IReadOnlyList<SqlStatementResult> results = await executor.ExecuteAsync(script, null);
        SqlStatementResult? failedResult = results.FirstOrDefault(result => !result.Succeeded);
        if (failedResult is not null)
        {
            throw new GeneratorCheckException($"{whatItDoes}: statement {failedResult.Position} failed: {failedResult.Message}{Environment.NewLine}" +
                Shortened(failedResult.Statement));
        }
        SqlStatementResult? warnedResult = results.FirstOrDefault(result => result.Message.Contains(WARNING_MARK, StringComparison.Ordinal));
        if (warnedResult is not null)
        {
            throw new GeneratorCheckException($"{whatItDoes}: statement {warnedResult.Position} gave a warning: {warnedResult.Message}{Environment.NewLine}" +
                Shortened(warnedResult.Statement));
        }
        return results;
    }

    public async Task<string> QueryRowsJsonAsync(string script, string whatItDoes)
    {
        IReadOnlyList<SqlStatementResult> results = await RunAsync(script, whatItDoes);
        string rowsJson = results[^1].RowsJson ?? throw new GeneratorCheckException($"{whatItDoes}: the last statement gave no rows.");
        return rowsJson;
    }

    private static string Shortened(string statement) =>
        statement.Length <= STATEMENT_LENGTH_SHOWN ? statement : statement[..STATEMENT_LENGTH_SHOWN] + "...";
}

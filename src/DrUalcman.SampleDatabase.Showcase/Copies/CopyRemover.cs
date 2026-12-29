using AmbesaSql.Entities.Interfaces.SQL;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Copies;

public static class CopyRemover
{
    public static async Task<IReadOnlyList<StatementOutcome>> RemoveAsync(IAmbesaSqlDatabases databases, IEnumerable<RestoredDatabase> restoredDatabases)
    {
        List<StatementOutcome> outcomes = [];
        foreach (RestoredDatabase restoredDatabase in restoredDatabases)
        {
            outcomes.Add(await StatementRunner.RunShownAsync(databases, CopyStatements.Drop(restoredDatabase.Name)));
        }
        return outcomes;
    }
}

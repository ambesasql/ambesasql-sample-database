using DrUalcman.SampleDatabase.Generator.Options;

namespace DrUalcman.SampleDatabase.Generator.Schema;

/// <summary>
/// The scripts of a database for a stage: for each edition from Community up to the one being built, the script of each part the database
/// holds (sql/&lt;edition&gt;/&lt;part&gt;.sql before the data, sql/&lt;edition&gt;/&lt;part&gt;.Automation.sql after it), when that
/// edition has one. Each edition runs the scripts of the one before and then its own.
/// </summary>
public sealed class SchemaScriptCatalog(string sqlFolder)
{
    public IReadOnlyList<string> ScriptFilesFor(SampleEdition edition, SampleDatabasePlan databasePlan, SchemaScriptStage stage)
    {
        List<string> scriptFiles = new List<string>();
        string fileEnding = stage == SchemaScriptStage.Schema ? ".sql" : ".Automation.sql";
        foreach (SampleEdition includedEdition in Enum.GetValues<SampleEdition>())
        {
            if (includedEdition <= edition)
            {
                foreach (SchemaPart schemaPart in databasePlan.SchemaParts)
                {
                    string scriptFile = Path.Combine(sqlFolder, includedEdition.ToString().ToLowerInvariant(), schemaPart + fileEnding);
                    if (File.Exists(scriptFile))
                    {
                        scriptFiles.Add(scriptFile);
                    }
                }
            }
        }
        return scriptFiles;
    }
}
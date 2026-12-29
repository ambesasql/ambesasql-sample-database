namespace DrUalcman.SampleDatabase.Generator.Schema;

/// <summary>
/// When a script runs: the schema (&lt;part&gt;.sql) before the data, and the automation (&lt;part&gt;.Automation.sql: triggers that react to
/// new writes, materialized views, change tracking) after it, so that loading the history fires none of it.
/// </summary>
public enum SchemaScriptStage
{
    Schema,
    Automation
}
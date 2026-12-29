namespace DrUalcman.SampleDatabase.Generator.Building;

/// <summary>
/// Turns the jobs and the row expiry of every database of the build root on and off with <c>ALTER SYSTEM SET JOB_SCHEDULER</c>: they run only
/// while the automation is created and the first pass of each row expiry is waited for, never while the data is written nor while the copies are made,
/// and again once the copies are written.
/// </summary>
public sealed class JobSchedulerSwitch(SqlScriptRunner runner)
{
    public async Task TurnOffAsync()
    {
        await runner.RunAsync("ALTER SYSTEM SET JOB_SCHEDULER = OFF;", "Stop the jobs and the row expiry");
    }

    public async Task TurnOnAsync()
    {
        await runner.RunAsync("ALTER SYSTEM SET JOB_SCHEDULER = ON;", "Run the jobs and the row expiry");
    }
}

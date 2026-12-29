using System.Diagnostics;
using DrUalcman.SampleDatabase.Generator.Building;
using DrUalcman.SampleDatabase.Generator.Options;
using Microsoft.Extensions.DependencyInjection;

namespace DrUalcman.SampleDatabase.Generator;

public static class Program
{
    private const int EXIT_CODE_BUILT = 0;
    private const int EXIT_CODE_CHECK_FAILED = 1;
    private const int EXIT_CODE_WRONG_ARGUMENTS = 2;

    public static async Task<int> Main(string[] arguments)
    {
        int exitCode = EXIT_CODE_BUILT;
        try
        {
            GeneratorOptions options = GeneratorOptionsParser.Parse(arguments, Environment.CurrentDirectory);
            LicenseInstaller.Install(options.LicenseFile);
            Console.WriteLine($"Building AmbesaSQL® {options.Edition}, scale {options.Scale.ToString().ToLowerInvariant()}, in {options.BuildFolder}");
            Stopwatch buildTime = Stopwatch.StartNew();
            await using ServiceProvider engineServices = EngineHost.Start();
            IReadOnlyList<DatabaseBuildReport> reports = await new SampleDatabaseBuilder(engineServices, Console.Out).BuildAsync(options);
            foreach (DatabaseBuildReport report in reports)
            {
                Console.WriteLine($"{report.DatabaseName}: {report.RowCount} rows, {report.Measures.CountedTables} tables, {report.Measures.SizeBytes / 1024.0 / 1024.0:0.0} MB; schema {report.SchemaTime.TotalSeconds:0.0} s, data {report.DataTime.TotalSeconds:0.0} s, " +
                    $"copy {report.BackupTime.TotalSeconds:0.0} s; {report.BackupFile}");
            }
            Console.WriteLine($"Built in {buildTime.Elapsed:hh\\:mm\\:ss}.");
        }
        catch (GeneratorArgumentException argumentException)
        {
            Console.Error.WriteLine(argumentException.Message);
            Console.Error.WriteLine(GeneratorOptionsParser.USAGE);
            exitCode = EXIT_CODE_WRONG_ARGUMENTS;
        }
        catch (GeneratorCheckException checkException)
        {
            Console.Error.WriteLine(checkException.Message);
            exitCode = EXIT_CODE_CHECK_FAILED;
        }
        return exitCode;
    }
}

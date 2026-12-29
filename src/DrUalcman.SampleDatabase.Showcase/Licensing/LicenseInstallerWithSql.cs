using AmbesaSql.Entities.Interfaces.SQL;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Licensing;

public static class LicenseInstallerWithSql
{
    public const string INSTALL_LICENSE_SQL = "ALTER SYSTEM SET LICENSE = @license";

    public static Task<StatementOutcome> InstallAsync(IAmbesaSqlDatabases databases, string licenseFilePath)
    {
        string licenseText = LicenseFileText.Read(licenseFilePath);
        ShownStatement statement = new ShownStatement($"Install the license of {Path.GetFileName(licenseFilePath)}",
            $"-- @license: the text of {Path.GetFileName(licenseFilePath)}{Environment.NewLine}{INSTALL_LICENSE_SQL};");
        Task<StatementOutcome> installing = StatementRunner.RunAsync(databases, statement, INSTALL_LICENSE_SQL, new { license = licenseText });
        return installing;
    }

    public static bool IsALicenseStatement(string writtenStatement)
    {
        string[] words = writtenStatement.Split((char[]?)null, 5, StringSplitOptions.RemoveEmptyEntries);
        bool isALicenseStatement = words.Length >= 4
            && string.Join(' ', words.Take(4)).Equals(LICENSE_STATEMENT_BEGINNING, StringComparison.OrdinalIgnoreCase);
        return isALicenseStatement;
    }

    public static Task<StatementOutcome> InstallWrittenAsync(IAmbesaSqlDatabases databases, string licenseOrStatement)
    {
        string writtenText = licenseOrStatement.Trim();
        Task<StatementOutcome> installing;
        if (IsALicenseStatement(writtenText))
        {
            ShownStatement statement = new ShownStatement("Install the license of the statement written", writtenText);
            installing = StatementRunner.RunShownAsync(databases, statement);
        }
        else
        {
            ShownStatement statement = new ShownStatement("Install the license written",
                $"-- @license: the license written{Environment.NewLine}{INSTALL_LICENSE_SQL};");
            installing = StatementRunner.RunAsync(databases, statement, INSTALL_LICENSE_SQL, new { license = writtenText });
        }
        return installing;
    }

    public const string LICENSE_STATEMENT_BEGINNING = "ALTER SYSTEM SET LICENSE";
}

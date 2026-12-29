namespace DrUalcman.SampleDatabase.Generator.Options;

public static class GeneratorOptionsParser
{
    public const string USAGE =
        "Usage: DrUalcman.SampleDatabase.Generator --edition community|remanso|marea|pleamar [--license <file.ambesalic>] [--scale small|full] [--output <folder>]";

    public static GeneratorOptions Parse(IReadOnlyList<string> arguments, string currentFolder)
    {
        SampleEdition? edition = null;
        string? licenseFile = null;
        SampleScale scale = SampleScale.Full;
        string? outputFolder = null;
        int argumentIndex = 0;
        while (argumentIndex < arguments.Count)
        {
            string argumentName = arguments[argumentIndex].ToLowerInvariant();
            string argumentValue = ValueAfter(arguments, argumentIndex);
            if (argumentName == "--edition")
            {
                edition = ParseEnumeration<SampleEdition>(argumentName, argumentValue);
            }
            else if (argumentName == "--license")
            {
                licenseFile = Path.GetFullPath(argumentValue, currentFolder);
            }
            else if (argumentName == "--scale")
            {
                scale = ParseEnumeration<SampleScale>(argumentName, argumentValue);
            }
            else if (argumentName == "--output")
            {
                outputFolder = Path.GetFullPath(argumentValue, currentFolder);
            }
            else
            {
                throw new GeneratorArgumentException($"Unknown argument '{arguments[argumentIndex]}'.");
            }
            argumentIndex += 2;
        }
        if (edition is null)
        {
            throw new GeneratorArgumentException("--edition is required.");
        }
        if (licenseFile is not null && !File.Exists(licenseFile))
        {
            throw new GeneratorArgumentException($"The license file '{licenseFile}' does not exist.");
        }
        string repositoryFolder = RepositoryFolderLocator.FindFrom(AppContext.BaseDirectory)
            ?? RepositoryFolderLocator.FindFrom(currentFolder)
            ?? throw new GeneratorArgumentException($"No folder above '{currentFolder}' holds {RepositoryFolderLocator.SOLUTION_FILE_NAME}.");
        GeneratorOptions options = new GeneratorOptions(edition.Value, licenseFile, scale, repositoryFolder,
            outputFolder ?? Path.Combine(repositoryFolder, "artifacts"));
        return options;
    }

    private static string ValueAfter(IReadOnlyList<string> arguments, int argumentIndex)
    {
        if (argumentIndex + 1 >= arguments.Count)
        {
            throw new GeneratorArgumentException($"{arguments[argumentIndex]} needs a value.");
        }
        string argumentValue = arguments[argumentIndex + 1];
        return argumentValue;
    }

    private static TEnumeration ParseEnumeration<TEnumeration>(string argumentName, string argumentValue) where TEnumeration : struct, Enum
    {
        if (!Enum.TryParse(argumentValue, ignoreCase: true, out TEnumeration parsedValue) || int.TryParse(argumentValue, out int _))
        {
            throw new GeneratorArgumentException($"{argumentName} does not accept '{argumentValue}'.");
        }
        return parsedValue;
    }
}

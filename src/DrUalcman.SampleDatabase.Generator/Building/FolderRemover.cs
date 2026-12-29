namespace DrUalcman.SampleDatabase.Generator.Building;

/// <summary>
/// Removes the folder of an earlier build, whose files the engine left read-only. The antivirus may still be reading some of them, which
/// denies the removal for a moment, so it tries again for a few seconds before it gives up.
/// </summary>
public static class FolderRemover
{
    private const int MAXIMUM_ATTEMPTS = 20;
    private const int MILLISECONDS_BETWEEN_ATTEMPTS = 500;

    public static void RemoveIfExists(string folder)
    {
        int attempt = 1;
        bool removed = !Directory.Exists(folder);
        while (!removed)
        {
            try
            {
                foreach (string file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
                {
                    File.SetAttributes(file, FileAttributes.Normal);
                }
                Directory.Delete(folder, recursive: true);
                removed = true;
            }
            catch (Exception exception) when ((exception is UnauthorizedAccessException || exception is IOException) && attempt < MAXIMUM_ATTEMPTS)
            {
                attempt++;
                Thread.Sleep(MILLISECONDS_BETWEEN_ATTEMPTS);
            }
        }
    }
}

namespace DrUalcman.SampleDatabase.Showcase.Copies;

public static class ServerSidePath
{
    public static string Combine(string folderAsTheServerSeesIt, string fileName)
    {
        string folder = folderAsTheServerSeesIt.Trim();
        bool writtenTheUnixWay = folder.Contains('/') && !folder.Contains('\\');
        char separator = writtenTheUnixWay ? '/' : '\\';
        bool endsWithSeparator = folder.EndsWith('/') || folder.EndsWith('\\');
        string path = folder.Length == 0 ? fileName : endsWithSeparator ? folder + fileName : folder + separator + fileName;
        return path;
    }

    public static string FolderOf(string filePath)
    {
        string folder = Path.GetDirectoryName(filePath) ?? string.Empty;
        return folder;
    }
}

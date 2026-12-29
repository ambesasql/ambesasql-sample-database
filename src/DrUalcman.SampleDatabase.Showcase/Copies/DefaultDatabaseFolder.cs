namespace DrUalcman.SampleDatabase.Showcase.Copies;

public static class DefaultDatabaseFolder
{
    public const string FOLDER_NAME = "DrUalcman Sample Database";

    public static string Path => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), FOLDER_NAME);
}

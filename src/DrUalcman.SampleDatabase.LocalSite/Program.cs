using DrUalcman.SampleDatabase.LocalSite;
using DrUalcman.SampleDatabase.LocalSite.MarkdownPages;

const string LOCAL_ADDRESS = "https://localhost:7174";
const string WRITE_MARKDOWN = "markdown";

RepositoryFolders folders = RepositoryFolders.Find(AppContext.BaseDirectory);

if (args.Contains("shell"))
{
    new PageShell(folders.Site).WriteAll();
    Console.WriteLine("Every page has the header and the footer of the home page of its language, and every heading its anchor.");
}
else if (args is [WRITE_MARKDOWN, string publishedFolder])
{
    SiteMarkdown.WriteIn(publishedFolder);
    Console.WriteLine($"The pages of {publishedFolder} are written in Markdown too.");
}
else
{
    await using LocalSiteServer server = await LocalSiteServer.StartAsync(folders.Site, LOCAL_ADDRESS);
    Console.WriteLine($"The site is at {server.Address}. Press Ctrl+C to stop it.");
    await server.WaitUntilStoppedAsync();
}

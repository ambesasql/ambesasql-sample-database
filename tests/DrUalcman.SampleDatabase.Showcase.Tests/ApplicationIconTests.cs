using Avalonia.Headless;
using Avalonia.Platform;
using DrUalcman.SampleDatabase.Showcase.Dialogs;
using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.ViewModels;
using DrUalcman.SampleDatabase.Showcase.Views;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

public sealed class ApplicationIconTests
{
    private const string ICO_ASSET = "avares://DrUalcman.SampleDatabase.Showcase/Assets/Showcase.ico";
    private const string PNG_ASSET = "avares://DrUalcman.SampleDatabase.Showcase/Assets/Showcase.png";
    private static readonly int[] IconSizes = [16, 24, 32, 48, 64, 128, 256];

    [Fact]
    public async Task The_windows_carry_the_icon_and_the_program_has_it_as_ico_with_the_sizes_of_Windows_and_as_png()
    {
        HeadlessUnitTestSession session = HeadlessUnitTestSession.StartNew(typeof(HeadlessApplication));
        string seen;
        try
        {
            seen = await session.Dispatch(() =>
            {
                ProgramDialogs dialogs = new ProgramDialogs(new FakeFileChooser(), new FakeConfirmationAsker());
                MainWindow mainWindow = new MainWindow
                {
                    DataContext = new MainWindowViewModel(dialogs, _ => throw new InvalidOperationException("No engine in this test"))
                };
                ConfirmationWindow confirmationWindow = new ConfirmationWindow();
                bool windowsHaveTheIcon = mainWindow.Icon is not null && confirmationWindow.Icon is not null;
                bool icoExists = AssetLoader.Exists(new Uri(ICO_ASSET));
                bool pngExists = AssetLoader.Exists(new Uri(PNG_ASSET));
                string sizes = string.Join(",", IcoSizesOf(AssetLoader.Open(new Uri(ICO_ASSET))));
                mainWindow.Close();
                confirmationWindow.Close();
                return $"{windowsHaveTheIcon} {icoExists} {pngExists} {sizes}";
            }, CancellationToken.None);
        }
        finally
        {
            await Task.Run(session.Dispose);
        }

        Assert.Equal("True True True " + string.Join(",", IconSizes), seen);
    }

    private static List<int> IcoSizesOf(Stream icoStream)
    {
        using BinaryReader reader = new BinaryReader(icoStream);
        reader.ReadUInt16();
        reader.ReadUInt16();
        int imageCount = reader.ReadUInt16();
        List<int> sizes = [];
        for (int imageIndex = 0; imageIndex < imageCount; imageIndex++)
        {
            int width = reader.ReadByte();
            reader.ReadBytes(15);
            sizes.Add(width == 0 ? 256 : width);
        }
        return sizes;
    }
}

namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>
/// The photo of a product: a small bitmap (BMP, 96 x 64 pixels, about 18 KB) in the colour of the product, with a darker band across it.
/// Drawn by the generator, so no photo of anybody else is copied into the sample.
/// </summary>
public static class ProductPhotoPainter
{
    private const int WIDTH = 96;
    private const int HEIGHT = 64;
    private const int BYTES_PER_PIXEL = 3;
    private const int HEADER_SIZE = 54;

    private static readonly Dictionary<string, (byte Red, byte Green, byte Blue)> ColorValues = new Dictionary<string, (byte Red, byte Green, byte Blue)>
    {
        ["white"] = (240, 240, 236),
        ["yellow"] = (238, 200, 40),
        ["orange"] = (236, 128, 36),
        ["green"] = (52, 150, 72),
        ["blue"] = (30, 70, 160),
        ["brown"] = (120, 72, 40),
        ["black"] = (28, 28, 30),
        ["red"] = (190, 36, 40),
        ["grey"] = (128, 128, 132)
    };

    public static byte[] Paint(string color, int bandPosition)
    {
        int rowSize = WIDTH * BYTES_PER_PIXEL;
        int imageSize = rowSize * HEIGHT;
        byte[] bitmap = new byte[HEADER_SIZE + imageSize];
        bitmap[0] = (byte)'B';
        bitmap[1] = (byte)'M';
        BitConverter.GetBytes(bitmap.Length).CopyTo(bitmap, 2);
        BitConverter.GetBytes(HEADER_SIZE).CopyTo(bitmap, 10);
        BitConverter.GetBytes(40).CopyTo(bitmap, 14);
        BitConverter.GetBytes(WIDTH).CopyTo(bitmap, 18);
        BitConverter.GetBytes(HEIGHT).CopyTo(bitmap, 22);
        BitConverter.GetBytes((short)1).CopyTo(bitmap, 26);
        BitConverter.GetBytes((short)(BYTES_PER_PIXEL * 8)).CopyTo(bitmap, 28);
        BitConverter.GetBytes(imageSize).CopyTo(bitmap, 34);
        (byte Red, byte Green, byte Blue) background = ColorValues[color];
        int bandTop = 12 + bandPosition % 32;
        for (int row = 0; row < HEIGHT; row++)
        {
            bool inTheBand = row >= bandTop && row < bandTop + 10;
            for (int column = 0; column < WIDTH; column++)
            {
                int offset = HEADER_SIZE + row * rowSize + column * BYTES_PER_PIXEL;
                double shade = inTheBand ? 0.6 : 1.0 - (double)column / WIDTH * 0.15;
                bitmap[offset] = (byte)(background.Blue * shade);
                bitmap[offset + 1] = (byte)(background.Green * shade);
                bitmap[offset + 2] = (byte)(background.Red * shade);
            }
        }
        return bitmap;
    }
}

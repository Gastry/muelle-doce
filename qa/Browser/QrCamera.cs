using System.Text;
using StbImageSharp;
using ZXing;

namespace MuelleDoce.Acceptance;

// Reads actual screenshot pixels independently of Angular's QR encoder and camera library.
internal static class QrCamera
{
    public static ImageResult ReadScreenshot(byte[] png) =>
        ImageResult.FromMemory(png, ColorComponents.Grey);

    public static string Decode(ImageResult image)
    {
        var source = new RGBLuminanceSource(image.Data, image.Width, image.Height,
            RGBLuminanceSource.BitmapFormat.Gray8);
        var reader = new BarcodeReaderGeneric { AutoRotate = true };
        reader.Options.PossibleFormats = [BarcodeFormat.QR_CODE];
        reader.Options.TryHarder = true;
        var located = reader.Decode(source);
        if (located is not null) return located.Text;
        // The locator screenshot already crops a single, upright QR. Decode its
        // modules directly if the general-purpose finder cannot locate them.
        reader.Options.PureBarcode = true;
        return reader.Decode(source)?.Text
            ?? throw new InvalidDataException("La captura de la etiqueta visible no contiene un QR legible.");
    }

    // Chromium reads a Y4M video file as its virtual camera. Y is the luminance
    // plane; constant U and V keep the fixture grayscale. No OS camera is used.
    public static void WriteVideo(string path, ImageResult label)
    {
        const int width = 640, height = 480, side = 310;
        var frame = new byte[width * height * 3 / 2];
        Array.Fill(frame, (byte)235, 0, width * height);
        Array.Fill(frame, (byte)128, width * height, width * height / 2);
        for (int y = 0; y < side; y++)
        {
            for (int x = 0; x < side; x++)
            {
                int source = y * label.Height / side * label.Width + x * label.Width / side;
                int dest = ((height - side) / 2 + y) * width + (width - side) / 2 + x;
                frame[dest] = (byte)(16 + label.Data[source] * 219 / 255);
            }
        }

        using var video = File.Create(path);
        video.Write(Encoding.ASCII.GetBytes("YUV4MPEG2 W640 H480 F10:1 Ip A1:1 C420\n"));
        for (int i = 0; i < 4; i++)
        {
            video.Write("FRAME\n"u8);
            video.Write(frame);
        }
    }
}

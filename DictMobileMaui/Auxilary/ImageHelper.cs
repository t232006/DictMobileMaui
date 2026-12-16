using Microsoft.Maui.Graphics;
using SkiaSharp;
using System.Reflection;

public static class ImageHelper
{
    public static ImageSource Recolor(string imageFile, Color newColor)
    {
        string resourceName = $"DictMobile.Images.{imageFile}";

        using var stream = typeof(ImageHelper).Assembly
            .GetManifestResourceStream(resourceName)
            ?? throw new FileNotFoundException(resourceName);

        using var bitmap = SKBitmap.Decode(stream);

        var skColor = new SKColor(
            (byte)(newColor.Red * 255),
            (byte)(newColor.Green * 255),
            (byte)(newColor.Blue * 255),
            (byte)(newColor.Alpha * 255));

        using var surface = SKSurface.Create(
            new SKImageInfo(bitmap.Width, bitmap.Height));

        var canvas = surface.Canvas;
        canvas.Clear(SKColors.Transparent);

        using var paint = new SKPaint
        {
            ColorFilter = SKColorFilter.CreateBlendMode(
                skColor, SKBlendMode.SrcIn)
        };

        canvas.DrawBitmap(bitmap, 0, 0, paint);

        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);

        byte[] bytes = data.ToArray();

        return ImageSource.FromStream(() => new MemoryStream(bytes));
    }
}
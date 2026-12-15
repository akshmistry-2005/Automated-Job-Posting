using Platform.Application.Common.Interfaces;
using SkiaSharp;
using Svg.Skia;

namespace Platform.Infrastructure.LinkedIn;

public sealed class SvgImageRenderer : ISvgImageRenderer
{
    public byte[] RenderSvgToPng(string svgContent)
    {
        using var svg = new SKSvg();
        svg.FromSvg(svgContent);
        var picture = svg.Picture
            ?? throw new InvalidOperationException("SVG content did not produce a renderable picture.");

        var bounds = picture.CullRect;
        var width = bounds.Width > 0 ? (int)Math.Ceiling(bounds.Width) : 1200;
        var height = bounds.Height > 0 ? (int)Math.Ceiling(bounds.Height) : 627;

        using var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        canvas.DrawPicture(picture);
        canvas.Flush();

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 95);
        return data.ToArray();
    }
}

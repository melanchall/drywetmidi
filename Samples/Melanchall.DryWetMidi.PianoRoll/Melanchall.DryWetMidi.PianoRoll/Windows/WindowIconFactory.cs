using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace Melanchall.DryWetMidi.PianoRoll;

internal static class WindowIconFactory
{
    private const int IconSize = 64;

    /// <summary>
    /// Rasterizes a vector image resource (for example, a <see cref="DrawingImage"/>) into a window icon,
    /// so the same artwork can be shared between toolbar buttons and dialog title bars.
    /// </summary>
    public static WindowIcon? FromResource(string resourceKey)
    {
        if (Application.Current?.TryGetResource(resourceKey, null, out var resource) != true || resource is not IImage image)
            return null;

        var bitmap = new RenderTargetBitmap(new PixelSize(IconSize, IconSize));
        using (var context = bitmap.CreateDrawingContext())
            image.Draw(context, new Rect(image.Size), new Rect(0, 0, IconSize, IconSize));

        return new WindowIcon(bitmap);
    }
}

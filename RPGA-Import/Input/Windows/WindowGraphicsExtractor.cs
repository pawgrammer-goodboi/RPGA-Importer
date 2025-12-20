using RPGA_Import.Common;
using RPGA_Import.Processors;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace RPGA_Import.Input.Windows;

/// <summary>
/// Extracts and generates PNG files from RMMZ windowskin for use in RPGA.
///
/// RMMZ Windowskin Layout (192x192):
/// - (0,0)-(95,95): Background solid color (scaled to fill)
/// - (0,96)-(96,96): Background tiling pattern
/// - (96,0)-(96,96): Frame (9-slice with 24px corners)
/// - (96,96)-(48,48): Cursor (9-slice with 4px corners)
/// - (144,96)-(24,24): Pause sign (animated 2x2 grid)
/// - (96+48,96): Color palette area
///
/// RPGA 9-slice expects: image divided into 3x3 grid where corner = width/3.
/// So for 24px corners, we create a 72x72 image (24*3=72).
/// </summary>
public class WindowGraphicsExtractor
{
    private const int RmmzFrameX = 96;
    private const int RmmzFrameY = 0;
    private const int RmmzFrameSize = 96;
    private const int RmmzCornerSize = 24;

    private const int RmmzBgSolidX = 0;
    private const int RmmzBgSolidY = 0;
    private const int RmmzBgSolidSize = 95; // Note: 95 to avoid blurring edges

    private const int RmmzBgPatternX = 0;
    private const int RmmzBgPatternY = 96;
    private const int RmmzBgPatternSize = 96;

    private const int RmmzPauseX = 144;
    private const int RmmzPauseY = 96;
    private const int RmmzPauseSize = 24;

    private const int RpgaFrameSize = 72; // 24 * 3 for RPGA's 3x3 grid
    private const int BorderThickness = 5; // Window border is 5 pixels thick

    // Hardcoded darker color from RMMZ checkerboard pattern background
    // This is used as the solid fill inside the window frame
    private static readonly Rgba32 DarkBackgroundColor = new(32, 32, 64, 192);

    private readonly ILogger _logger;

    public WindowGraphicsExtractor(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Extracts window graphics from the RMMZ windowskin and saves them for RPGA.
    /// </summary>
    public WindowGraphicsResult ExtractWindowGraphics(
        string inputDirectory,
        string outputDirectory,
        TransformationState state)
    {
        var windowskinPath = Path.Combine(inputDirectory, "img", "system", "Window.png");

        if (!File.Exists(windowskinPath))
        {
            _logger.Log($"Windowskin not found at: {windowskinPath}");
            return WindowGraphicsResult.Empty;
        }

        _logger.Log($"Loading windowskin from: {windowskinPath}");

        using var windowskin = Image.Load<Rgba32>(windowskinPath);

        if (windowskin.Width < 192 || windowskin.Height < 192)
        {
            _logger.Log($"Windowskin is too small ({windowskin.Width}x{windowskin.Height}), expected at least 192x192");
            return WindowGraphicsResult.Empty;
        }

        var result = new WindowGraphicsResult();

        // Create output directory
        var systemOutputDir = Path.Combine(outputDirectory, "Content", "System", "RMMZ");
        Directory.CreateDirectory(systemOutputDir);

        // 1. Extract and convert frame to 72x72 for RPGA 9-slice
        // This creates a combined pane image with solid background inside the frame
        result.FrameImagePath = ExtractAndSaveCombinedPane(windowskin, systemOutputDir, state);

        // 2. Background is now integrated into the combined pane, but we keep the path for compatibility
        result.BackgroundImagePath = result.FrameImagePath;

        // 3. Extract pause indicator
        result.PauseImagePath = ExtractPauseIndicator(windowskin, systemOutputDir, state);

        // 4. Extract color palette (or use default)
        result.TextColorPalette = ExtractColorPalette(windowskin);

        _logger.Log($"Window graphics extracted successfully");

        return result;
    }

    /// <summary>
    /// Creates a combined pane image with solid background inside a 9-slice frame.
    /// RMMZ: 96x96 frame with 24px corners at (96,0)
    /// RPGA: 72x72 where each 24x24 cell maps to the 3x3 grid
    ///
    /// The background is filled inside the 5px border, so each pane only needs
    /// a single element (not separate border + background).
    /// </summary>
    private string ExtractAndSaveCombinedPane(Image<Rgba32> windowskin, string outputDir, TransformationState state)
    {
        using var pane = new Image<Rgba32>(RpgaFrameSize, RpgaFrameSize);

        // Start with transparent image
        for (int y = 0; y < RpgaFrameSize; y++)
        {
            for (int x = 0; x < RpgaFrameSize; x++)
            {
                pane[x, y] = new Rgba32(0, 0, 0, 0);
            }
        }

        // RMMZ frame layout (96x96 with 24px corners):
        // [TL 24x24] [Top 48x24] [TR 24x24]
        // [Left 24x48] [Center 48x48] [Right 24x48]
        // [BL 24x24] [Bottom 48x24] [BR 24x24]
        //
        // RPGA expects (72x72 with 24px cells):
        // [TL 24x24] [Top 24x24] [TR 24x24]
        // [Left 24x24] [Center 24x24] [Right 24x24]
        // [BL 24x24] [Bottom 24x24] [BR 24x24]

        // First, copy the frame border from windowskin

        // Top-left corner
        CopyRegion(windowskin, RmmzFrameX, RmmzFrameY, RmmzCornerSize, RmmzCornerSize,
                   pane, 0, 0);

        // Top edge (take center portion of RMMZ top edge)
        CopyRegion(windowskin, RmmzFrameX + 36, RmmzFrameY, RmmzCornerSize, RmmzCornerSize,
                   pane, 24, 0);

        // Top-right corner
        CopyRegion(windowskin, RmmzFrameX + 72, RmmzFrameY, RmmzCornerSize, RmmzCornerSize,
                   pane, 48, 0);

        // Left edge (take center portion of RMMZ left edge)
        CopyRegion(windowskin, RmmzFrameX, RmmzFrameY + 36, RmmzCornerSize, RmmzCornerSize,
                   pane, 0, 24);

        // Center (keep transparent for now, will fill with background)
        CopyRegion(windowskin, RmmzFrameX + 36, RmmzFrameY + 36, RmmzCornerSize, RmmzCornerSize,
                   pane, 24, 24);

        // Right edge
        CopyRegion(windowskin, RmmzFrameX + 72, RmmzFrameY + 36, RmmzCornerSize, RmmzCornerSize,
                   pane, 48, 24);

        // Bottom-left corner
        CopyRegion(windowskin, RmmzFrameX, RmmzFrameY + 72, RmmzCornerSize, RmmzCornerSize,
                   pane, 0, 48);

        // Bottom edge
        CopyRegion(windowskin, RmmzFrameX + 36, RmmzFrameY + 72, RmmzCornerSize, RmmzCornerSize,
                   pane, 24, 48);

        // Bottom-right corner
        CopyRegion(windowskin, RmmzFrameX + 72, RmmzFrameY + 72, RmmzCornerSize, RmmzCornerSize,
                   pane, 48, 48);

        // Now fill the interior (inside the 5px border) with solid background color
        // The interior region is from (BorderThickness, BorderThickness) to (Size - BorderThickness - 1, Size - BorderThickness - 1)
        FillInteriorWithBackground(pane, BorderThickness, DarkBackgroundColor);

        var path = Path.Combine(outputDir, "WindowPane.png");
        pane.SaveAsPng(path);
        state.TrackFile(path);

        _logger.Log($"  Combined pane created: {path}");
        return "System/RMMZ/WindowPane.png";
    }

    /// <summary>
    /// Fills the interior of the image (inside the border) with the background color,
    /// but only where pixels are currently transparent.
    /// </summary>
    private static void FillInteriorWithBackground(Image<Rgba32> image, int borderThickness, Rgba32 backgroundColor)
    {
        int size = image.Width;
        for (int y = borderThickness; y < size - borderThickness; y++)
        {
            for (int x = borderThickness; x < size - borderThickness; x++)
            {
                // Only fill if the current pixel is transparent (alpha < 128)
                // This preserves any frame graphics that extend into the interior
                if (image[x, y].A < 128)
                {
                    image[x, y] = backgroundColor;
                }
            }
        }
    }

    /// <summary>
    /// Extracts the pause indicator sprite.
    /// </summary>
    private string ExtractPauseIndicator(Image<Rgba32> windowskin, string outputDir, TransformationState state)
    {
        // Pause indicator is a 2x2 grid of 24x24 frames at (144,96)
        // Total size: 48x48
        using var pause = windowskin.Clone(ctx => ctx
            .Crop(new Rectangle(RmmzPauseX, RmmzPauseY, 48, 48)));

        var path = Path.Combine(outputDir, "WindowPause.png");
        pause.SaveAsPng(path);
        state.TrackFile(path);

        _logger.Log($"  Pause indicator extracted: {path}");
        return "System/RMMZ/WindowPause.png";
    }

    /// <summary>
    /// Extracts the color palette from windowskin.
    /// Colors are in an 8x4 grid in the lower-right area.
    /// Falls back to default palette if extraction fails.
    /// </summary>
    private string[] ExtractColorPalette(Image<Rgba32> windowskin)
    {
        // Color palette is at (96, 96+48) = (96, 144), 8x4 colors, each 6x6 pixels
        // We sample the center of each color cell
        try
        {
            var colors = new string[32];
            const int paletteX = 96;
            const int paletteY = 144;
            const int cellWidth = 12;
            const int cellHeight = 12;

            for (int row = 0; row < 4; row++)
            {
                for (int col = 0; col < 8; col++)
                {
                    int x = paletteX + col * cellWidth + cellWidth / 2;
                    int y = paletteY + row * cellHeight + cellHeight / 2;

                    if (x < windowskin.Width && y < windowskin.Height)
                    {
                        var pixel = windowskin[x, y];
                        colors[row * 8 + col] = $"#{pixel.R:X2}{pixel.G:X2}{pixel.B:X2}";
                    }
                    else
                    {
                        colors[row * 8 + col] = RmmzWindowConfig.TextColorPalette[row * 8 + col];
                    }
                }
            }

            _logger.Log($"  Color palette extracted from windowskin");
            return colors;
        }
        catch
        {
            _logger.Log($"  Using default color palette");
            return RmmzWindowConfig.TextColorPalette;
        }
    }

    /// <summary>
    /// Copies a region from source image to destination image.
    /// </summary>
    private static void CopyRegion(
        Image<Rgba32> source, int srcX, int srcY, int width, int height,
        Image<Rgba32> dest, int destX, int destY)
    {
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int sx = srcX + x;
                int sy = srcY + y;
                int dx = destX + x;
                int dy = destY + y;

                if (sx < source.Width && sy < source.Height &&
                    dx < dest.Width && dy < dest.Height)
                {
                    dest[dx, dy] = source[sx, sy];
                }
            }
        }
    }

    /// <summary>
    /// Copies a region from source image to destination image with alpha blending.
    /// Source pixels are blended over destination based on their alpha values.
    /// </summary>
    private static void CopyRegionWithAlpha(
        Image<Rgba32> source, int srcX, int srcY, int width, int height,
        Image<Rgba32> dest, int destX, int destY)
    {
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int sx = srcX + x;
                int sy = srcY + y;
                int dx = destX + x;
                int dy = destY + y;

                if (sx < source.Width && sy < source.Height &&
                    dx < dest.Width && dy < dest.Height)
                {
                    var srcPixel = source[sx, sy];
                    var dstPixel = dest[dx, dy];

                    // Alpha blending: blend source over destination
                    float srcAlpha = srcPixel.A / 255f;
                    float dstAlpha = dstPixel.A / 255f;
                    float outAlpha = srcAlpha + dstAlpha * (1 - srcAlpha);

                    if (outAlpha > 0)
                    {
                        byte r = (byte)((srcPixel.R * srcAlpha + dstPixel.R * dstAlpha * (1 - srcAlpha)) / outAlpha);
                        byte g = (byte)((srcPixel.G * srcAlpha + dstPixel.G * dstAlpha * (1 - srcAlpha)) / outAlpha);
                        byte b = (byte)((srcPixel.B * srcAlpha + dstPixel.B * dstAlpha * (1 - srcAlpha)) / outAlpha);
                        byte a = (byte)(outAlpha * 255);
                        dest[dx, dy] = new Rgba32(r, g, b, a);
                    }
                }
            }
        }
    }
}

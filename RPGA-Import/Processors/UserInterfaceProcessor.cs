using RPGA_Import.Common;
using RPGA_Import.Input;
using RPGA_Import.Input.Windows;
using RPGA_Import.Output.Windows;
using RPGA_Import.UniversalModels.Windows;

namespace RPGA_Import.Processors;

/// <summary>
/// Processes RMMZ window/UI configurations and generates RPGA UserInterface objects.
/// Currently handles message windows; will expand to include menus in the future.
/// </summary>
public class UserInterfaceProcessor
{
    private readonly ILogger _logger;
    private readonly WindowGraphicsExtractor _graphicsExtractor;
    private readonly TextCodeConverter _textCodeConverter;
    private readonly UserInterfaceReconstructor _reconstructor;

    public UserInterfaceProcessor(
        ILogger logger,
        WindowGraphicsExtractor graphicsExtractor,
        TextCodeConverter textCodeConverter,
        UserInterfaceReconstructor reconstructor)
    {
        _logger = logger;
        _graphicsExtractor = graphicsExtractor;
        _textCodeConverter = textCodeConverter;
        _reconstructor = reconstructor;
    }

    /// <summary>
    /// Processes user interfaces and generates RPGA UserInterface objects.
    /// </summary>
    /// <param name="context">Processing context</param>
    /// <param name="fontResults">Font processing results (for font family index lookup)</param>
    public UserInterfaceProcessingResult ProcessUserInterfaces(ProcessingContext context, FontProcessingResult? fontResults)
    {
        _logger.LogSection("USER INTERFACE PROCESSOR - Starting UI processing");

        try
        {
            var config = context.Config;
            var services = context.Services;

            // Step 1: Load system data for currency unit
            _logger.Log("Loading system data...");
            var systemData = RpgMakerSystemData.Load(config.InputDirectory);
            _logger.Log($"Currency unit: {systemData.CurrencyUnit}");

            // Step 2: Extract window graphics from windowskin
            _logger.Log("Extracting window graphics from windowskin...");
            services.Progress?.ReportProgress(0.2, "Extracting window graphics");

            var graphics = _graphicsExtractor.ExtractWindowGraphics(
                config.InputDirectory,
                config.OutputDirectory,
                services.State);

            if (graphics.IsEmpty)
            {
                _logger.Log("No windowskin found. Using default window configuration.");
                // Use defaults but continue processing
            }

            services.ThrowIfCancellationRequested();

            // Step 3: Build universal window models from hardcoded configs
            _logger.Log("Building universal window models...");
            services.Progress?.ReportProgress(0.5, "Building universal windows");

            // Get resolution from config
            float screenWidth = config.GameResolutionWidth;
            float screenHeight = config.GameResolutionHeight;
            _logger.Log($"Using game resolution: {screenWidth}x{screenHeight}");

            // Get main font index from font results
            int mainFontIndex = fontResults?.GetMainFontIndex() ?? 0;
            _logger.Log($"Using main font index: {mainFontIndex}");

            var universalWindows = BuildUniversalWindows(graphics, screenWidth, screenHeight, mainFontIndex);

            services.ThrowIfCancellationRequested();

            // Step 4: Generate RPGA UserInterface objects
            _logger.Log("Generating RPGA UserInterface objects...");
            services.Progress?.ReportProgress(0.8, "Generating UserInterfaces");

            var userInterfaces = universalWindows
                .Select(window => _reconstructor.CreateUserInterface(window))
                .ToList();

            // Step 5: Build result
            services.Progress?.ReportProgress(1.0, "UI processing complete");

            var result = new UserInterfaceProcessingResult
            {
                ReconstructedUserInterfaces = userInterfaces,
                UniversalWindows = universalWindows,
                Graphics = graphics,
                TextColorPalette = graphics.TextColorPalette,
                CurrencyUnit = systemData.CurrencyUnit
            };

            _logger.Log($"Generated {result.Count} UserInterface(s)");
            _logger.Log("USER INTERFACE PROCESSOR - Complete");
            _logger.LogSectionEnd();

            return result;
        }
        catch (OperationCanceledException)
        {
            _logger.Log("USER INTERFACE PROCESSOR - Cancelled");
            _logger.LogSectionEnd();
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError("Error during UI processing", ex);
            _logger.Log("USER INTERFACE PROCESSOR - Failed");
            _logger.LogSectionEnd();
            throw;
        }
    }

    /// <summary>
    /// Builds universal window models from hardcoded RMMZ configurations.
    /// </summary>
    /// <param name="graphics">Extracted window graphics</param>
    /// <param name="screenWidth">Target game resolution width</param>
    /// <param name="screenHeight">Target game resolution height</param>
    /// <param name="mainFontIndex">Index of the main font in the font families database</param>
    private List<UniversalWindow> BuildUniversalWindows(WindowGraphicsResult graphics, float screenWidth, float screenHeight, int mainFontIndex)
    {
        var windows = new List<UniversalWindow>();

        // Build Message window
        var messageWindow = BuildMessageWindow(graphics, screenWidth, screenHeight, mainFontIndex);
        windows.Add(messageWindow);

        return windows;
    }

    /// <summary>
    /// Builds the message window from hardcoded configuration.
    /// All positions are relative to the screen (0.0-1.0), calculated from pixel values.
    /// </summary>
    /// <param name="graphics">Extracted window graphics</param>
    /// <param name="screenWidth">Target game resolution width</param>
    /// <param name="screenHeight">Target game resolution height</param>
    /// <param name="mainFontIndex">Index of the main font in the font families database</param>
    private UniversalWindow BuildMessageWindow(WindowGraphicsResult graphics, float screenWidth, float screenHeight, int mainFontIndex)
    {
        var (tintR, tintG, tintB, tintA) = RmmzWindowConfig.DefaultWindowTint;
        var tintColor = new UniversalColor(tintR, tintG, tintB, tintA);

        // Combined pane image has both border and solid background
        var panePath = graphics.FrameImagePath ?? "System/RMMZ/WindowPane.png";

        const string windowName = "Message";

        // Message box dimensions (RMMZ defaults, scaled proportionally)
        float messageBoxWidth = screenWidth;  // Full width
        float messageBoxHeight = 180f; // 4 lines × 36px + padding
        float messageBoxX = 0f;
        float messageBoxY = screenHeight - messageBoxHeight; // Bottom of screen

        // Padding inside the message box
        const float padding = 12f;

        // Portrait area (inside message box, vertically centered)
        float portraitX = messageBoxX + padding;
        float portraitWidth = RmmzWindowConfig.FaceWidth;
        float portraitHeight = RmmzWindowConfig.FaceHeight;
        float portraitY = messageBoxY + (messageBoxHeight - portraitHeight) / 2f; // Vertically centered

        // Body text area (inside message box, to the right of portrait when present)
        float bodyX = messageBoxX + padding + portraitWidth + padding;
        float bodyY = messageBoxY + padding;
        float bodyWidth = messageBoxWidth - padding - portraitWidth - padding - padding - padding;
        float bodyHeight = messageBoxHeight - padding - padding;

        // Header text margin (for shrinkwrap to have room)
        // Uses RMMZ standard window padding
        float headerTextMargin = RmmzWindowConfig.WindowPadding;

        // Name box dimensions (appears above message box when shown)
        // Y position includes margin offset to prevent overlap with message pane
        float nameBoxWidth = 160f;
        float nameBoxHeight = 52f;
        float nameBoxX = messageBoxX; // Align with message border pane edge
        float nameBoxY = messageBoxY - nameBoxHeight - 4f - headerTextMargin; // Gap + margin offset

        var window = new UniversalWindow
        {
            Id = UniversalWindowElement.GenerateDeterministicGuid($"Window:{windowName}"),
            Name = windowName,
            Type = WindowType.Message,

            // Window bounds (for reference, not used directly)
            RelativeX = messageBoxX / screenWidth,
            RelativeY = messageBoxY / screenHeight,
            RelativeWidth = messageBoxWidth / screenWidth,
            RelativeHeight = messageBoxHeight / screenHeight,

            FrameImagePath = panePath,
            BackgroundImagePath = panePath,
            TintColor = tintColor,
            Opacity = 1.0f,
            BackgroundType = BackgroundType.Normal,

            Elements =
            [
                // === NAME BOX (Header) ===
                // Single combined pane with border + solid background
                new UniversalPane
                {
                    Id = UniversalWindowElement.GenerateDeterministicGuid($"{windowName}:Name Border"),
                    Name = "Name Border",
                    BackgroundImagePath = panePath,
                    RenderStrategy = BackgroundRenderStrategy.NineSlice,
                    ColorMask = tintColor,
                    RelativeX = nameBoxX / screenWidth,
                    RelativeY = nameBoxY / screenHeight,
                    RelativeWidth = nameBoxWidth / screenWidth,
                    RelativeHeight = nameBoxHeight / screenHeight,
                    IsVisible = true
                },

                // Header text (speaker name) - left-aligned with message pane for proper shrinkwrap
                new UniversalText
                {
                    Id = UniversalWindowElement.GenerateDeterministicGuid($"{windowName}:Header"),
                    Name = "Header",
                    Content = "",
                    Template = "",
                    Font = new UniversalFontSettings
                    {
                        FamilyIndex = mainFontIndex,
                        Size = RmmzWindowConfig.MainFontSize,
                        TextColor = UniversalColor.White,
                        OutlineColor = UniversalColor.Black,
                        UseShadow = true,
                        ShadowOffset = (1f, 1f),
                        IsBold = false
                    },
                    HAlign = HorizontalAlign.Center,
                    VAlign = VerticalAlign.Center,
                    WordWrap = false,
                    Margin = new ElementMargin { Left = headerTextMargin, Right = headerTextMargin, Top = 9f, Bottom = headerTextMargin },
                    RelativeX = messageBoxX / screenWidth,
                    RelativeY = (nameBoxY + headerTextMargin) / screenHeight,
                    RelativeWidth = (nameBoxWidth - headerTextMargin * 2) / screenWidth,
                    RelativeHeight = (nameBoxHeight - headerTextMargin * 2) / screenHeight,
                    IsVisible = true
                },

                // === MESSAGE BOX ===
                // Single combined pane with border + solid background
                new UniversalPane
                {
                    Id = UniversalWindowElement.GenerateDeterministicGuid($"{windowName}:Message Border"),
                    Name = "Message Border",
                    BackgroundImagePath = panePath,
                    RenderStrategy = BackgroundRenderStrategy.NineSlice,
                    ColorMask = tintColor,
                    RelativeX = messageBoxX / screenWidth,
                    RelativeY = messageBoxY / screenHeight,
                    RelativeWidth = messageBoxWidth / screenWidth,
                    RelativeHeight = messageBoxHeight / screenHeight,
                    IsVisible = true
                },

                // Body text (message content)
                new UniversalText
                {
                    Id = UniversalWindowElement.GenerateDeterministicGuid($"{windowName}:Body"),
                    Name = "Body",
                    Content = "",
                    Template = "",
                    Font = new UniversalFontSettings
                    {
                        FamilyIndex = mainFontIndex,
                        Size = RmmzWindowConfig.MainFontSize,
                        TextColor = UniversalColor.White,
                        OutlineColor = UniversalColor.Black,
                        UseShadow = true,
                        ShadowOffset = (1f, 1f),
                        IsBold = false
                    },
                    HAlign = HorizontalAlign.Left,
                    VAlign = VerticalAlign.Top,
                    WordWrap = true,
                    CharacterDelay = TimeSpan.Zero,
                    RelativeX = bodyX / screenWidth,
                    RelativeY = bodyY / screenHeight,
                    RelativeWidth = bodyWidth / screenWidth,
                    RelativeHeight = bodyHeight / screenHeight,
                    IsVisible = true
                },

                // Portrait image
                new UniversalImage
                {
                    Id = UniversalWindowElement.GenerateDeterministicGuid($"{windowName}:Portrait"),
                    Name = "Portrait",
                    ImagePath = null, // Set at runtime
                    SourceRegion = UniversalImage.CreateSourceRegion(0, 0, RmmzWindowConfig.FaceWidth, RmmzWindowConfig.FaceHeight),
                    PixelWidth = RmmzWindowConfig.FaceWidth,
                    PixelHeight = RmmzWindowConfig.FaceHeight,
                    Tint = UniversalColor.White,
                    HAlign = HorizontalAlign.Left,
                    VAlign = VerticalAlign.Top,
                    RelativeX = portraitX / screenWidth,
                    RelativeY = portraitY / screenHeight,
                    RelativeWidth = portraitWidth / screenWidth,
                    RelativeHeight = portraitHeight / screenHeight,
                    IsVisible = true
                }
            ]
        };

        return window;
    }
}

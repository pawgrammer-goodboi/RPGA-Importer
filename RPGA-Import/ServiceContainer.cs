using Microsoft.Extensions.DependencyInjection;
using RPGA_Import.Common;
using RPGA_Import.Database;
using RPGA_Import.Input;
using RPGA_Import.Input.Maps;
using RPGA_Import.Input.SheetProcessors;
using RPGA_Import.Input.Windows;
using RPGA_Import.Output;
using RPGA_Import.Output.Fonts;
using RPGA_Import.Output.Maps;
using RPGA_Import.Output.Windows;
using RPGA_Import.Processors;
using RPGA_Import.Processors.TilesetProcessing;

namespace RPGA_Import;

/// <summary>
/// Configures and provides the dependency injection container for the application.
///
/// The container uses scoped services where the scope is a single conversion operation.
/// Each operation gets its own logger, so services that depend on the logger are scoped.
/// </summary>
public static class ServiceContainer
{
    /// <summary>
    /// Creates a scoped service provider for a single conversion operation.
    /// All services within the scope share the same logger instance.
    /// </summary>
    /// <param name="logger">The logger to use for this operation</param>
    /// <returns>A disposable scope containing the service provider</returns>
    public static IServiceScope CreateScope(ILogger logger)
    {
        var services = new ServiceCollection();

        // Register the logger as a singleton within this scope
        services.AddSingleton(logger);

        // Register input layer services
        services.AddSingleton<SheetProcessorRegistry>();
        services.AddSingleton<RpgMakerUniversalExtractor>();
        services.AddSingleton<MapDataLoader>();
        services.AddSingleton<TilesetDataLoader>();

        // Register window input services
        services.AddSingleton<WindowGraphicsExtractor>();
        services.AddSingleton<TextCodeConverter>();

        // Register output layer services
        services.AddSingleton<OutputSlotMappingRegistry>();
        services.AddSingleton<TilesetReconstructor>();
        services.AddSingleton<TilesetResultBuilder>();
        services.AddSingleton<MapReconstructor>();

        // Register window output services
        services.AddSingleton<UserInterfaceReconstructor>();

        // Register font output services
        services.AddSingleton<FontReconstructor>();

        // Register database layer services
        services.AddSingleton<RpgaEditor>();
        services.AddSingleton<DatabaseEditor>();
        services.AddSingleton<ProjectEditor>();
        services.AddSingleton<CoresEditor>();

        // Register processors
        services.AddSingleton<TilesetProcessor>();
        services.AddSingleton<AudioProcessor>();
        services.AddSingleton<ParallaxProcessor>();
        services.AddSingleton<CharacterProcessor>();
        services.AddSingleton<PortraitProcessor>();
        services.AddSingleton<FontProcessor>();
        services.AddSingleton<UserInterfaceProcessor>();
        services.AddSingleton<MapProcessor>();
        services.AddSingleton<MasterProcessor>();

        var provider = services.BuildServiceProvider();
        return provider.CreateScope();
    }

    /// <summary>
    /// Gets a service from a scope.
    /// </summary>
    public static T GetService<T>(IServiceScope scope) where T : notnull
    {
        return scope.ServiceProvider.GetRequiredService<T>();
    }
}

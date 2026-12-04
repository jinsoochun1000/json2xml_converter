using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using MudBlazor.Services;
using TikiConverter.Core.Services;
using TikiConverter.Core.Services.Interfaces;
using TikiConverter.Services;
using TikiConverter.Services.Interfaces;

namespace TikiConverter;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        builder.Services.AddMauiBlazorWebView();
        builder.Services.AddMudServices();

        var dbPath = Path.Combine(FileSystem.AppDataDirectory, "tiki_converter.db3");
        builder.Services.AddSingleton<IConverterService, ConverterService>();
        builder.Services.AddSingleton<IHistoryRepository>(_ => new HistoryRepository(dbPath));
        builder.Services.AddSingleton<IFileService, FileService>();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}

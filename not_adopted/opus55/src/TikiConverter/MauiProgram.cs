using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Storage;
using Microsoft.Extensions.Logging;
using TikiConverter.Core.Data;
using TikiConverter.Core.Services;
using TikiConverter.Services;

namespace TikiConverter;

public static class MauiProgram
{
    public const string DatabaseFileName = "tiki_converter.db3";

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

        // ── 비즈니스 로직 ──
        builder.Services.AddSingleton<IConverterService, ConverterService>();

        // ── 데이터 영속성 (SQLite: 앱 데이터 폴더) ──
        builder.Services.AddSingleton<IHistoryRepository>(_ =>
            new SqliteHistoryRepository(Path.Combine(FileSystem.AppDataDirectory, DatabaseFileName)));

        // ── 플랫폼 I/O ──
        builder.Services.AddSingleton<IFileSaver>(FileSaver.Default);
        builder.Services.AddSingleton<IFileService, MauiFileService>();
        builder.Services.AddSingleton<IClipboardService, MauiClipboardService>();

        // ── UI 상태 ──
        builder.Services.AddSingleton<AppState>();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}

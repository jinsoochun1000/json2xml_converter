using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Storage;
using tiki_json2xml_converter.Data;
using tiki_json2xml_converter.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace tiki_json2xml_converter;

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

        // ---- 데이터 (SQLite: AppDataDirectory/tiki_json2xml.db)
        var dbPath = Path.Combine(FileSystem.AppDataDirectory, AppDbContext.DatabaseFileName);
		builder.Services.AddDbContextFactory<AppDbContext>(o => o.UseSqlite($"Data Source={dbPath}"));

		// ---- 상태가 없는 서비스: Singleton
		builder.Services.AddSingleton<IConverterService, ConverterService>();
		builder.Services.AddSingleton<IHistoryRepository, HistoryRepository>();
		builder.Services.AddSingleton<IFileSaver>(FileSaver.Default);
		builder.Services.AddSingleton<IFileService, FileService>();
		builder.Services.AddSingleton<IPreferences>(Preferences.Default);
		builder.Services.AddSingleton<ISettingsService, SettingsService>();

		// ---- UI 상태 서비스: Scoped (BlazorWebView 단위)
		builder.Services.AddScoped<ToastService>();
		builder.Services.AddScoped<DialogService>();
		builder.Services.AddScoped<EditorState>();

#if DEBUG
		builder.Services.AddBlazorWebViewDeveloperTools();
		builder.Logging.AddDebug();
#endif

		var app = builder.Build();

		// 앱 시작 시 DB 생성
		using (var db = app.Services.GetRequiredService<IDbContextFactory<AppDbContext>>().CreateDbContext())
			db.Database.EnsureCreated();

		return app;
	}
}

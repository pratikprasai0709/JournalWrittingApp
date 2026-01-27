using JournalApp.Services;
using Microsoft.Extensions.Logging;



namespace MyJournals
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                });

            builder.Services.AddMauiBlazorWebView();

#if DEBUG
    		builder.Services.AddBlazorWebViewDeveloperTools();
    		builder.Logging.AddDebug();
#endif
            builder.Services.AddSingleton<JournalDatabase>();
            builder.Services.AddSingleton<JournalThemeService>();
            builder.Services.AddSingleton<JournalSecurityService>();
            builder.Services.AddSingleton<JournalPdfService>();

            QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

            return builder.Build();
        }
    }
}

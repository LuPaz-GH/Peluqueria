using Microsoft.Extensions.Logging;
using Peluqueria_web.Shared.Services;
using Peluqueria_web.Services;

namespace Peluqueria_web;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts => { fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular"); });

        // Add device-specific services used by the Peluqueria_web.Shared project
        builder.Services.AddSingleton<IFormFactor, FormFactor>();

        // Conexión con la API de la peluquería.
        // En el emulador de Android, "localhost" de la compu es 10.0.2.2.
        var apiUrl = DeviceInfo.Platform == DevicePlatform.Android ? "http://10.0.2.2:5013/" : "http://localhost:5013/";
        builder.Services.AddSingleton<IAlmacenLocal, AlmacenLocalMaui>();
        builder.Services.AddScoped<SesionService>();
        builder.Services.AddScoped<CarritoService>();
        builder.Services.AddScoped(sp => new ApiClient(
            new HttpClient { BaseAddress = new Uri(apiUrl), Timeout = TimeSpan.FromSeconds(15) },
            sp.GetRequiredService<SesionService>()));

        builder.Services.AddMauiBlazorWebView();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
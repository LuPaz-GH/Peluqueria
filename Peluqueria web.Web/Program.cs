using Peluqueria_web.Web.Components;
using Peluqueria_web.Shared.Services;
using Peluqueria_web.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Add device-specific services used by the Peluqueria_web.Shared project
builder.Services.AddSingleton<IFormFactor, FormFactor>();

// Conexión con la API de la peluquería (proyecto Peluqueria web.Api).
// La dirección se cambia en appsettings.json -> "Api:Url".
builder.Services.AddScoped<IAlmacenLocal, AlmacenLocalWeb>();
builder.Services.AddScoped<SesionService>();
builder.Services.AddScoped<CarritoService>();
builder.Services.AddHttpClient<ApiClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Api:Url"] ?? "http://localhost:5013/");
    client.Timeout = TimeSpan.FromSeconds(15);
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(
        typeof(Peluqueria_web.Shared._Imports).Assembly);

app.Run();
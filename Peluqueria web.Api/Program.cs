using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Peluqueria_web.Api.Data;
using Peluqueria_web.Api.Models;
using Peluqueria_web.Api.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// ---------- Base de datos ----------
// En tu compu: SQLite (un archivo peluqueria.db).
// Publicada en internet: PostgreSQL, si ConnectionStrings:Peluqueria empieza con
// "postgres://", "postgresql://" o "Host=" (por ejemplo, la que da Neon).
// (Se limpian espacios, saltos de línea y comillas que a veces se cuelan al pegarla.)
var conexion = (builder.Configuration.GetConnectionString("Peluqueria") ?? "Data Source=peluqueria.db")
    .Trim().Trim('"', '\'').Trim();
var usarPostgres = ConexionBaseDatos.EsPostgres(conexion);
if (usarPostgres)
{
    // Las fechas se guardan tal cual, en hora de la peluquería (igual que con SQLite).
    AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
}
builder.Services.AddDbContext<PeluqueriaDbContext>(options =>
{
    if (usarPostgres) options.UseNpgsql(ConexionBaseDatos.ANpgsql(conexion));
    else options.UseSqlite(conexion);
});

// ---------- Login con token (JWT) ----------
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
    throw new InvalidOperationException("Falta configurar Jwt:Key (mínimo 32 caracteres) en appsettings.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            NameClaimType = "name",
            RoleClaimType = "role",
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.Configure<HorarioOptions>(builder.Configuration.GetSection("Horario"));
builder.Services.PostConfigure<HorarioOptions>(h =>
{
    h.DiasAbiertos = h.DiasAbiertos.Count == 0 ? [.. HorarioOptions.DiasPorDefecto] : h.DiasAbiertos.Distinct().ToList();
});
builder.Services.Configure<TiendaOptions>(builder.Configuration.GetSection("Tienda"));
builder.Services.AddSingleton<TiendaConfigService>();

// Pagos con tarjeta y billetera de Mercado Pago.
builder.Services.Configure<MercadoPagoOptions>(builder.Configuration.GetSection("MercadoPago"));
builder.Services.AddHttpClient<MercadoPagoService>((sp, client) =>
{
    client.BaseAddress = new Uri(sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<MercadoPagoOptions>>().Value.ApiUrl);
    client.Timeout = TimeSpan.FromSeconds(20);
});
builder.Services.AddScoped<PagosService>();

// Los estados (Reservado, Pagado...) viajan como texto en el JSON.
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));

// Documentación de la API, con botón para pegar el token.
builder.Services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
{
    document.Components ??= new OpenApiComponents();
    document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
    document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Pegá el token que devuelve /api/auth/login",
    };
    return Task.CompletedTask;
}));

var app = builder.Build();

// ---------- Crear la base de datos y el usuario admin la primera vez ----------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PeluqueriaDbContext>();
    db.Database.EnsureCreated();

    var adminEmail = app.Configuration["Admin:Email"];
    var adminPassword = app.Configuration["Admin:Password"];
    if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword)
        && !db.Usuarios.Any(u => u.Rol == Rol.Admin))
    {
        var admin = new Usuario { Nombre = "Administración", Email = adminEmail.ToLowerInvariant(), Rol = Rol.Admin };
        admin.PasswordHash = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Usuario>>().HashPassword(admin, adminPassword);
        db.Usuarios.Add(admin);
        db.SaveChanges();
    }
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(o => o
        .WithTitle("API Peluquería")
        .AddPreferredSecuritySchemes("Bearer"));
}
else
{
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
if (app.Environment.IsDevelopment())
    app.MapGet("/", () => Results.Redirect("/scalar")).ExcludeFromDescription();
else
    app.MapGet("/", () => Results.Text("API de la peluquería funcionando.")).ExcludeFromDescription();

app.Run();

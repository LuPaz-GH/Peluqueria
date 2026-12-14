using Npgsql;

namespace Peluqueria_web.Api.Data;

// Decide qué base de datos usar según el texto de conexión.
public static class ConexionBaseDatos
{
    public static bool EsPostgres(string conexion) =>
        conexion.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
        || conexion.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)
        || conexion.TrimStart().StartsWith("Host=", StringComparison.OrdinalIgnoreCase);

    // Neon, Render y Supabase dan la conexión como link: postgresql://usuario:clave@servidor/base?sslmode=require
    // Npgsql necesita el formato "Host=...;Username=...", así que se convierte.
    public static string ANpgsql(string conexion)
    {
        if (!conexion.Contains("://")) return conexion;

        var uri = new Uri(conexion);
        var datos = uri.UserInfo.Split(':', 2);
        var b = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.IsDefaultPort || uri.Port <= 0 ? 5432 : uri.Port,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(datos[0]),
            Password = datos.Length > 1 ? Uri.UnescapeDataString(datos[1]) : null,
            SslMode = SslMode.Require,
        };

        foreach (var parte in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = parte.Split('=', 2);
            var clave = Uri.UnescapeDataString(kv[0]).ToLowerInvariant();
            var valor = kv.Length > 1 ? Uri.UnescapeDataString(kv[1]) : "";
            if (clave == "sslmode" && Enum.TryParse<SslMode>(valor.Replace("-", ""), true, out var modo))
                b.SslMode = modo;
            // Otros parámetros (channel_binding, options...) no hacen falta para Npgsql.
        }

        return b.ConnectionString;
    }
}

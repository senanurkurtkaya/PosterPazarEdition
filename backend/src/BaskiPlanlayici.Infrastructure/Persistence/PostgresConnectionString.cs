using Npgsql;

namespace BaskiPlanlayici.Infrastructure.Persistence;

/// <summary>
/// Barındırma servislerinin verdiği <c>postgresql://kullanici:parola@host:port/veritabani?sslmode=require</c>
/// biçimindeki adresi Npgsql bağlantı dizesine çevirir. Zaten Npgsql biçimindeyse olduğu gibi döner.
/// </summary>
public static class PostgresConnectionString
{
    public static string Normalize(string value)
    {
        var trimmed = value.Trim();
        if (!trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        var uri = new Uri(trimmed);
        var userInfo = uri.UserInfo.Split(':', 2);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.IsDefaultPort || uri.Port <= 0 ? 5432 : uri.Port,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : null,
        };

        var query = uri.Query.TrimStart('?')
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Split('=', 2))
            .ToDictionary(p => p[0].ToLowerInvariant(), p => p.Length > 1 ? Uri.UnescapeDataString(p[1]) : "");

        var isLocal = uri.Host is "localhost" or "127.0.0.1";
        builder.SslMode = query.GetValueOrDefault("sslmode")?.ToLowerInvariant() switch
        {
            "disable" => SslMode.Disable,
            "allow" => SslMode.Allow,
            "prefer" => SslMode.Prefer,
            "verify-ca" => SslMode.VerifyCA,
            "verify-full" => SslMode.VerifyFull,
            "require" => SslMode.Require,
            _ => isLocal ? SslMode.Prefer : SslMode.Require,
        };

        return builder.ConnectionString;
    }
}

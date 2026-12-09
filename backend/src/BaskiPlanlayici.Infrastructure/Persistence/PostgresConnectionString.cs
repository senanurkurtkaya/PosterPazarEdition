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
        var trimmed = Clean(value);
        if (!trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                return new NpgsqlConnectionStringBuilder(trimmed).ConnectionString;
            }
            catch (ArgumentException)
            {
                // Değerin kendisi parola içerdiği için mesaja eklenmez.
                throw new InvalidOperationException(
                    "Veritabanı bağlantı adresi okunamadı. DATABASE_URL değeri postgresql:// ile başlamalı; " +
                    "başında 'DATABASE_URL=' yazısı veya tırnak olmamalı.");
            }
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

    /// <summary>
    /// .env satırından kopyalanırken gelen yaygın fazlalıkları temizler:
    /// baştaki/sondaki boşluklar, "DATABASE_URL=" öneki ve çevreleyen tırnaklar.
    /// </summary>
    private static string Clean(string value)
    {
        var s = value.Trim();
        var eq = s.IndexOf('=');
        if (eq > 0 && s[..eq].Trim().Equals("DATABASE_URL", StringComparison.OrdinalIgnoreCase))
        {
            s = s[(eq + 1)..].Trim();
        }

        if (s.Length >= 2 && (s[0] == '"' || s[0] == '\'') && s[^1] == s[0])
        {
            s = s[1..^1].Trim();
        }

        return s;
    }
}

using BaskiPlanlayici.Infrastructure.Persistence;
using Npgsql;

namespace BaskiPlanlayici.Tests;

public class ConnectionStringTests
{
    [Fact]
    public void Converts_hosted_postgres_url_to_npgsql_format_with_ssl()
    {
        var result = new NpgsqlConnectionStringBuilder(PostgresConnectionString.Normalize(
            "postgresql://kullanici:p%40ss@ep-ornek.eu-central-1.aws.neon.tech/baski?sslmode=require&channel_binding=require"));

        Assert.Equal("ep-ornek.eu-central-1.aws.neon.tech", result.Host);
        Assert.Equal(5432, result.Port);
        Assert.Equal("baski", result.Database);
        Assert.Equal("kullanici", result.Username);
        Assert.Equal("p@ss", result.Password);
        Assert.Equal(SslMode.Require, result.SslMode);
    }

    [Fact]
    public void Leaves_npgsql_connection_strings_unchanged()
    {
        const string value = "Host=localhost;Port=5440;Database=baski_planlayici;Username=baski;Password=baski_yerel";
        Assert.Equal(value, PostgresConnectionString.Normalize(value));
    }
}

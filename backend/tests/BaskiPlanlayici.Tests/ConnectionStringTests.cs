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

    [Theory]
    [InlineData("\"postgresql://u:p@db.example.com/baski?sslmode=require\"")]
    [InlineData("DATABASE_URL=\"postgresql://u:p@db.example.com/baski?sslmode=require\"")]
    [InlineData("  'postgresql://u:p@db.example.com/baski?sslmode=require'  ")]
    public void Accepts_values_pasted_with_quotes_or_env_prefix(string pasted)
    {
        var result = new NpgsqlConnectionStringBuilder(PostgresConnectionString.Normalize(pasted));
        Assert.Equal("db.example.com", result.Host);
        Assert.Equal("baski", result.Database);
        Assert.Equal("p", result.Password);
    }

    [Fact]
    public void Invalid_value_gives_turkish_message_without_leaking_it()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => PostgresConnectionString.Normalize("gizli-parola-123 bozuk"));
        Assert.Contains("postgresql://", ex.Message);
        Assert.DoesNotContain("gizli-parola-123", ex.Message);
    }

    [Fact]
    public void Leaves_npgsql_connection_strings_unchanged()
    {
        const string value = "Host=localhost;Port=5440;Database=baski_planlayici;Username=baski;Password=baski_yerel";
        Assert.Equal(value, PostgresConnectionString.Normalize(value));
    }
}

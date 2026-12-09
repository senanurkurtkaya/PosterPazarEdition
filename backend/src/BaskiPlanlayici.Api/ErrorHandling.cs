using System.Net.Sockets;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BaskiPlanlayici.Api;

/// <summary>Beklenmeyen hataları kullanıcıya Türkçe ve anlaşılır bir mesajla döndürür.</summary>
public static class ErrorHandling
{
    public static void UseTurkishErrors(this WebApplication app)
    {
        app.UseExceptionHandler(handler => handler.Run(async context =>
        {
            var error = context.Features.Get<IExceptionHandlerFeature>()?.Error;
            var isDatabase = IsDatabaseError(error);
            context.Response.StatusCode = isDatabase ? StatusCodes.Status503ServiceUnavailable : StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(new
            {
                message = isDatabase
                    ? "Veritabanına ulaşılamadı. PostgreSQL'in çalıştığından emin olun (docker compose up -d) ve tekrar deneyin."
                    : "Sunucuda beklenmeyen bir hata oluştu. Lütfen tekrar deneyin.",
            });
        }));
    }

    private static bool IsDatabaseError(Exception? error)
    {
        for (var e = error; e is not null; e = e.InnerException)
        {
            if (e is NpgsqlException or DbUpdateException or SocketException)
            {
                return true;
            }
        }

        return false;
    }
}

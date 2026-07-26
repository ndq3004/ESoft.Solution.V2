using Microsoft.Extensions.Logging;

namespace Esoft.Core.Api;

public static class OperationalLoggingExtensions
{
    public static ILoggingBuilder AddEsoftStructuredLogging(this ILoggingBuilder logging)
    {
        logging.ClearProviders();
        logging.AddJsonConsole(options =>
        {
            options.IncludeScopes = true;
            options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
            options.UseUtcTimestamp = true;
        });
        return logging;
    }
}

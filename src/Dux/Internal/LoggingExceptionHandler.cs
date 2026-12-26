using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Dux.Internal;

internal sealed partial class LoggingExceptionHandler(IServiceProvider services) : IDuxExceptionHandler
{
    private readonly ILogger? _logger = services.GetService<ILoggerFactory>()?.CreateLogger("Dux");

    public void Handle(Exception exception, IDuxAction action)
    {
        if (_logger is not null)
        {
            LogUnhandled(_logger, exception, action.GetType());
        }
        else
        {
            // Without logging this is the only way to not lose the exception altogether.
            Console.Error.WriteLine($"Unhandled exception while processing {action.GetType()}: {exception}");
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception while processing {ActionType}")]
    private static partial void LogUnhandled(ILogger logger, Exception exception, Type actionType);
}

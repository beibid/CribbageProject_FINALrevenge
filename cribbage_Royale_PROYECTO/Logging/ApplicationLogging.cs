using System;
using System.Diagnostics;
using System.IO;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Debugging;
using ILogger = Microsoft.Extensions.Logging.ILogger;

namespace cribbage_Royale_PROYECTO.Logging
{
    public static class ApplicationLogging
    {
        private const string ApplicationFolderName = "CribbageRoyale";
        private const string LogFolderName = "Logs";
        private const string ComponentFolderName = "Client";
        private const string LogFileName = "cribbage-royale-.log";
        private const int RetainedFileCount = 7;
        private const string OutputTemplate =
            "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {SourceContext} {Message:lj}{NewLine}{Exception}";
        private const string LogFolderCreationFailedMessage = "The log folder could not be created. {0}";

        private static ILoggerFactory _loggerFactory;

        public static void Initialize()
        {
            SelfLog.Enable(message => Debug.WriteLine(message));

            string logFolder = BuildLogFolderPath();
            CreateLogFolder(logFolder);

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .WriteTo.File(
                    Path.Combine(logFolder, LogFileName),
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: RetainedFileCount,
                    outputTemplate: OutputTemplate)
                .CreateLogger();

            _loggerFactory = LoggerFactory.Create(builder => builder.AddSerilog(Log.Logger));
        }

        public static ILogger CreateLogger<TCategory>()
        {
            if (_loggerFactory == null)
            {
                Initialize();
            }

            return _loggerFactory.CreateLogger<TCategory>();
        }

        public static void Shutdown()
        {
            Log.CloseAndFlush();
        }

        private static string BuildLogFolderPath()
        {
            string localApplicationData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(localApplicationData, ApplicationFolderName, LogFolderName, ComponentFolderName);
        }

        private static void CreateLogFolder(string logFolder)
        {
            try
            {
                Directory.CreateDirectory(logFolder);
            }
            catch (IOException ioException)
            {
                SelfLog.WriteLine(LogFolderCreationFailedMessage, ioException.Message);
            }
            catch (UnauthorizedAccessException unauthorizedAccessException)
            {
                SelfLog.WriteLine(LogFolderCreationFailedMessage, unauthorizedAccessException.Message);
            }
        }
    }
}

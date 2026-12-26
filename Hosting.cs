using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.EventLog;
using Microsoft.Win32;
using System.Reflection;

namespace belowaverage.Hosting;

internal static class Entrypoint
{
    internal static List<Type> Services = [];
    internal static Assembly Self = Assembly.GetExecutingAssembly();
    internal static AssemblyName Name = Self.GetName();
    internal static string Title = Self.GetCustomAttribute<AssemblyTitleAttribute>()!.Title;
    private static void Main()
    {
        HostApplicationBuilder appBuilder = Host.CreateApplicationBuilder();
        appBuilder.Services.AddWindowsService((opt) => {
            opt.ServiceName = Title;
        });
        appBuilder.Logging.SetMinimumLevel(LogLevel.Trace);
        appBuilder.Logging.AddSimpleConsole((sc) => {
            sc.SingleLine = true;
            sc.TimestampFormat = "MM/dd/yyyy: hh:mm:ss: ";
        });
        if (OperatingSystem.IsWindows())
        {
            appBuilder.Logging.AddFilter<EventLogLoggerProvider>((level) => true);
            appBuilder.Logging.AddEventLog();
        }
        appBuilder.Services.AddSingleton<Helper>();
        appBuilder.Services.AddHostedService<Info>();
        foreach (Type type in Self.GetTypes())
        {
            if (type.BaseType != typeof(BackgroundService)) continue;
            if (type.Namespace != "belowaverage.Service") continue;
            Services.Add(type);
            appBuilder.Services.AddSingleton(typeof(IHostedService), type);
        }
        IHost app = appBuilder.Build();
        app.Run();
    }
}

internal class Helper(ILogger<Helper> Logger)
{
    internal string GetConfigOption(string Key)
    {
        string? env;
        env = Environment.GetEnvironmentVariable(Key);
        if (env != null) return env;
        if (OperatingSystem.IsWindows()) env = (string?)(Registry.LocalMachine.OpenSubKey(@$"SOFTWARE\{Entrypoint.Name.Name}\{Entrypoint.Title}")?.GetValue(Key));
        if (env != null) return env;
        Logger.LogCritical("Config option not set: {Key}.", Key);
        Environment.Exit(0);
        return string.Empty;
    }
}

internal class Info(ILogger<Info> Logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        Logger.LogInformation("Service Host Name: {Name}.", Entrypoint.Name.Name);
        Logger.LogInformation("Service Host Title: {Title}.", Entrypoint.Title);
        Logger.LogInformation("Service Host Version: {Version}.", Entrypoint.Name.Version);
        foreach (Type type in Entrypoint.Services)
        {
            Logger.LogInformation("Included Service: {Name}.", type.Name);
        }
    }
}
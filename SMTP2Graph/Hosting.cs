using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.EventLog;
using System.Reflection;

namespace belowaverage.Hosting;

public static class Entrypoint
{
    public static void Main()
    {
        Assembly self = Assembly.GetExecutingAssembly();
        HostApplicationBuilder appBuilder = Host.CreateApplicationBuilder();
        appBuilder.Services.AddWindowsService((opt) => {
            opt.ServiceName = self.GetName().Name;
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
        appBuilder.Services.AddHostedService<Info>();
        foreach (Type type in self.GetTypes())
        {
            if (type.BaseType != typeof(BackgroundService)) continue;
            if (type.Namespace != "belowaverage.Service") continue;
            appBuilder.Services.AddSingleton(typeof(IHostedService), type);
        }
        IHost host = appBuilder.Build();
        host.Run();
    }
}

public class Info(ILogger<Info> Logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        Assembly self = Assembly.GetExecutingAssembly();
        Logger.LogInformation($"Service Host Name: {self.GetName().Name}.");
        Logger.LogInformation($"Service Host Version: {self.GetCustomAttribute<AssemblyFileVersionAttribute>().Version}.");
    }
}
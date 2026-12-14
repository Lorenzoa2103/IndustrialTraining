using System;
using Fase3_Es3_5_WorkerService;
using Serilog;


// 1. Configurazione del Logger Serilog (Scrive log su file rotanti giornalieri nella cartella C:\FactoryLogs)
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .WriteTo.File("C:\\FactoryLogs\\mes_service_log_.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    Log.Information("Avvio del Worker Service MES in corso...");

    IHost host = Host.CreateDefaultBuilder(args)
        // 2. Abilita il supporto nativo per l'esecuzione come Servizio Windows
        .UseWindowsService()
        // 3. Sostituisce il logger di default con Serilog
        .UseSerilog()
        .ConfigureServices((hostContext, services) =>
        {
            // Registrazione del servizio in background nel contenitore Dependency Injection di .NET
            services.AddHostedService<Worker>();
        })
        .Build();

    await host.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Il servizio e' terminato in modo inatteso.");
}
finally
{
    Log.CloseAndFlush();
}
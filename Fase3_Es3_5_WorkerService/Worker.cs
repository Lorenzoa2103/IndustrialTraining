using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Fase3_Es3_5_WorkerService
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private int _cicloPollingCount = 0;

        public Worker(ILogger<Worker> logger)
        {
            _logger = logger;
        }

        // Metodo eseguito all'avvio del servizio Windows
        public override async Task StartAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Servizio Worker MES avviato ufficialmente alle: {time}", DateTimeOffset.Now);
            await base.StartAsync(cancellationToken);
        }

        // Il ciclo principale che gira ininterrottamente in background (24/7)
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                _cicloPollingCount++;
                _logger.LogInformation("Esecuzione ciclo di polling PLC #{count} - {time}", _cicloPollingCount, DateTimeOffset.Now);

                try
                {
                    // SIMULAZIONE LOGICA DI FABBRICA:
                    // 1. Interrogazione registri Modbus (es. Pressa e Forno)
                    // 2. Controllo variazioni di stato o allarmi
                    // 3. Salvataggio record su SQL Server tramite ADO.NET/Dapper

                    // Simuliamo un'operazione di polling della durata di 2 secondi
                    await Task.Delay(2000, stoppingToken);

                    // Esempio di log simulato di salvataggio avvenuto
                    if (_cicloPollingCount % 5 == 0)
                    {
                        _logger.LogWarning("RILEVATO ALLARME SIMULATO: Pressa 01 - Temperatura oltre soglia!");
                    }
                }
                catch (OperationCanceledException)
                {
                    // Gestione pulita della richiesta di arresto del servizio
                    _logger.LogInformation("Ricevuto segnale di stop per il Worker Service.");
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Errore critico durante il ciclo di polling in background.");
                }
            }
        }

        // Metodo eseguito allo spegnimento del servizio Windows
        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Servizio Worker MES arrestato correttamente alle: {time}", DateTimeOffset.Now);
            await base.StopAsync(cancellationToken);
        }
    }
}

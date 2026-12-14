

// Task e Task.WhenAll:
//Un Task rappresenta "un'operazione in corso che finirà nel futuro" (un Task<int> promette di restituire un int).
//Se devi interrogare 5 macchine e ciascuna impiega 1 secondo: farle una dopo l'altra richiede 5 secondi; lanciarle tutte insieme e
//aspettarle con await Task.WhenAll(listaTask) richiede solo 1 secondo!

// CancellationTokenSource e CancellationToken:
//Come fermi in modo educato 5 operazioni asincrone quando l'operatore preme Ctrl+C o spegne il Servizio Windows?
//Non "uccidi" brutalmente i thread (rischieresti di lasciare una transazione a metà).
//Passi a ogni task un CancellationToken (un gettone di cancellazione): quando chiami cts.Cancel(),
//ogni ciclo controlla il gettone, finisce pulitamente il salvataggio in corso ed esce.

// Thread-Safety, Race Condition, lock, ConcurrentQueue e Channel<T>:
// Race Condition: Se 5 thread aggiungono elementi alla stessa normale List<T> nello stesso identico microsecondo,
//si pestano i piedi a vicenda e la lista si corrompe o va in crash.
// lock (oggettoChiave): Funziona come la chiave del bagno: un solo thread alla volta può entrare nella sezione critica;
//gli altri aspettano in fila. Funziona ma può rallentare se usato troppo.
// ConcurrentQueue<T>: Una coda già costruita da Microsoft per essere usata da più thread contemporaneamente senza dover scrivere lock a mano.
// Channel<T> (Pattern Producer-Consumer): È un vero e proprio "nastro trasportatore asincrono" in memoria. I 5 task che leggono i PLC (Producer) buttano i pacchetti sul nastro; un altro task dedicato (Consumer) li raccoglie con calma e li salva su SQL Server. Perfetto per reggere picchi di traffico!


using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace Fase1_Es1_5_AsyncAndConcurrency
{

    // Struttura dati per il telecontrollo
    public record TelemetriaMacchina(string MacchinaId, double Temperatura, int PezziProdotti, DateTime Timestamp);

    class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("=== ESERCIZIO 1.5: ASYNC/AWAIT & CONCORRENZA INDUSTRIAL ==\n");

            // 1. Configurazione del Channel (Producer-Consumer thread-safe moderno)
            var canaleDati = Channel.CreateUnbounded<TelemetriaMacchina>();

            // 2. Token di cancellazione per simulare lo stop dell'impianto (es. pressione tasto o chiusura app)
            using var cts = new CancellationTokenSource();

            // Avviamo un task in background che simula il salvataggio continuo dei dati ricevuti dal channel
            var taskConsumatore = AvviaConsumatoreAsync(canaleDati.Reader, cts.Token);

            // 3. Simulazione polling asincrono di 5 macchine in parallelo con Task.WhenAll
            Console.WriteLine("Avvio polling asincrono parallelo su 5 macchine industriali...");
            Console.WriteLine("(Premi un tasto qualsiasi per interrompere la simulazione)\n");

            var taskMacchine = new List<Task>
            {
                EseguiPollingMacchinaAsync("PRESSA_01", canaleDati.Writer, cts.Token),
                EseguiPollingMacchinaAsync("FORNO_01", canaleDati.Writer, cts.Token),
                EseguiPollingMacchinaAsync("ROBOT_01", canaleDati.Writer, cts.Token),
                EseguiPollingMacchinaAsync("CNC_01", canaleDati.Writer, cts.Token),
                EseguiPollingMacchinaAsync("NASTRO_01", canaleDati.Writer, cts.Token)
            };

            // Attendiamo che l'utente prema un tasto per fermare tutto
            var taskTasto = Task.Run(() => Console.ReadKey());

            // Facciamo girare la simulazione finché l'utente non preme un tasto
            await Task.WhenAny(taskTasto);

            Console.WriteLine("\n[Sistema] Segnale di arresto ricevuto. Chiusura linee in corso...");
            cts.Cancel(); // Invia il segnale di stop a tutti i task asincroni

            // Attendiamo il completamento pulito delle macchine
            try
            {
                await Task.WhenAll(taskMacchine);
            }
            catch (OperationCanceledException)
            {
                // Gestione pulita dell'annullamento
            }

            // Chiudiamo il canale di scrittura e attendiamo che il consumatore svuoti la coda
            canaleDati.Writer.Complete();
            await taskConsumatore;

            Console.WriteLine("\nTutte le macchine sono state fermate in sicurezza. Fine programma.");
        }

        // Metodo asincrono che simula il ciclo di vita e interrogazione di una singola macchina
        private static async Task EseguiPollingMacchinaAsync(string macchinaId, ChannelWriter<TelemetriaMacchina> writer, CancellationToken cancellationToken)
        {
            var rand = new Random();

            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    // Simuliamo un tempo di risposta di rete variabile (es. tra 300ms e 1000ms)
                    int ritardoRisposta = rand.Next(300, 1000);
                    await Task.Delay(ritardoRisposta, cancellationToken);

                    // Occasionalmente simuliamo una latenza anomala o timeout
                    if (rand.Next(100) < 5) // 5% di probabilità
                    {
                        Console.ForegroundColor = ConsoleColor.DarkYellow;
                        Console.WriteLine($"[WARNING] {macchinaId}: Timeout di risposta dalla periferica di campo.");
                        Console.ResetColor();
                        continue;
                    }

                    // Generazione dati di telemetria simulati
                    double temp = Math.Round(30.0 + (rand.NextDouble() * 50.0), 1);
                    int pezzi = rand.Next(1, 5);

                    var telemetria = new TelemetriaMacchina(macchinaId, temp, pezzi, DateTime.Now);

                    // Scriviamo nel Channel in modo asincrono (Thread-safe Producer)
                    await writer.WriteAsync(telemetria, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    // Uscita pulita dal ciclo in caso di cancellazione
                    break;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[ERRORE] Macchina {macchinaId}: {ex.Message}");
                }
            }
        }

        // Task consumatore che legge i dati dalla coda e simula la scrittura su Database o Log
        private static async Task AvviaConsumatoreAsync(ChannelReader<TelemetriaMacchina> reader, CancellationToken cancellationToken)
        {
            try
            {
                // Legge finché il canale è aperto
                await foreach (var dato in reader.ReadAllAsync(cancellationToken))
                {
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine($"[MES CONSUMER] Salvato su DB -> Macchina: {dato.MacchinaId} | Temp: {dato.Temperatura}°C | Pezzi: {dato.PezziProdotti} | Time: {dato.Timestamp:HH:mm:ss.fff}");
                    Console.ResetColor();
                }
            }
            catch (OperationCanceledException)
            {
                // Svuotamento finale o chiusura pulita
            }
        }
    }



}
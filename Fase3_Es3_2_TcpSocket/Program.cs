using System.Net;
using System.Net.Sockets;
using System.Text;


namespace Fase3_Es3_2_TcpSocket
{
    class Program
    {
        // Configurazione di rete locale per il test
        private const string ServerIp = "127.0.0.1";
        private const int ServerPort = 9000;

        static async Task Main(string[] args)
        {
            Console.WriteLine("=== ESERCIZIO 3.2: CLIENT/SERVER TCP INDUSTRIAL SOCKET ===\n");

            using var cts = new CancellationTokenSource();

            // 1. Avvio del Server TCP in background (Simula una Bilancia Industriale)
            Task taskServer = AvviaServerBilanciaAsync(ServerPort, cts.Token);

            // Attendiamo 500 ms per assicurarci che il server sia in ascolto sulla porta
            await Task.Delay(500);

            // 2. Avvio del Client TCP (Acquisitore Dati MES con Auto-Reconnect)
            Task taskClient = AvviaClientAcquisitoreAsync(ServerIp, ServerPort, cts.Token);

            Console.WriteLine("Premi un tasto qualsiasi per arrestare il Server e il Client...\n");
            await Task.Run(() => Console.ReadKey());

            // Annulliamo tutti i task in corso
            cts.Cancel();

            try
            {
                await Task.WhenAll(taskServer, taskClient);
            }
            catch (Exception ex) when (ex is OperationCanceledException || ex is SocketException)
            {
                // Gestione pulita delle interruzioni di rete
            }

            Console.WriteLine("\nSistema TCP arrestato con successo.");
        }

        // =========================================================================
        // SERVER TCP: Simulatore di Bilancia Industriale
        // Risponde ai comandi text-based delimitati da \r\n (es. GET_WEIGHT)
        // =========================================================================
        private static async Task AvviaServerBilanciaAsync(int porta, CancellationToken cancellationToken)
        {
            var listener = new TcpListener(IPAddress.Any, porta);
            listener.Start();

            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($"[SERVER BILANCIA] Avviato ed in ascolto sulla porta {porta}...");
            Console.ResetColor();

            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    // Accetta connessioni in ingresso dai client in modo asincrono
                    TcpClient client = await listener.AcceptTcpClientAsync(cancellationToken);

                    // Gestisce ogni client in un task indipendente in background (Concorrenza)
                    _ = Task.Run(() => GestisciClientConnessoAsync(client, cancellationToken), cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                // Uscita pulita
            }
            finally
            {
                listener.Stop();
                Console.WriteLine("[SERVER BILANCIA] Listener fermato.");
            }
        }

        private static async Task GestisciClientConnessoAsync(TcpClient client, CancellationToken cancellationToken)
        {
            string clientEndpoint = client.Client.RemoteEndPoint?.ToString() ?? "Unknown";
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($"[SERVER BILANCIA] Client connesso da: {clientEndpoint}");
            Console.ResetColor();

            using (client)
            using (NetworkStream stream = client.GetStream())
            using (var reader = new StreamReader(stream, Encoding.ASCII))
            using (var writer = new StreamWriter(stream, Encoding.ASCII) { AutoFlush = true })
            {
                var rand = new Random();

                while (!cancellationToken.IsCancellationRequested && client.Connected)
                {
                    try
                    {
                        // Legge una riga di testo delimitata da \r\n inviata dal client
                        string comando = await reader.ReadLineAsync(cancellationToken);

                        if (string.IsNullOrEmpty(comando)) break; // Disconnessione client

                        Console.WriteLine($"[SERVER BILANCIA] Comando ricevuto da {clientEndpoint}: '{comando}'");

                        // Elaborazione del comando di rete
                        if (comando.Trim().ToUpper() == "GET_WEIGHT")
                        {
                            double pesoSimulato = Math.Round(10.0 + (rand.NextDouble() * 5.0), 2);
                            string risposta = $"OK;WEIGHT={pesoSimulato};UNIT=KG\r\n";

                            // Invia la risposta al client
                            await writer.WriteAsync(risposta);
                        }
                        else
                        {
                            await writer.WriteAsync("ERR;UNKNOWN_COMMAND\r\n");
                        }
                    }
                    catch (Exception)
                    {
                        // Connessione interrotta dal client
                        break;
                    }
                }
            }

            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($"[SERVER BILANCIA] Client {clientEndpoint} disconnesso.");
            Console.ResetColor();
        }

        // =========================================================================
        // CLIENT TCP: Acquisitore Dati con Logica di Auto-Reconnect
        // =========================================================================
        private static async Task AvviaClientAcquisitoreAsync(string ip, int porta, CancellationToken cancellationToken)
        {
            int tentativiRiconnessione = 0;

            while (!cancellationToken.IsCancellationRequested)
            {
                using var client = new TcpClient();

                try
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine($"[CLIENT MES] Tentativo di connessione a {ip}:{porta}...");
                    Console.ResetColor();

                    // Tenta la connessione al server
                    await client.ConnectAsync(ip, porta, cancellationToken);

                    // Reset contatore tentativi in caso di successo
                    tentativiRiconnessione = 0;

                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine("[CLIENT MES] Connessione stabilita con la Bilancia!");
                    Console.ResetColor();

                    using (NetworkStream stream = client.GetStream())
                    using (var reader = new StreamReader(stream, Encoding.ASCII))
                    using (var writer = new StreamWriter(stream, Encoding.ASCII) { AutoFlush = true })
                    {
                        // Ciclo di polling: richiede il peso ogni 2 secondi
                        while (!cancellationToken.IsCancellationRequested && client.Connected)
                        {
                            // Invia la richiesta di peso
                            await writer.WriteAsync("GET_WEIGHT\r\n");

                            // Attende la risposta dal server
                            string risposta = await reader.ReadLineAsync(cancellationToken);

                            if (risposta == null)
                            {
                                throw new SocketException((int)SocketError.ConnectionReset);
                            }

                            Console.ForegroundColor = ConsoleColor.Green;
                            Console.WriteLine($"[CLIENT MES] Risposta dalla bilancia: {risposta}");
                            Console.ResetColor();

                            await Task.Delay(2000, cancellationToken);
                        }
                    }
                }
                catch (Exception ex) when (ex is SocketException || ex is IOException)
                {
                    tentativiRiconnessione++;
                    int backoffSecondi = Math.Min(tentativiRiconnessione * 2, 10); // Backoff esponenziale fino a 10s

                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"[CLIENT MES ERRORE] Connessione persa/fallita ({ex.Message}). Prossimo tentativo tra {backoffSecondi}s...");
                    Console.ResetColor();

                    try
                    {
                        await Task.Delay(backoffSecondi * 1000, cancellationToken);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                }
            }
        }
    }
}
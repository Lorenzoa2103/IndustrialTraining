using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using FluentModbus; // Libreria per la gestione Modbus TCP

namespace Fase3_Es3_3_Modbus
{
    class Program
    {
        private const string IpAddressString = "127.0.0.1";
        private const int ModbusPort = 5020; // Usiamo la porta 5020 per evitare conflitti con la porta standard 502 (che richiede permessi amministrativi)

        static async Task Main(string[] args)
        {
            Console.WriteLine("=== ESERCIZIO 3.3: MODBUS TCP CLIENT & SERVER SIMULATOR ===\n");

            using var cts = new CancellationTokenSource();

            // 1. Avvio del Server Modbus TCP (Simulatore PLC in background)
            Task taskServer = AvviaPlcServerModbusAsync(ModbusPort, cts.Token);

            // Attendiamo 1 secondo per consentire al server di mettersi in ascolto
            await Task.Delay(1000);

            // 2. Avvio del Client Modbus TCP (Acquisitore MES / SCADA)
            Task taskClient = AvviaClientModbusAsync(IpAddressString, ModbusPort, cts.Token);

            Console.WriteLine("Premi un tasto qualsiasi per arrestare la simulazione Modbus...\n");
            await Task.Run(() => Console.ReadKey()); //task di "ascolto" della pressione di un tasto

            cts.Cancel();  //da qui in poi solo se viene premuto un tasto

            try
            {
                await Task.WhenAll(taskServer, taskClient);
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("Arresto richiesto: i task Modbus sono stati terminati.");
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[ERRORE SIMULAZIONE] {ex.Message}");
                Console.ResetColor();
            }

            Console.WriteLine("\nSimulazione Modbus terminata.");
        }

        // =========================================================================
        // PLC SERVER SIMULATOR (Modbus TCP Server) - LATO SERVER / BACKGROUND
        // =========================================================================
        private static async Task AvviaPlcServerModbusAsync(int porta, CancellationToken cancellationToken)
        {
            // Inizializziamo il server Modbus TCP basato su TCP listener, ASCOLTA LA PORTA SPECIFICATA
            using var server = new ModbusTcpServer();
            server.AddUnit(1); // Crea l'unità Modbus usata da client e registri del PLC.

            // Mappiamo i banchi di memoria interni del PLC simulato
            // - Holding Registers (16-bit registers R/W)
            // - Coils (Booleani R/W)
            server.Start(new IPEndPoint(IPAddress.Parse(IpAddressString), porta));

            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($"[PLC SIMULATOR] Server Modbus TCP avviato su {IpAddressString}:{porta}");
            Console.ResetColor();

            // Simuliamo il comportamento ciclico del PLC (aggiornamento dei registri di fabbrica)
            var rand = new Random();
            ushort contatorePezzi = 0;

            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    // Aggiorniamo i Holding Registers nel server Modbus:
                    // Registro 0: Stato Macchina (0 = STOP, 1 = RUN, 2 = ALARM)
                    // Registro 1: Contatore Pezzi prodotti
                    // Registro 2: Temperatura (es. 45.5°C memorizzata come intero 455)
                    // Registro 3: Codice Allarme attivo
                    // Coil 0: Macchina in marcia
                    // Coil 1: Allarme attivo
                    // Coil 2: Temperatura sopra 80°C

                    // Generiamo dati di processo simulati: produzione, temperatura e allarme.
                    contatorePezzi++;
                    ushort temperaturaDecimi = (ushort)rand.Next(200, 951); // Da 20,0°C a 95,0°C.
                    ushort statoMacchina = temperaturaDecimi > 800 ? (ushort)2 : (ushort)1;
                    ushort codiceAllarme = temperaturaDecimi > 800 ? (ushort)1 : (ushort)0;

                    // Aggiorniamo insieme i quattro registri, evitando accessi simultanei durante le richieste Modbus.
                    lock (server.Lock)
                    {
                        var registri = server.GetHoldingRegisters(1);
                        registri[0] = (short)statoMacchina;
                        registri[1] = unchecked((short)contatorePezzi);
                        registri[2] = (short)temperaturaDecimi;
                        registri[3] = (short)codiceAllarme;

                        // Le Coil sono bit: aggiorniamo i primi tre senza modificare gli altri.
                        var coils = server.GetCoils(1);
                        coils[0] = (byte)((coils[0] & 0b11111000)
                            | (statoMacchina == 1 ? 0b00000001 : 0)
                            | (codiceAllarme == 1 ? 0b00000010 : 0)
                            | (temperaturaDecimi > 800 ? 0b00000100 : 0));
                    }

                    Console.WriteLine($"[PLC] Stato: {statoMacchina} | Pezzi: {contatorePezzi} | Temperatura: {temperaturaDecimi / 10.0:F1}°C | Allarme: {codiceAllarme}");
                    await Task.Delay(1000, cancellationToken);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                Console.WriteLine("[PLC SIMULATOR] Arresto richiesto: ciclo PLC interrotto correttamente.");
            }
            finally
            {
                server.Stop();
                Console.WriteLine("[PLC SIMULATOR] Server arrestato.");
            }
        }

        // =========================================================================
        // MES / SCADA CLIENT (Modbus TCP Client)
        // =========================================================================
        private static async Task AvviaClientModbusAsync(string ip, int porta, CancellationToken cancellationToken)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"[CLIENT MES] Connessione al PLC Modbus ({ip}:{porta})...");
            Console.ResetColor();

            using var client = new ModbusTcpClient();

            try
            {
                // Connessione al server Modbus
                client.Connect(new IPEndPoint(IPAddress.Parse(ip), porta));

                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("[CLIENT MES] Connessione Modbus stabilita con successo!");
                Console.ResetColor();

                while (!cancellationToken.IsCancellationRequested)
                {
                    // Leggiamo i quattro registri del PLC (unità 1, indirizzi da 0 a 3).
                    ushort[] registri = client.ReadHoldingRegisters<ushort>(1, 0, 4).ToArray();
                    byte[] coils = client.ReadCoils(1, 0, 3).ToArray();
                    string stato = registri[0] == 2 ? "ALLARME" : registri[0] == 1 ? "RUN" : "STOP";
                    bool macchinaInMarcia = (coils[0] & 0b00000001) != 0;
                    bool allarmeAttivo = (coils[0] & 0b00000010) != 0;
                    bool temperaturaAlta = (coils[0] & 0b00000100) != 0;

                    Console.WriteLine($"[CLIENT MES] Stato: {stato} | Pezzi: {registri[1]} | Temperatura: {registri[2] / 10.0:F1}°C | Codice allarme: {registri[3]}");
                    Console.WriteLine($"[CLIENT MES] Coils -> Macchina in marcia: {macchinaInMarcia} | Allarme attivo: {allarmeAttivo} | Temperatura alta: {temperaturaAlta}");

                    // Lettura ciclica ogni 1 secondo.
                    await Task.Delay(1000, cancellationToken);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[CLIENT MES ERRORE] {ex.Message}");
                Console.ResetColor();
            }
            finally
            {
                if (client.IsConnected)
                {
                    client.Disconnect();
                }
            }
        }
    }
}
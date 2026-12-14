//Delegati, Eventi e LINQ

// Delegato (delegate): È una "variabile che contiene un metodo" (l'equivalente sicuro e tipizzato del puntatore a funzione del C++).

// Eventi (event EventHandler<AllarmeEventArgs>) — Pattern Observer:
//Immagina YouTube: il creator(SensoreTemperatura) non chiama al telefono ogni spettatore. Quando succede qualcosa (temperatura > 80°C), preme il tasto "Pubblica" (invoca l'evento SogliaSuperata?.Invoke(...)).
//Chiunque sia interessato (LoggerConsole, SistemaEmergenza) si iscrive con += e riceve automaticamente i dettagli (AllarmeEventArgs).
//Questo rende il codice disaccoppiato: domani puoi aggiungere un terzo sottoscrittore (es. InvioEmail) senza toccare una riga del sensore!

// LINQ (Language Integrated Query):
//È uno dei superpoteri di C#: ti permette di interrogare liste, array e collezioni in memoria usando una sintassi pulitissima ispirata a SQL:
//.Where(x => x.Temperatura > 80) = filtra gli elementi.
//.OrderByDescending(x => x.Temperatura) = ordina dal più grande al più piccolo.
//.Take(5) = prendi solo i primi 5.
//.GroupBy(x => x.IdSensore) = raggruppa per sensore.
//.Select(...) = trasforma ogni elemento in un'altra forma.
//.Average(x => x.Temperatura) = calcola la media.

// Nota: x => ... si chiama Lambda Expression (una mini-funzione anonima scritta al volo).

using System;
using System.Collections.Generic;
using System.Linq;

namespace Fase1_es1_4{

// ==========================================
// PARTE 1: EventArgs personalizzati per l'evento:
// ogni secondo parte l'evento di lettura della temperatura
// ==========================================

public class AllarmeEventArgs: EventArgs
{
        public string IdSensore { get; set; }
        public double ValoreRilevato { get; set; }
        public DateTime Timestamp { get; set; }
}

// Struttura dati per le letture storiche
public class LetturaSensore
{
    public string IdSensore { get; set; }
    public double Temperatura { get; set; }
    public DateTime Timestamp { get; set; }
}

// ==========================================
// PARTE 2: Publisher (Sensore di Temperatura)
// ==========================================

public class SensoreTemperatura
{
    public string Id { get; }
    private Random _rand = new Random();

    // Definizione dell'evento basato sul delegate standard EventHandler<T>
    public event EventHandler<AllarmeEventArgs> SogliaSuperata;

    public SensoreTemperatura(string id)
    {
        Id = id;
    }

    public LetturaSensore GeneraLettura()
    {
        // Genera una temperatura simulata tra 20°C e 95°C
        double temp = Math.Round(20.0 + (_rand.NextDouble() * 75.0), 2);

        var lettura = new LetturaSensore
        {
            IdSensore = Id,
            Temperatura = temp,
            Timestamp = DateTime.Now
        };

        // Se la temperatura supera gli 80°C, scatena l'evento (se ci sono sottoscrittori)
        if (temp > 80.0)
        {
            OnSogliaSuperata(new AllarmeEventArgs
            {
                IdSensore = Id,
                ValoreRilevato = temp,
                Timestamp = lettura.Timestamp
            });
        }

        return lettura;
    }

    protected virtual void OnSogliaSuperata(AllarmeEventArgs e)
    {
        // ?. invoca l'evento solo se è diverso da null (cioè se ci sono ascoltatori)
        SogliaSuperata?.Invoke(this, e);
    }
}



// ==========================================
// PARTE 3: Subscribers (Sottoscrittori)
// ==========================================
public class LoggerConsole
{
    public void RegistraAllarme(object sender, AllarmeEventArgs e)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"[LOGGER] ATTENZIONE! Sensore {e.IdSensore} ha registrato {e.ValoreRilevato}°C alle {e.Timestamp:HH:mm:ss}");
        Console.ResetColor();
    }
}

public class SistemaEmergenza
{
    public void GestisciEmergenza(object sender, AllarmeEventArgs e)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"[EMERGENZA] ATTIVAZIONE PROCEDURA BLOCCO per il sensore {e.IdSensore} (Valore: {e.ValoreRilevato}°C)!");
        Console.ResetColor();
    }
}



class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("=== ESERCIZIO 1.4: DELEGATI, EVENTI E LINQ ===\n");

        // --- 1 & 2 & 3. Configurazione Sensore ed Eventi ---
        var sensore1 = new SensoreTemperatura("FORNO_01");
        var sensore2 = new SensoreTemperatura("PRESSA_02");

        var logger = new LoggerConsole();
        var emergenza = new SistemaEmergenza();

        // Sottoscrizione agli eventi (Observer Pattern nativo)
        sensore1.SogliaSuperata += logger.RegistraAllarme;
        sensore1.SogliaSuperata += emergenza.GestisciEmergenza;

        sensore2.SogliaSuperata += logger.RegistraAllarme;
        // Sensore 2 non attiva la procedura di emergenza per scelta di progetto

        // --- Simulazione e Raccolta di 1.000 letture ---
        Console.WriteLine("Generazione di 1.000 letture simulate in corso...\n");
        List<LetturaSensore> storicoLetture = new List<LetturaSensore>();
        Random r = new Random();

        for (int i = 0; i < 1000; i++)
        {
            // Alterniamo casualmente i sensori
            var lettura = r.Next(2) == 0 ? sensore1.GeneraLettura() : sensore2.GeneraLettura();
            storicoLetture.Add(lettura);
        }

        Console.WriteLine($"\nGenerazione completata. Totale letture in archivio: {storicoLetture.Count}\n");

        // --- 4. Interrogazioni LINQ avanzate ---
        Console.WriteLine("--- ANALISI DATI TRAMITE LINQ ---");

        // A) Conteggio di quante volte è stata superata la soglia critica (> 80°C)
        int conteggioCritiche = storicoLetture.Where(l => l.Temperatura > 80.0).Count();
        Console.WriteLine($"1. Numero totale di superamenti soglia (>80°C): {conteggioCritiche}");

        // B) Temperatura media generale
        double mediaGenerale = storicoLetture.Average(l => l.Temperatura);
        Console.WriteLine($"2. Temperatura media generale: {mediaGenerale:F2}°C");

        // C) Le prime 3 letture più alte per ciascun sensore (GroupBy + OrderByDescending + Take)
        Console.WriteLine("\n3. Top 3 temperature più alte per ciascun sensore:");
        var topTemperaturePerSensore = storicoLetture
            .GroupBy(l => l.IdSensore)
            .Select(g => new
            {
                Sensore = g.Key,
                TopLetture = g.OrderByDescending(l => l.Temperatura).Take(3)
            });

        foreach (var gruppo in topTemperaturePerSensore)
        {
            Console.WriteLine($"   - Sensore: {gruppo.Sensore}");
            foreach (var l in gruppo.TopLetture)
            {
                Console.WriteLine($"     * {l.Temperatura}°C ({l.Timestamp:HH:mm:ss})");
            }
        }

        Console.WriteLine("\nEsecuzione completata con successo.");
    }
}




}
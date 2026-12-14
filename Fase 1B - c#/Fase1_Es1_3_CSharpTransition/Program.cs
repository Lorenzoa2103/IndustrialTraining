// Esercizio 1.3 — Value Type, Reference Type, Garbage Collector e IDisposable.
// Obiettivo: capire come C# conserva i dati e pulisce le risorse.

using System; // System contiene strumenti pronti all'uso, come Console per scrivere nello schermo.

namespace Fase1_Es1_3 // Serve a raggruppare i nostri tipi con un nome, come una scatola che contiene tutto il programma.
{
    // ==========================================================
    // PARTE 1: struct e class
    // ==========================================================
    // Obiettivo: capire la differenza tra copia dei dati e indirizzo dell'oggetto.

    // Una struct è un Value Type: contiene direttamente i suoi dati.
    // Pensala come una tessera con due numeri scritti sopra.
    // Quando la copi, ottieni una seconda tessera con gli stessi numeri.
    struct PuntoSensoreStruct
    {
        public int X; // Coordinate X del sensore.
        public int Y; // Coordinate Y del sensore.
    }

    // Una class è un Reference Type: è un progetto per creare oggetti.
    // Pensala come una classe scolastica: la classe descrive cosa può essere uno studente,
    // mentre ogni studente creato è un oggetto diverso.
    class ConfigurazioneMacchinaClass
    {
        public string NomeId = string.Empty; // Nome della macchina; inizialmente è una stringa vuota.
    }

    // Questa classe contiene i metodi che dimostrano il passaggio dei dati.
    // Una classe può contenere dati e azioni (metodi) relative a uno stesso argomento.
    class DemoValueVsReference
    {
        // Questo metodo riceve una COPIA della struct.
        // Le modifiche esistono solo dentro il metodo e non modificano la tessera originale.
        public static void ModificaStruct(PuntoSensoreStruct punto)
        {
            punto.X = 100;
            punto.Y = 200;
        }

        // Il modificatore ref indica che il metodo riceve la stessa struct originale.
        // La struct deve essere già inizializzata prima della chiamata al metodo.
        public static void ModificaStructRef(ref PuntoSensoreStruct punto)
        {
            punto.X = 100;
            punto.Y = 200;
        }

        // Il modificatore out indica che il metodo deve creare o assegnare il valore.
        // La struct non deve essere inizializzata prima della chiamata, ma deve esserlo nel metodo.
        public static void ModificaStructOut(out PuntoSensoreStruct punto)
        {
            punto = new PuntoSensoreStruct(); // Crea e assegna una nuova struct.
            punto.X = 100;
            punto.Y = 200;
        }

        // Nessun modificatore: passa una copia nel caso di una struct.
        // Con ref: il chiamante deve inizializzare il valore e il metodo può modificarlo.
        // Con out: il chiamante non deve inizializzare il valore e il metodo DEVE assegnarlo.

        // Questo metodo riceve un riferimento a un oggetto class.
        // Quindi modifica direttamente l'oggetto originale, senza copiarlo.
        public static void ModificaClasse(ConfigurazioneMacchinaClass configurazione)
        {
            configurazione.NomeId = "MODIFICATO_DA_METODO";
        }

        // ==========================================================
        // PARTE 2: IDisposable e il costrutto using
        // ==========================================================
        // Obiettivo: chiudere sempre una risorsa esterna, come una connessione, anche al termine del lavoro.

        // Questa classe rappresenta una connessione fittizia a una macchina.
        // IDisposable è un contratto: dice che l'oggetto possiede un metodo Dispose()
        // per liberare in modo controllato una risorsa.
        public class SimulatoreConnessioneMacchina : IDisposable
        {
            // Il campo privato contiene il nome della connessione.
            // private significa che può essere usato solo dentro questa classe.
            private readonly string _nomeConnessione;

            // Questo campo memorizza se Dispose() è già stato chiamato.
            private bool _disposto;

            // Il costruttore è un metodo speciale chiamato quando viene creato l'oggetto.
            // Riceve il nome e mostra che la connessione viene aperta.
            public SimulatoreConnessioneMacchina(string nome)
            {
                _nomeConnessione = nome;
                Console.WriteLine($"[IDisposable] Connessione '{_nomeConnessione}' APERTA (risorsa acquisita).");
            }

            // Questo metodo simula l'invio di un comando alla macchina.
            // Se _disposto è vero, la connessione è già stata chiusa e il metodo genera un errore.
            public void InviaComando(string comando)
            {
                if (_disposto)
                {
                    throw new ObjectDisposedException("La connessione è già stata chiusa.");
                }

                Console.WriteLine($"[IDisposable] Invio comando '{comando}' su {_nomeConnessione}.");
            }

            // Dispose libera la risorsa in modo deterministico: subito, quando viene chiamato.
            // Il costrutto using chiama automaticamente Dispose() alla fine del blocco.
            public void Dispose()
            {
                if (!_disposto)
                {
                    Console.WriteLine($"[IDisposable] Connessione '{_nomeConnessione}' CHIUSA (risorsa rilasciata).");
                    _disposto = true;
                }
            }
        }

        // ==========================================
        // PARTE 3: Interfacce e Classi Astratte in C#
        // ==========================================
        public interface IDispositivoIndustriale
        {
            void Avvia();
            void Ferma();
        }

        // classe astratta che usa l'interfaccia sopra definita
        public abstract class DispositivoBase : IDispositivoIndustriale
        {
            public string CodiceInventario { get; set; }

            protected DispositivoBase(string codice)
            {
                CodiceInventario = codice;
            }

            // METODO astratto obbligatorio per le sottoclassi
            public abstract void Avvia();

            // METODO virtuale con comportamento di default
            public virtual void Ferma()
            {
                Console.WriteLine($"[Base] Dispositivo {CodiceInventario} fermato in sicurezza.");
            }
        }

        // classe figlia
        public class PressaIdraulica : DispositivoBase //eredita da DispositivoBase
        {
            public PressaIdraulica(string codice) : base(codice) { }

            public override void Avvia()
            {
                Console.WriteLine($"-> PressaIdraulica [{CodiceInventario}]: Pompa avviata, pistone in pressione [RUN].");
            }
        }


        class Program
        {
            static void Main(string[] args) 
            {
                Console.WriteLine("=== ESERCIZIO 1.3: TRANSIZIONE A C# (.NET) ===\n");

                // --- 1. Test Value Type vs Reference Type ---
                Console.WriteLine("--- 1. STRUCT VS CLASS & REF/OUT ---");
                PuntoSensoreStruct punto = new PuntoSensoreStruct { X = 10, Y = 20 };

                DemoValueVsReference.ModificaStruct(punto);
                Console.WriteLine($"Struct passata normalmente (X): {punto.X} (resta inalterata)");

                DemoValueVsReference.ModificaStructRef(ref punto);
                Console.WriteLine($"Struct passata con 'ref' (X): {punto.X} (modificata)\n");

                ConfigurazioneMacchinaClass cfg = new ConfigurazioneMacchinaClass { NomeId = "CONFIG_BASE" };
                DemoValueVsReference.ModificaClasse(cfg);
                Console.WriteLine($"Class modificata (NomeId): {cfg.NomeId}\n");


                // --- 2. Test IDisposable e using ---
                Console.WriteLine("--- 2. IIDISPOSABLE & USING ---");
                // Il blocco using chiama automaticamente Dispose() all'uscita dalle graffe
                using (var connessionePLC = new SimulatoreConnessioneMacchina("Modbus-TCP-192.168.0.10"))
                {
                    connessionePLC.InviaComando("READ_HOLDING_REGISTERS");
                }
                Console.WriteLine("Uscito dal blocco using.\n");



                // --- 3. Test Interfacce e Classi Astratte ---
                Console.WriteLine("--- 3. INTERFACCE E CLASSI ASTRATTE ---");
                IDispositivoIndustriale pressa = new PressaIdraulica("PRESSA-01");
                pressa.Avvia();
                pressa.Ferma();

                Console.WriteLine("\nEsecuzione completata con successo.");
            }
        }


    }


}

    
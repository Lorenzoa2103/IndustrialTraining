using System.Data;
using Microsoft.Data.SqlClient; // Namespace ufficiale per SQL Server
using Dapper;                    // Namespace per il micro-ORM Dapper

namespace Fase2_DataAccessLayer
{
    // ==========================================
    // MODELLI DI DATI (Mappatura tabelle/viste SQL)
    // ==========================================
    public class RiepilogoOrdineDto
    {
        public string CodiceOrdine { get; set; }
        public string CodiceArticolo { get; set; }
        public int QuantitaTarget { get; set; }
        public string StatoOrdine { get; set; }
        public int TotalePezziBuoni { get; set; }
        public int TotalePezziScarti { get; set; }
        public decimal PercentualeCompletamento { get; set; }
    }

    class Program
    {
        // Connection string verso l'istanza locale di SQL Server e il database FactoryLabDB
        // Nota: Integrated Security=True usa l'autenticazione di Windows.
        private static readonly string ConnectionString = "Server=localhost; Database=FactoryLabDB; Trusted_Connection=True; TrustServerCertificate=True;";

    static void Main(string[] args)
    {
        Console.WriteLine("=== FASE 2.5: DATA ACCESS LAYER (ADO.NET + DAPPER) ===\n");

        try
        {
            // 1. TEST ADO.NET PURO: Lettura da Vista e Chiamata Stored Procedure con parametri OUTPUT
            Console.WriteLine("--- A) TEST ADO.NET PURO ---");
            EseguiLetturaTramiteAdoNet();
            EseguiStoredProcedureTramiteAdoNet(idMacchina: 1, idOrdine: 1, pezziBuoni: 25, pezziScarti: 1);

            // 2. TEST DAPPER: Lettura pulita e veloce della vista
            Console.WriteLine("\n--- B) TEST DAPPER (MICRO-ORM) ---");
            EseguiLetturaTramiteDapper();
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"[ERRORE CRITICO] {ex.Message}");
            Console.ResetColor();
        }

        Console.WriteLine("\nEsecuzione completata. Premi un tasto per uscire.");
        Console.ReadKey();
    }

    // ==========================================
    // PARTE 1: ADO.NET PURO
    // ==========================================
    private static void EseguiLetturaTramiteAdoNet()
    {
        Console.WriteLine("Lettura dati da 'vw_RiepilogoOrdiniAttivi' tramite ADO.NET...");

        using (var connection = new SqlConnection(ConnectionString))
        {
            connection.Open();
            string query = "SELECT CodiceOrdine, CodiceArticolo, QuantitaTarget, PercentualeCompletamento FROM vw_RiepilogoOrdiniAttivi";

            using (var command = new SqlCommand(query, connection))
            {
                // SqlDataReader legge i record in modalità forward-only (veloce e a basso consumo di memoria)
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string codice = reader["CodiceOrdine"].ToString();
                        string articolo = reader["CodiceArticolo"].ToString();
                        int target = Convert.ToInt32(reader["QuantitaTarget"]);
                        decimal perc = Convert.ToDecimal(reader["PercentualeCompletamento"]);

                        Console.WriteLine($" -> Ordine: {codice} | Articolo: {articolo} | Target: {target} | Completamento: {perc}%");
                    }
                }
            }
        }
    }

    private static void EseguiStoredProcedureTramiteAdoNet(int idMacchina, int idOrdine, int pezziBuoni, int pezziScarti)
    {
        Console.WriteLine($"\nEsecuzione Stored Procedure 'sp_RegistraProduzione' via ADO.NET...");

        using (var connection = new SqlConnection(ConnectionString))
        {
            connection.Open();

            using (var command = new SqlCommand("sp_RegistraProduzione", connection))
            {
                // Specifichiamo che il comando è una Stored Procedure e non una query SQL testuale
                command.CommandType = CommandType.StoredProcedure;

                // Passaggio dei parametri in modo TIPIZZATO (Protezione assoluta contro la SQL Injection!)
                command.Parameters.Add(new SqlParameter("@IdMacchina", SqlDbType.Int) { Value = idMacchina });
                command.Parameters.Add(new SqlParameter("@IdOrdine", SqlDbType.Int) { Value = idOrdine });
                command.Parameters.Add(new SqlParameter("@PezziBuoni", SqlDbType.Int) { Value = pezziBuoni });
                command.Parameters.Add(new SqlParameter("@PezziScarti", SqlDbType.Int) { Value = pezziScarti });

                // Configurazione del parametro OUTPUT definito nella Stored Procedure T-SQL
                var paramOutput = new SqlParameter("@OrdineCompletato", SqlDbType.Bit)
                {
                    Direction = ParameterDirection.Output
                };
                command.Parameters.Add(paramOutput);

                // Esecuzione del comando sul database
                command.ExecuteNonQuery();

                // Recupero del valore restituito dal parametro OUTPUT
                bool ordineCompletato = Convert.ToBoolean(paramOutput.Value);
                Console.WriteLine($" -> Produzione registrata con successo! L'ordine e' completato?: {(ordineCompletato ? "SI" : "NO")}");
            }
        }
    }

    // ==========================================
    // PARTE 2: DAPPER (MICRO-ORM)
    // ==========================================
    private static void EseguiLetturaTramiteDapper()
    {
        Console.WriteLine("Lettura dati tramite Dapper (mappatura automatica su oggetti C#)...");

        using (var connection = new SqlConnection(ConnectionString))
        {
            connection.Open();

            // Dapper estende SqlConnection permettendo di mappare direttamente il risultato SQL in una List<T>
            string sql = "SELECT * FROM vw_RiepilogoOrdiniAttivi";
            IEnumerable<RiepilogoOrdineDto> ordini = connection.Query<RiepilogoOrdineDto>(sql);

            foreach (var ord in ordini)
            {
                Console.WriteLine($" -> [Dapper] Ordine: {ord.CodiceOrdine} | Stato: {ord.StatoOrdine} | Buoni: {ord.TotalePezziBuoni}/{ord.QuantitaTarget} ({ord.PercentualeCompletamento}%)");
            }
        }
    }
}
}
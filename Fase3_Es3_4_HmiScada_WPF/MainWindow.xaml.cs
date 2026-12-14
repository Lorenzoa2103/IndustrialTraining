//MVVM(Model - View - ViewModel): Separa la grafica(View) dalla logica applicativa (ViewModel) e dai dati (Model).
//INotifyPropertyChanged:
//      Interfaccia fondamentale che notifica alla grafica (WPF) quando un valore nel codice C# cambia, 
//      aggiornando la UI all'istante senza bloccare nulla.
//ObservableCollection<T>:
//      Collezione dinamica che notifica automaticamente alla DataGrid la comparsa di nuovi allarmi o record.
//UI Thread-Safety:
//      L'acquisizione dei dati dal PLC/DB avviene in background via Task.Run / async, 
//      mentre la UI si aggiorna in modo sicuro tramite il data binding di WPF.

using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Fase3_Es3_4_HmiScada_WPF
{
    // =========================================================================
    // MODELLO 1: Stato e parametri live di una macchina di linea (INotifyPropertyChanged)
    // =========================================================================
    public class MacchinaViewModel : INotifyPropertyChanged
    {
        private string _nome;
        private int _pezziProdotti;
        private double _temperatura;
        private string _stato; // "RUN", "IDLE", "ALARM"

        public string Nome
        {
            get => _nome;
            set { _nome = value; OnPropertyChanged(); }
        }

        public int PezziProdotti
        {
            get => _pezziProdotti;
            set { _pezziProdotti = value; OnPropertyChanged(); }
        }

        public double Temperatura
        {
            get => _temperatura;
            set { _temperatura = value; OnPropertyChanged(); }
        }

        public string Stato
        {
            get => _stato;
            set
            {
                _stato = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ColoreStato));
                OnPropertyChanged(nameof(StatoTesto));
            }
        }

        public string StatoTesto => $"Stato: {Stato}";

        // Colore visivo dinamico per il LED di stato (Verde = RUN, Giallo = IDLE, Rosso = ALARM)
        public Brush ColoreStato => Stato switch
        {
            "RUN" => Brushes.LimeGreen,
            "IDLE" => Brushes.Gold,
            "ALARM" => Brushes.Red,
            _ => Brushes.Gray
        };

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }

    // =========================================================================
    // MODELLO 2: Record Allarme per la DataGrid
    // =========================================================================
    public class RecordAllarme
    {
        public int Id { get; set; }
        public string Macchina { get; set; }
        public string CodiceAllarme { get; set; }
        public string Descrizione { get; set; }
        public string Gravita { get; set; }
        public DateTime DataInizio { get; set; }
    }

    // =========================================================================
    // VIEWMODEL PRINCIPALE (Logica di business e Data Binding per WPF)
    // =========================================================================
    public class MainViewModel : INotifyPropertyChanged
    {
        public ObservableCollection<MacchinaViewModel> Macchine { get; set; }
        public ObservableCollection<RecordAllarme> StoricoAllarmi { get; set; }

        public ICommand ComandoAvvia { get; }
        public ICommand ComandoFerma { get; }
        public ICommand ComandoResetAllarme { get; }
        public ICommand ComandoAggiornaAllarmi { get; }

        public MainViewModel()
        {
            // Inizializziamo le 3 macchine simulate
            Macchine = new ObservableCollection<MacchinaViewModel>
            {
                new MacchinaViewModel { Nome = "PRESSA_01", Stato = "RUN", PezziProdotti = 120, Temperatura = 45.2 },
                new MacchinaViewModel { Nome = "FORNO_01", Stato = "RUN", PezziProdotti = 340, Temperatura = 185.0 },
                new MacchinaViewModel { Nome = "ROBOT_01", Stato = "ALARM", PezziProdotti = 85, Temperatura = 32.1 }
            };

            StoricoAllarmi = new ObservableCollection<RecordAllarme>();

            // Inizializzazione comandi WPF
            ComandoAvvia = new RelayCommand(param => { if (param is MacchinaViewModel m) m.Stato = "RUN"; });
            ComandoFerma = new RelayCommand(param => { if (param is MacchinaViewModel m) m.Stato = "IDLE"; });
            ComandoResetAllarme = new RelayCommand(param => { if (param is MacchinaViewModel m) m.Stato = "RUN"; });
            ComandoAggiornaAllarmi = new RelayCommand(async param => await CaricaStoricoAllarmiAsync());

            // Avvio dell'acquisizione dati asincrona in background (polling ogni secondo)
            _ = AvviaPollingBackgroundAsync();
        }

        // Simula il polling dei sensori in background senza mai bloccare l'interfaccia grafica
        private async Task AvviaPollingBackgroundAsync()
        {
            var rand = new Random();

            while (true)
            {
                await Task.Delay(1000); // Polling ogni 1 secondo

                foreach (var mac in Macchine)
                {
                    if (mac.Stato == "RUN")
                    {
                        mac.PezziProdotti += rand.Next(1, 3);
                        mac.Temperatura = Math.Round(mac.Temperatura + (rand.NextDouble() - 0.5), 1);
                    }
                }
            }
        }

        // Caricamento asincrono degli allarmi (Simula una query SQL Server)
        private async Task CaricaStoricoAllarmiAsync()
        {
            await Task.Delay(500); // Simula latenza di rete/DB

            StoricoAllarmi.Clear();
            StoricoAllarmi.Add(new RecordAllarme { Id = 101, Macchina = "ROBOT_01", CodiceAllarme = "ERR_204", Descrizione = "Inceppamento Nastro", Gravita = "ALTA", DataInizio = DateTime.Now.AddMinutes(-25) });
            StoricoAllarmi.Add(new RecordAllarme { Id = 100, Macchina = "FORNO_01", CodiceAllarme = "ERR_101", Descrizione = "Sovratemperatura Zona 2", Gravita = "CRITICA", DataInizio = DateTime.Now.AddHours(-2) });
            StoricoAllarmi.Add(new RecordAllarme { Id = 99, Macchina = "PRESSA_01", CodiceAllarme = "ERR_105", Descrizione = "Pressione Olio Bassa", Gravita = "MEDIA", DataInizio = DateTime.Now.AddHours(-5) });
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }

    // =========================================================================
    // CLASSE DI SUPPORTO PER I COMANDI WPF (ICommand)
    // =========================================================================
    public class RelayCommand : ICommand
    {
        private readonly Action<object> _execute;
        public RelayCommand(Action<object> execute) => _execute = execute;
        public bool CanExecute(object parameter) => true;
        public void Execute(object parameter) => _execute(parameter);
        public event EventHandler CanExecuteChanged { add { } remove { } }
    }

    // =========================================================================
    // CODE-BEHIND FINALE DELLA WINDOW
    // =========================================================================
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            // Impostiamo la ViewModel come DataContext per abilitare il Data Binding di WPF
            DataContext = new MainViewModel();
        }
    }
}
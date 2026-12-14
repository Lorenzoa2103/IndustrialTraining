// Fase 1 - es1.1 c++.cpp : Questo file contiene la funzione 'main', in cui inizia e termina l'esecuzione del programma.
//
/**
 * Esercizio 1.1 — Memoria, Puntatori, Smart Pointers e Memory Leak
 * 
 * Obiettivo: Consolidare cosa succede in memoria tra Stack e Heap, capire perché il C++ richiede attenzione manuale e 
 * apprezzare poi il Garbage Collector di C#
 * STACK: memoria gestita automaticamente, veloce, ma limitata in dimensione (scope {}) e durata (es. variabili locali)
 * HEAP : memoria gestita manualmente e allocata dinamicamente a run-time, più lenta, ma più grande e duratura (es. oggetti dinamici)
 */
#include <iostream>
#include <vector>
#include <memory>
#include <numeric>
#include <algorithm>
#include <iomanip>
using namespace std;

/** Struttura di supporto per dimostrare visivamente il principio RAII :
Modern C++ & RAII (Resource Acquisition Is Initialization):
- std::unique_ptr: Smart pointer a titolarità esclusiva. Dealloca automaticamente la risorsa allocata sull'Heap quando lo smart pointer va fuori dallo scope.
- std::vector: Container dinamico della libreria standard che gestisce la memoria in modalità RAII.
**/

struct SensoreTemperaturaRAII {
	double valore;
	SensoreTemperaturaRAII(double v) : valore(v) {
		std::cout << "[RAII] Allocata risorsa temp: " << valore << " deg C\n";
	}
	~SensoreTemperaturaRAII() {
		std::cout << "[RAII] DEALLOCATA risorsa temp: " << valore << " deg C\n";
	}
};


// ==========================================
// PARTE 1: Gestione Manuale (C-Style / C++ Legacy)
// ==========================================
void EseguiVersioneManuale(size_t dimensione) {
	// Allocazione dinamica sullo Heap
	double* buffer = new double[dimensione] { 21.5, 23.8, 82.1, 19.4, 25.0 };
	
	// Elaborazione dei dati: calcolo della media, minimo e massimo
	double somma = 0.0;
	double minimo = *buffer; // Inizializza col primo elemento *(buffer + 0)
	double massimo = *buffer;

	double* ptr = buffer; // Puntatore per iterare sull'array: punta all'inizio dell'array come indirizzo di memoria

	//ciclo for che sfrutta i puntatori per iterare sull'array di double allocato dinamicamente
	for (size_t i = 0; i < dimensione; ++i) {
		double val = *ptr; // Dereferenziazione del puntatore per ottenere il valore
		somma += val;

		if (val < minimo) minimo = val;
		if (val > massimo) massimo = val;

		ptr++; //avanza al prossimo double (+8 byte in memoria)
	}

	double media = somma / dimensione;
	cout << fixed << setprecision(2);
	cout << "Media: " << media << ", Minimo: " << minimo << ", Massimo: " << massimo << endl;

	// deallocazione della memoria allocata dinamicamente: se omesso, si verifica un memory leak (perdita di memoria) perché la memoria allocata non viene liberata.
	// in un demone industriale attivo 24h, questo porterebbe a un progressivo esaurimento della memoria disponibile e al crash del programma.
	delete[] buffer; 
	buffer = nullptr; // buona pratica: azzerare il puntatore dopo la deallocazione per evitare dangling pointer
	}


// ==========================================
// PARTE 2: Modern C++ (Smart Pointers & std::vector)
// ==========================================
void EseguiVersioneModerna() {
	// A) Uso di std::unique_ptr per gestire un array allocato su Heap
	{
		auto ptrRAII = make_unique<SensoreTemperaturaRAII>(85.4); // Allocazione dinamica con smart pointer
		cout << "All'interno dello scope il valore è : " << ptrRAII->valore << " deg C\n";
	}// <-- Uscita dallo scope: il distruttore viene chiamato AUTOMATICAMENTE qui!

	// B) Uso di std::vector (Approccio consigliato in C++)
	vector<double> buffer = { 21.5, 23.8, 82.1, 19.4, 25.0 }; // Allocazione dinamica gestita automaticamente da std::vector

	// Calcoli tramite algoritmi della libreria standard (<numeric>, <algorithm>)
	double somma = accumulate(buffer.begin(), buffer.end(), 0.0); // Calcolo della somma con accumulate
	double media = somma / buffer.size(); // Calcolo della media
	auto [minIt, maxIt] = std::minmax_element(buffer.begin(), buffer.end()); // Trova il minimo e massimo
	cout << "Risultati (std::vector + STL):\n";
	cout << " - Media:   " << media << " deg C\n";
	cout << " - Minimo:  " << *minIt << " deg C\n";
	cout << " - Massimo: " << *maxIt << " deg C\n";

	// Aggiunta diunamica in totale sicurezza RAII
	buffer.push_back(30.2); // Aggiunta di un nuovo elemento al vector
	cout << "Dopo push_back, nuova dimensione del vector: " << buffer.size() << endl;
}

int main()
{   
	std::cout << "=== ESERCIZIO 1.1: GESTIONE DELLA MEMORIA IN C++ ===\n";

	EseguiVersioneManuale(5);
	EseguiVersioneModerna();

	std::cout << "\nEsecuzione completata con successo.\n";
	return 0;

}

// Per eseguire il programma: CTRL+F5 oppure Debug > Avvia senza eseguire debug
// Per eseguire il debug del programma: F5 oppure Debug > Avvia debug

// Suggerimenti per iniziare: 
//   1. Usare la finestra Esplora soluzioni per aggiungere/gestire i file
//   2. Usare la finestra Team Explorer per connettersi al controllo del codice sorgente
//   3. Usare la finestra di output per visualizzare l'output di compilazione e altri messaggi
//   4. Usare la finestra Elenco errori per visualizzare gli errori
//   5. Passare a Progetto > Aggiungi nuovo elemento per creare nuovi file di codice oppure a Progetto > Aggiungi elemento esistente per aggiungere file di codice esistenti al progetto
//   6. Per aprire di nuovo questo progetto in futuro, passare a File > Apri > Progetto e selezionare il file con estensione sln

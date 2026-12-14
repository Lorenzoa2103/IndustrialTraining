#include <iostream>
#include <vector>
#include <memory>
#include <cstdint> // Per uint16_t, uint32_t, uint8_t

using namespace std;


// Esercizio 1.2 — OOP Profonda in C++, Bitwise e Packing dei Dati
// 
// Obiettivo: Ripassare polimorfismo a runtime e manipolazione di bit/byte (essenziale per decodificare pacchetti provenienti dai PLC).


// ==========================================
// PARTE 1: Polimorfismo e Distruttore Virtuale
// ==========================================

class PLC {
public:
    // IMPORTANTE: Il distruttore DEVE essere virtuale se usiamo il polimorfismo,
    // altrimenti cancellando un oggetto derivato tramite un puntatore base, 
    // il distruttore della classe derivata non verrebbe eseguito (Memory Leak!).
    virtual ~PLC() {
        std::cout << "[Base] Distruttore PLC chiamato.\n";
    }

    // Metodo virtuale puro: ogni PLC deve implementare la decodifica dei dati
    virtual void LeggiStato() = 0; // Pure virtual function
};

class MotoreNastro : public PLC {
public:
    void LeggiStato5() { //esempio 
    }
    void LeggiStato() override {
        cout << "-> MotoreNastro: Velocita = 1.5 m/s [RUN]\n";
    }

    ~MotoreNastro() override {
        std::cout << "[Derivata] Distruttore MotoreNastro chiamato.\n";
    }
};

// ==========================================
// PARTE 2: Bitwise & Endianness (Registri PLC)
// ==========================================
void EseguiDemoBitwise() {
    std::cout << "\n--- 2. DEMO BITWISE & REGISTRI PLC ---\n";

    // Supponiamo di ricevere un registro a 16 bit da un PLC
    // Bit 0: Emergenza (0=OK, 1=ATTIVA)
    // Bit 1: Fotocellula (0=Libera, 2=Impegnata -> valore binario 0000 0000 0000 0010)
    // Bit 2: Sportello Sicurezza Chiuso (4)
    uint16_t registroStatoPLC = 0b0000000000000101; // Bit 0 e Bit 2 accesi (Valore decimale: 5)

    // A) Verifica dello stato di un bit specifico (es. Bit 0 - Emergenza)
    bool emergenzaAttiva = (registroStatoPLC & (1 << 0)) != 0;
    std::cout << "Stato Emergenza (Bit 0): " << (emergenzaAttiva ? "ATTIVA!" : "OK") << "\n";

    // B) Accensione / Spegnimento di un bit (Forziamo la fotocellula - Bit 1)
    registroStatoPLC |= (1 << 1); // Imposta a 1 il bit 1 (| OR bitwise)
    std::cout << "Dopo attivazione fotocellula (Bit 1), valore registro (dec): " << registroStatoPLC << "\n";

    // C) Inversione Endianness (es. conversione da Little-Endian a Big-Endian per un uint16_t)
    uint16_t valOriginale = 0x1234; // 4660 in decimale
    uint16_t valConvertito = (valOriginale >> 8) | (valOriginale << 8);
    std::cout << "Endianness swap di 0x1234: 0x" << std::hex << valConvertito << std::dec << "\n";
}


// ==========================================
// PARTE 3: Struct Packing (Pacchetto Telemetria)
// ==========================================
// Disattiva il padding del compilatore per avere un layout di memoria contiguo e rigido
#pragma pack(push, 1)
struct PacchettoTelemetria {
    uint8_t  idMacchina;   // 1 byte
    uint32_t timestamp;    // 4 byte
    uint16_t codiceAllarme;// 2 byte
};
#pragma pack(pop) // Ripristina il padding standard

void EseguiDemoPacking() {
    std::cout << "\n--- 3. DEMO STRUCT PACKING ---\n";
    std::cout << "Dimensione in memoria della struct PacchettoTelemetria: "
        << sizeof(PacchettoTelemetria) << " byte.\n";
    // Senza #pragma pack(push, 1), a causa dell'allineamento della CPU (padding), 
    // la dimensione sarebbe probabilmente 8 byte invece di 7.
}

int main() {
    std::cout << "=== ESERCIZIO 1.2: OOP, BITWISE E PACKING ===\n";

    std::unique_ptr<PLC> motore = std::make_unique<MotoreNastro>();
    motore->LeggiStato();

    EseguiDemoBitwise();
    EseguiDemoPacking();

    std::cout << "\nEsecuzione completata con successo.\n";
    return 0;
}


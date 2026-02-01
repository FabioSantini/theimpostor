# Progetto: Applicazione Web "L'Impostore"

## Richiesta Originale

Voglio creare un'applicazione web per dispositivi mobili per un gioco famoso che si chiama l'Impostore.

### Competenze Tecniche Disponibili
- **.NET** e **C#** (ottima conoscenza)
- **Azure** (deployment su Azure App Service)
- **SQL Server**
- **JavaScript**

---

## Descrizione del Gioco

###概念 Generale
È un gioco **multiutente** dove più utenti partecipano allo stesso gioco contemporaneamente. Ci possono essere **più gruppi di utenti** che partecipano contemporaneamente a partite diverse.

### Concetto di Partita
- L'utente che si collega alla piattaforma può:
  1. **Creare una nuova partita**
  2. **Unirsi ad una partita esistente** (solo se non è già iniziata)

---

## Configurazione Partita

### Chi Crea la Partita Sceglie:

#### 1. Categorie
- Seleziona **N categorie** da quelle predefinite
- Servono per generare la parola random tramite **OpenAI** (chiave API già disponibile)

#### 2. Impostazioni Partita
- **Numero massimo di partecipanti**
- **Numero di turni** prima di finire la partita OPPURE **partita infinita** (che viene chiusa con il benestare di tutti i partecipanti)
- **L'impostore può essere il primo del turno?** (Sì/No)
- **L'impostore può visualizzare una parola simile?** (Sì/No) - per avere un aiuto

---

## Flusso di Gioco

### 1. Avvio Partita
Una volta configurata, l'utente che ha creato la partita **la fa partire**.

### 2. Selezione Impostore
Il sistema seleziona in modo **randomico** chi dei giocatori è l'impostore.
- Il giocatore che è l'impostore **deve sapere di esserlo**
- **Interfaccia**: prevedere un **segnale visivo evidente** che indichi al giocatore che è lui l'impostore

### 3. Generazione Parola (OpenAI)
Il sistema utilizza **OpenAI** per creare una parola a caso utilizzando le **categorie selezionate** durante la creazione della partita.

#### Visualizzazione Parola:
- **Giocatori NON impostori**: vedono la parola generata
- **Impostore**:
  - Se l'impostazione "parola simile" è attiva → vede una **parola collegata** (es: parola = "Cane" → impostore vede "4 zampe")
  - Se non attiva → non vede nulla

**Importante**: Chiedere all'LLM di generare:
- La parola random
- Una parola collegata (se necessario per l'impostore)

### 4. Selezione Primo Giocatore
Il sistema sceglie il giocatore che deve partire, tenendo conto delle opzioni della partita (se l'impostore può essere il primo o no).

### 5. Turni di Gioco

#### Meccanica:
Ogni giocatore **a turno** deve scrivere nella **chat condivisa** una parola che è collegata con quella scelta randomicamente.

#### Scopo:
- **Giocatori NON impostori**: cercano di scoprire chi è l'impostore
  - Vedono la parola → possono scrivere facilmente una parola collegata
- **Impostore**: non vede la parola → deve capire dagli altri giocatori di quale parola stanno parlando

#### Validazione (OpenAI/LLM):
- Controllare via LLM la parola scritta dal giocatore
- Passare al LLM: parola generata + parola del giocatore
- Verificare se è **veramente collegata**
- **Scopo**: evitare che i giocatori non impostori dicano parole che non hanno nulla a che fare con quella generata

---

## Fine Partita

### Condizioni di Fine
La partita finisce quando:
1. Sono finite le **manche** (se configurato)
2. **Tutti gli utenti sono d'accordo** a finirla (se partita infinita)

### Votazione
Viene richiesto ai giocatori di **scegliere chi è l'impostore**.

#### Interfaccia Votazione:
- La scelta dei giocatori è **visibile a tutti**
- Creare un'interfaccia che permette a tutti di vedere cosa hanno selezionato gli altri

#### Meccanica del Voto:
- **Anche l'impostore vota** ma il suo voto **non viene considerato**
- Serve per permettere all'impostore di fare **bluff**

### Determinazione Vincitore

#### Caso 1: Impostore NON Individuato
- I giocatori hanno scelto un impostore **diverso** da quello vero
- **L'impostore ha vinto**
- Il giocatore che ha creato la partita può farne partire una nuova

#### Caso 2: Impostore Individuato Correttamente
- I giocatori hanno **tutti scelto l'impostore giusto**
- Viene chiesto **all'impostore di scrivere la parola** che lui pensa sia quella random
  - **Se la indovina** → l'impostore **vince**
  - **Se non la indovina** → l'impostore **perde** (gli altri giocatori vincono)

---

## Tracking e Sessioni

### Sessione di Gioco
Una **sessione** comprende:
- Tutte le partite giocate dagli **stessi giocatori**
- A partire dalla **prima partita**
- A terminare quando **chi ha creato la partita decide di terminare il gioco**

### Tracciamento
Il sistema deve tenere traccia di:
- **Vittorie** all'interno della sessione
- **Sconfitte** all'interno della sessione

---

## Stack Tecnologico Scelto

### Frontend
- **Blazor WebAssembly (WASM)**
  - Permette di scrivere tutto in C#
  - Gira completamente nel browser
  - Migliore per dispositivi mobili con connessioni instabili
  - Lo stato UI rimane nel browser anche se SignalR si disconnette

### Backend
- **ASP.NET Core Web API**
- **SignalR Hubs** (per comunicazione real-time)
  - Chat condivisa
  - Aggiornamenti turni
  - Votazioni
  - Sincronizzazione stato partita

### Persistenza
- **Azure Table Storage**
  - Veloce e semplice
  - Ideale per questo tipo di dati (non servono relazioni complesse SQL)
  - Da decidere cosa salvare:
    - Partite completate (storico)
    - Statistiche per nickname (vittorie/sconfitte)
    - Le partite in corso si tengono in memoria server-side

### AI/LLM
- **OpenAI API** (chiave già disponibile)
  - Generazione parola random per categorie
  - Generazione parola simile per impostore (opzionale)
  - Validazione parole scritte dai giocatori

### Deployment
- **Azure App Service**

### Autenticazione
- **NO autenticazione completa**
- L'utente sceglie un **nickname temporaneo** e gioca
- Non serve registrazione/login

---

## Architettura Proposta

### Struttura Soluzione
```
Impostor.sln
├── Impostor.Server (ASP.NET Core Web API + SignalR)
│   ├── Controllers/
│   ├── Hubs/
│   │   └── GameHub.cs (SignalR Hub per real-time)
│   ├── Services/
│   │   ├── OpenAIService.cs (integrazione OpenAI)
│   │   ├── GameService.cs (logica di gioco)
│   │   └── StorageService.cs (Azure Table Storage)
│   ├── Models/
│   │   ├── Game.cs
│   │   ├── Player.cs
│   │   ├── GameSettings.cs
│   │   └── Turn.cs
│   └── Program.cs
│
└── Impostor.Client (Blazor WebAssembly)
    ├── Pages/
    │   ├── Index.razor (home/nickname)
    │   ├── Lobby.razor (crea/unisci partita)
    │   ├── GameSetup.razor (configurazione partita)
    │   ├── Game.razor (gioco principale)
    │   └── Results.razor (risultati finali)
    ├── Shared/
    │   ├── Chat.razor
    │   ├── PlayerList.razor
    │   └── VotingPanel.razor
    ├── Services/
    │   └── GameHubService.cs (client SignalR)
    └── Program.cs
```

### Flusso Dati Real-Time (SignalR)

#### Client → Server
- `CreateGame(settings)` - Crea nuova partita
- `JoinGame(gameId, nickname)` - Unisciti a partita
- `StartGame(gameId)` - Avvia partita
- `SubmitWord(gameId, word)` - Invia parola durante turno
- `Vote(gameId, playerToVote)` - Voto finale
- `GuessWord(gameId, word)` - Impostore prova a indovinare

#### Server → Client
- `GameCreated(gameId)` - Partita creata
- `PlayerJoined(player)` - Nuovo giocatore
- `GameStarted(isImpostor, word)` - Partita iniziata
- `TurnChanged(currentPlayer)` - Cambio turno
- `WordSubmitted(player, word, isValid)` - Parola validata
- `VotingStarted()` - Inizia votazione
- `VoteReceived(player, votedPlayer)` - Voto ricevuto
- `GameEnded(winner, statistics)` - Partita finita

### Azure Table Storage - Schema

#### Tabella: GameSessions
- **PartitionKey**: SessionId (GUID)
- **RowKey**: GameNumber (incrementale)
- Players (JSON array)
- Winner
- ImpostorNickname
- GeneratedWord
- Timestamp

#### Tabella: PlayerStatistics
- **PartitionKey**: Nickname
- **RowKey**: SessionId
- Wins
- Losses
- GamesPlayed

---

## Requisiti Funzionali Dettagliati

### 1. Lobby
- [ ] Inserimento nickname
- [ ] Visualizzazione partite disponibili (non ancora iniziate)
- [ ] Creazione nuova partita
- [ ] Unione a partita esistente

### 2. Configurazione Partita (Creator)
- [ ] Selezione categorie (multi-select)
- [ ] Numero max partecipanti (slider/input)
- [ ] Numero turni o infinito (toggle + input)
- [ ] Impostore può essere primo (toggle)
- [ ] Impostore vede parola simile (toggle)

### 3. Area Attesa (Pre-Start)
- [ ] Lista giocatori connessi (real-time)
- [ ] Pulsante "Avvia Partita" (solo per creator)
- [ ] Indicatore "Pronto" per ogni giocatore

### 4. Schermata Gioco Principale
- [ ] **Indicatore ruolo**: Banner evidente se sei l'impostore
- [ ] **Parola generata**: Visibile solo ai non-impostori (o parola simile per impostore se configurato)
- [ ] **Lista giocatori** con indicatore del turno corrente
- [ ] **Chat condivisa** con storico parole
- [ ] **Input parola** (solo quando è il proprio turno)
- [ ] **Validazione feedback** (✓ o ✗ dopo invio parola)
- [ ] **Contatore turni rimanenti** (se configurato)

### 5. Votazione
- [ ] **Pannello votazione** con lista giocatori
- [ ] **Selezione** del giocatore sospetto
- [ ] **Visualizzazione voti** in tempo reale di tutti
- [ ] **Conferma voto** (non modificabile dopo invio)

### 6. Schermata Finale
- [ ] **Rivelazione impostore** (chi era veramente)
- [ ] **Risultato votazione** (chi hanno votato)
- [ ] **Tentativo indovinare parola** (se impostore individuato)
- [ ] **Vincitore della partita**
- [ ] **Statistiche sessione** (vittorie/sconfitte totali)
- [ ] **Pulsante nuova partita** (solo per creator)
- [ ] **Pulsante termina sessione**

---

## Integrazioni OpenAI

### 1. Generazione Parola Random
```csharp
// Prompt per OpenAI
"Generate una parola random appartenente a una di queste categorie: {categorie}.
Rispondi SOLO con la parola, senza altre spiegazioni."
```

### 2. Generazione Parola Simile (Opzionale)
```csharp
// Prompt per OpenAI
"La parola principale è: {parola}.
Genera una parola o frase breve (max 3 parole) che sia collegata/simile ma non uguale.
Esempio: se la parola è 'Cane', potresti dire '4 zampe' o 'animale domestico'.
Rispondi SOLO con la parola/frase simile."
```

### 3. Validazione Parola Giocatore
```csharp
// Prompt per OpenAI
"La parola target è: {parolaGenerata}.
Un giocatore ha scritto: {parolaGiocatore}.
La parola del giocatore è collegata/correlata alla parola target?
Rispondi SOLO con 'SI' o 'NO'."
```

---

## Note Implementative

### Gestione Stato Partite
- Le **partite in corso** si tengono in **memoria server-side** (Dictionary o Cache)
- Quando la partita finisce → salva in Azure Table Storage
- Se il server si riavvia → le partite in corso si perdono (acceptable per un gioco)

### Gestione Disconnessioni
- SignalR gestisce automaticamente le disconnessioni
- Implementare logica di **riconnessione automatica** client-side
- Se un giocatore si disconnette durante la partita:
  - Opzione 1: Mettere in pausa e attendere riconnessione (max 60 secondi)
  - Opzione 2: Continuare senza di lui (auto-voto random)

### Mobile Optimization
- Blazor WASM funziona bene su mobile browser
- UI **mobile-first** con design responsive
- Testare su Chrome/Safari mobile

### Sicurezza
- Validazione input lato server (lunghezza nickname, parole offensive)
- Rate limiting per API OpenAI
- SignalR authentication via connectionId (no JWT necessario, solo nickname)

---

## Prossimi Passi

1. **Setup Progetto**
   - Creare soluzione Blazor WASM hosted
   - Configurare SignalR in Server e Client
   - Setup Azure Table Storage SDK

2. **Implementazione Core**
   - Modelli dati (Game, Player, Turn, etc.)
   - GameService (logica di gioco)
   - GameHub (SignalR endpoints)

3. **Integrazione OpenAI**
   - OpenAIService con i 3 metodi principali
   - Gestione rate limiting e errori

4. **UI Blazor**
   - Componenti riusabili
   - Pagine principali
   - Styling mobile-first

5. **Testing**
   - Test unitari per GameService
   - Test E2E per flusso completo

6. **Deployment Azure**
   - App Service configuration
   - Table Storage setup
   - Environment variables (OpenAI key)

---

## Domande Aperte da Risolvere

- [ ] Categorie predefinite: quali inserire inizialmente? (es: Animali, Città, Professioni, Oggetti, Sport, etc.)
- [ ] Gestione disconnessioni: pausa o continua?
- [ ] Lingua: solo italiano o multilingua?
- [ ] Limiti: max giocatori per partita? Max partite contemporanee?
- [ ] Moderazione: filtro parole offensive tramite OpenAI moderation API?

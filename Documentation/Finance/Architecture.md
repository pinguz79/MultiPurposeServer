# Finance — Architettura iniziale

> **Stato: Alpha.0 — in consolidamento.**

## Accantonamenti — 9 dicembre 2026

Gli [accantonamenti](Accantonamenti.md) aggiungono una configurazione opzionale uno-a-uno al conto,
con fotografia iniziale e quote mensili a decorrenza variabile. Le API dedicate e la home espongono il saldo
reale dei soli confermati; il dettaglio mensile espone separatamente la proiezione che include i non confermati.
Entrambi ignorano nel calcolo lo storico già compreso nella fotografia. Il client desktop permette la
configurazione e mostra i fondi separati dalla liquidità. Nuova migrazione additiva; nessun trasferimento automatico.

## Mobile - 16 ottobre 2026

Il primo blocco [Finance Mobile](Mobile.md) separa il trasporto HTTP condiviso MPS
dal client API Finance e dall'app MAUI/XAML. La home mobile è di sola lettura;
il desktop e i contratti server non sono modificati da questa estrazione iniziale.

## Estensione approvata il 2 ottobre 2026 — API implementate localmente

La specifica [Trasferimenti e gruppi di movimenti](Trasferimenti.md) introduce un gruppo opzionale
per Movimento al posto delle correlazioni fra coppie precedentemente progettate. Restano invariate
le correlazioni fra Pianificazioni. Creazione del trasferimento, conferma del gruppo, aggiornamenti
selezionati dei correlati e cancellazione selettiva usano confini atomici orchestrati dal
Controller tramite Shared.Persistence, senza operazioni annidate. La revisione approvata il
4 dicembre 2026 sostituisce il precedente flusso in due fasi: proposta e scelta A/B/C precedono
ogni scrittura; la modifica iniziale e tutti i correlati selezionati vengono applicati insieme.
Le API di gruppo e la UI assistita sono implementate localmente. L'estensione alle
occorrenze pianificate richiede preview di impatto e un nuovo comando atomico con ambito esplicito;
confermati e serie non selezionate restano invariati. Dettagli e limiti attuali in Trasferimenti.
La conferma include membri futuri, preserva le date, congela i valori e rimuove gruppo e collegamenti
operativi alle Pianificazioni. Le GET non effettuano scritture. Route e DTO sono descritti nella
specifica Trasferimenti; la GUI di modifica assistita richiede il rilascio coordinato del nuovo server.

## 1. Scopo

Il prossimo slice [Finanziamenti](Finanziamenti.md) ha perimetro funzionale approvato il 1 ottobre 2026:
API di creazione/modifica/chiusura, piano calcolato e desktop di consultazione con gestione dei riallineamenti.
Non è ancora implementato; route, DTO e dettagli di validazione restano da definire prima dello sviluppo.

Questo documento definisce progressivamente l'architettura iniziale del dominio Finance e i primi sei vertical slice implementativi. Le regole funzionali restano autorevoli in `Domain.md` e `DomainModel.md`.

## 2. Struttura iniziale

Finance viene introdotto mediante tre progetti:

- `MultiPurposeServer.Domain.Finance.Api`;
- `MultiPurposeServer.Domain.Finance.Contracts`;
- `MultiPurposeServer.Domain.Finance.DataModel`.

Service e Repository rimangono inizialmente in `Finance.Api`, separati mediante folder e namespace. `Finance.BusinessModel` non viene introdotto finché le Entity EF rappresentano adeguatamente anche i dati di business.

Il dominio usa lazy loading come regola architetturale. Eventuali deroghe richiedono una necessità concreta di performance.

Finance usa `MultiPurposeServer.Shared.Persistence` per il lifecycle di Operation, transazioni e checkpoint. Il Controller orchestra l'operazione applicativa e apre una Operation soltanto quando necessaria.

## 3. Primo vertical slice — Anagrafica Conti end-to-end

Il primo vertical slice attraversa Finance.Desktop, Contracts, Controller, Service, Repository, Data Model e persistenza mediante l'anagrafica dei Conti.

Comprende:

- creazione e modifica della configurazione di un Conto tramite BackEnd;
- elenco e dettaglio dei Conti tramite FrontEnd;
- lettura della configurazione completa tramite BackEnd;
- visualizzazione dello stato dei Conti nella home di Finance.Desktop;
- creazione di un Conto da Finance.Desktop e aggiornamento immediato della home.

Il secondo vertical slice estende lo stesso percorso end-to-end con la navigazione dai Conti all'elenco dei
Movimenti e con le API Bulk di creazione e aggiornamento necessarie a popolare e bonificare i dati. Finance.Desktop
rimane di sola consultazione per i Movimenti: non comprende UI Bulk, modifica dei dati anagrafici dei Conti o CRUD
puntuale sui Movimenti. Contratti, comportamento della UI, ordinamento, criteri di consultazione e strategie Bulk
vengono consolidati prima dell'implementazione. Pianificazioni, formule dinamiche e proiezioni ulteriori restano fuori
perimetro; il Movimento usa già il Contract definitivo `Formula`, limitato in questo slice alle sole costanti.

Nella home di Finance.Desktop, il clic singolo su una card seleziona il Conto e rende visibile la selezione mediante
un diverso colore di sfondo. Il doppio clic apre l'elenco dei Movimenti del Conto. Un comando equivalente nel menu
contestuale della card rende la navigazione disponibile anche senza conoscere la gesture del doppio clic.

L'elenco dei Movimenti viene mostrato nella finestra principale al posto della home e dispone di un comando
esplicito per tornare all'elenco dei Conti. Il secondo vertical slice non apre finestre di dettaglio separate. La
possibilità di mantenere aperti e affiancare più Conti viene rinviata finché non emergerà un'esigenza concreta di
confronto simultaneo.

I Movimenti sono ordinati dal più antico al più recente. La UI li presenta come un'unica sequenza cronologica,
raggruppata visivamente per mese mediante separatori espliciti che riportano mese e anno. Il raggruppamento riprende
la scansione mensile del foglio di calcolo preesistente senza trasferire nel client il vincolo di una pagina o scheda
separata per ogni mese.

All'interno della sequenza, la UI distingue in modo immediato i Movimenti passati, quelli del giorno corrente e quelli
futuri. La distinzione deriva dalla data del Movimento valutata nel fuso `Europe/Rome` e non modifica la natura o lo
stato persistito del Movimento. Il giorno corrente deve avere un'evidenza dedicata; passato e futuro devono restare
riconoscibili anche senza affidarsi esclusivamente al colore, così da preservare leggibilità e accessibilità. I
dettagli grafici vengono verificati sulla prima implementazione, mantenendo come riferimento una presentazione più
neutra per lo storico e una separazione esplicita per la parte previsionale.

La colorazione interessa l'intera riga: il futuro mantiene lo sfondo bianco, il passato usa un colore tenue e il
giorno corrente un colore più evidente. Passato e giorno corrente adottano due intensità della stessa tonalità
azzurra, senza riprendere l'arancione del foglio Excel originario. Non viene aggiunta una legenda permanente, perché ordine e data rendono già
comprensibile la separazione. Se il mese selezionato non contiene Movimenti, il relativo separatore resta visibile
con il messaggio `Nessun movimento nel mese`, mentre il contesto laterale continua a essere mostrato.

Ogni sezione mensile può essere collassata ed espansa agendo sulla relativa intestazione. Lo stato è locale alla
vista corrente e non viene persistito. Gli importi negativi dei Movimenti sono evidenziati in rosso; un importo pari
a zero viene mostrato come `-`, così da rendere immediatamente riconoscibili i placeholder senza alterarne il valore.

Il selettore della timeline opera per mese e anno e consente la traslazione al periodo precedente o successivo; non
espone un intervallo arbitrario `dal/al`. All'apertura del mese corrente il client porta in vista i Movimenti di oggi,
oppure il primo Movimento futuro e, in loro assenza, l'ultimo passato. Per un mese differente porta in vista il primo
Movimento del mese selezionato.

La cancellazione del Conto è esclusa dal vertical slice e dalla V1 perché non risponde a un'esigenza operativa prevista. Un'eventuale introduzione futura richiederà una specifica esplicita e non viene anticipata mediante endpoint o comportamenti impliciti.

### 3.1 Contratti dei Conti

`CreateContoRequest` richiede:

- `Name`;
- `DisplayName`;
- `InitialBalance`, valorizzato esplicitamente anche quando è `0`.

`Name` è un identificatore tecnico univoco senza distinzione di casing e persistito in PascalCase. Deve iniziare con una lettera e contenere soltanto lettere e numeri; spazi e separatori accettabili in input vengono normalizzati prima della validazione e della persistenza.

`UpdateContoRequest` espone come nullable `Name`, `DisplayName` e `InitialBalance`. `null` significa non modificare il campo e almeno un campo deve essere valorizzato. Un `Name` presente viene normalizzato e deve rispettare le stesse regole della creazione; il cambio viene rifiutato con `409 Conflict` quando il valore normalizzato appartiene già a un altro Conto. Un `DisplayName` presente non può essere vuoto o composto soltanto da spazi.

Nel perimetro attuale, privo di Formule dinamiche persistite, la modifica di `Name` aggiorna soltanto il Conto. Quando verranno introdotte Formule che referenziano Conti, il rename dovrà diventare un'operazione coordinata e atomica che aggiorna anche tutti i riferimenti interessati; non sarà ammesso lasciare Formule persistite con il precedente identificatore.

Gli importi ricevuti dai Contract devono essere già espressi al centesimo. Un valore con più di due cifre decimali è invalido e produce `400 Bad Request`: il server non corregge implicitamente un input monetario ambiguo. I calcoli interni che possono generare frazioni di centesimo applicano invece `MidpointRounding.AwayFromZero` dopo ogni singola operazione, secondo la semantica definita in `Domain.md`.

Contract, API, servizi ed Entity rappresentano gli importi in euro mediante `decimal`. Il solo confine di persistenza converte ogni importo nei centesimi interi corrispondenti: EF Core moltiplica per `100` in scrittura, persiste un `INTEGER` SQLite e divide per `100` in lettura. Client e livelli applicativi non applicano conversioni compensative e non conoscono la rappresentazione fisica in unità minori.

Il FrontEnd usa `ContoDto`, composto da `Id`, `Name`, `DisplayName` e `Balance`. Il BackEnd usa `ContoConfigurationDto`, che aggiunge `InitialBalance` per consentire consultazione e modifica della configurazione.

L'elenco FrontEnd viene ordinato per `DisplayName` senza distinzione fra maiuscole e minuscole e, in caso di omonimia, per `Name`, così da garantire un risultato deterministico senza introdurre un ordinamento funzionale persistito.

L'eventuale Conto principale evidenziato nella home è una preferenza di layout del singolo client, non una classificazione del dominio. Quando la selezione verrà introdotta, il client potrà conservarne localmente l'identificativo insieme alle altre preferenze della home; Finance non persiste sul Conto priorità, posizione o rilevanza grafica. Una preferenza assente o riferita a un Conto non più disponibile viene gestita dal client mediante il proprio fallback di presentazione.

### 3.2 Route

Il vertical slice espone:

```text
POST  /Finance/BackEnd/Conto
PATCH /Finance/BackEnd/Conto/{contoId}
GET   /Finance/BackEnd/Conto/{contoId}
GET   /Finance/FrontEnd/Conto/{contoId}
GET   /Finance/FrontEnd/Conto/List
```

Le route seguono la convenzione MPS consolidata in `../Architecture/ApiArchitecture.md`: `List` identifica
esplicitamente una collection, mentre la creazione usa `POST` sulla risorsa senza aggiungere l'Action `Create`.

La creazione restituisce `201 Created`; aggiornamenti e letture riuscite restituiscono `200 OK`. Un identificativo inesistente produce `404 Not Found`, un `Name` sintatticamente invalido produce `400 Bad Request` e un `Name` già esistente produce `409 Conflict` anche quando differisce soltanto per casing.

Creazione e aggiornamento restituiscono `ContoConfigurationDto`, includendo i valori normalizzati dal server.

### 3.3 Saldo iniziale nella timeline

`InitialBalance` rimane atemporale nel modello e nel calcolo. Nella timeline la UI rappresenta `OpeningBalance` come
una riga virtuale `Saldo precedente`, datata il giorno antecedente a `From`, esclusivamente espositiva. La riga non
viene persistita, non fa parte di `Items` e non partecipa autonomamente al calcolo del saldo. La data visualizzata
mantiene la natura indicativa attribuita alle date dei Movimenti storici e garantisce che la voce preceda
temporalmente il range realmente consultato.

### 3.4 Modello e Contracts dei Movimenti

`Movimento` persiste `Id`, `ContoId`, `Date`, `Description` e `Formula`. `Date` usa `DateOnly`; passato e futuro sono
entrambi validi e gli importi pari a zero sono ammessi, anche come placeholder di ricorrenze che non producono un
effetto economico in una specifica occorrenza. `Description` è obbligatoria e normalizzata, senza limite applicativo
iniziale di lunghezza. Non esistono vincoli di unicità sulla combinazione dei dati funzionali: due Movimenti identici
restano entità distinte e valide.

Le Request di creazione e aggiornamento espongono direttamente `Formula` come stringa. Nel secondo vertical slice il
validatore ammette soltanto formule costanti, ma il Contract non dovrà cambiare quando verranno introdotti riferimenti
e operatori. La normalizzazione Finance produce una costante monetaria italiana canonica equivalente al formato
Excel `#.##0,00`: inserisce i separatori delle migliaia, mantiene sempre due decimali, accetta `.` o `,` come
separatore decimale in assenza di raggruppamento e rimuove un eventuale segno `+`; il segno `-` viene conservato.
La forma inglese raggruppata `1,234.56`, la notazione scientifica, i simboli di valuta e le parentesi contabili sono
invalidi. Per esempio `34800`, `3480.5` e `3.480,50` vengono normalizzati rispettivamente in `34.800,00`,
`3.480,50` e `3.480,50`.

Il normalizzatore delle future formule dinamiche risolverà i riferimenti senza distinzione di casing e userà nella
forma persistita il camelCase canonico delle Voci ricorrenti, dei Conti e dei Parametri del Conto. Un riferimento sconosciuto
rimane invariato durante la normalizzazione ed è rifiutato dalla validazione successiva. Nel presente slice qualsiasi
formula non costante viene rifiutata come funzionalità non ancora supportata.

Il FrontEnd espone `MovimentoDto`, composto da `Id`, `Date`, `Description`, `Amount` valutato e `BalanceAfter`. Il
BackEnd usa `MovimentoConfigurationDto`, composto da `Id`, `Date`, `Description`, `Formula` e `ContoName`.
`Amount` e `BalanceAfter` sono dati calcolati della timeline e non vengono persistiti nel Movimento.

### 3.5 Consultazione mensile dei Movimenti

La timeline è esposta mediante:

```text
GET /Finance/FrontEnd/Conto/{contoName}/Movimento/List?month={month}&year={year}
```

`contoName` identifica il Conto mediante la chiave logica immutabile ed è risolto senza distinzione di casing; la
risposta restituisce sempre il `Name` canonico. `month` e `year` sono opzionali indipendentemente: ogni parametro
mancante assume la relativa componente della data corrente in `Europe/Rome`; un mese esterno a `1..12` produce
`400 Bad Request` e un Conto inesistente produce `404 Not Found`.

La risposta `ContoMovimentiDto` contiene `Conto`, `SelectedMonth`, `SelectedYear`, `From`, `To`, `OpeningBalance`,
`ClosingBalance` e `Items`. `Items` è un `IReadOnlyList<MovimentoDto>` e garantisce data crescente, confermati prima
dei non confermati a parità di data e infine `Id` crescente. La stessa regola vale per la consultazione a cicli;
i saldi progressivi vengono calcolati dal server nello stesso ordine mostrato dal client;
l'ordine nello stesso giorno non possiede semantica di dominio e l'Id costituisce soltanto il tie-breaker stabile.
`From` e `To` sono inclusivi e descrivono il range effettivamente restituito.

Il mese selezionato viene incluso per intero. Sul lato precedente la consultazione include almeno il mese precedente
e, se prima dell'inizio del mese selezionato non raggiunge `15` Movimenti, estende il range all'indietro fino alla
soglia. Sul lato successivo applica simmetricamente il mese seguente e almeno `15` Movimenti dopo la fine del mese
selezionato. Tutti i Movimenti che condividono la data dell'elemento di soglia vengono inclusi; in assenza di dati
sufficienti vengono restituiti tutti quelli disponibili. La soglia rimane temporaneamente cablata come registrato in
`TD-0012`.

`OpeningBalance` è il saldo immediatamente precedente a `From`; `BalanceAfter` è il saldo successivo al Movimento;
`ClosingBalance` è il saldo dopo tutti i Movimenti con Data fino a `To`. In assenza di Movimenti nell'intervallo,
`OpeningBalance` e `ClosingBalance` coincidono. `Conto.Balance` rappresenta invece il saldo alla data corrente e
include tutti i Movimenti con `Date <= oggi`.

La riga espositiva `Saldo precedente` viene costruita dal client usando `OpeningBalance` e non fa parte di `Items`.
Il server carica in un'unica query i Movimenti necessari fino a `To`, li valuta una sola volta in memoria partendo
da `InitialBalance` e restituisce soltanto quelli compresi nel range effettivo. Non viene persistito un saldo
calcolato, che diverrebbe obsoleto al variare delle future formule dinamiche.

Se una Formula non è valutabile, la consultazione e ogni altra API che deve produrre `Conto.Balance` restituiscono
`422 Unprocessable Entity` e non espongono saldi parziali come validi. L'errore identifica `MovimentoId`, `Date`,
`Description`, `Formula`, codice e messaggio della causa anche quando il Movimento responsabile precede `From` e
viene incontrato durante il calcolo di `OpeningBalance`. Una futura risposta parziale fino all'errore richiederà una
change request esplicita.

La tabella dei Movimenti dispone di un indice composto `ContoId, Date, Id`, coerente con filtro e ordinamento della
timeline.

### 3.6 Operazioni Bulk sui Movimenti

Il secondo vertical slice espone:

```text
POST  /Finance/BackEnd/Bulk/Conto/{contoName}/Movimento/Create
PATCH /Finance/BackEnd/Bulk/Movimento/Update
```

La create opera su un singolo Conto identificato dalla chiave logica nella route. Ogni item contiene `RequestId`
intero positivo, univoco nel payload e non persistito, `Date`, `Description` e `Formula`. La update può attraversare
più Conti perché ogni item è identificato dal `Movimento.Id` e contiene come nullable `Date`, `Description` e
`Formula`; almeno uno deve essere valorizzato. Le liste sono obbligatorie e non vuote, ma non hanno un limite massimo
applicativo iniziale.

Le Bulk API adottano integralmente opzioni, esiti e strategie di Portfolio. Un contenitore invalido produce
`400 Bad Request`; una richiesta strutturalmente valida restituisce `200 OK` anche quando contiene item `Failed` o
`NotProcessed`. Con `StopOnFirstFailure`, gli elementi successivi al primo fallimento vengono restituiti nello stesso
ordine del payload con esito `NotProcessed`; con `EvaluateAll` ogni elemento viene valutato. `Index` e chiave
mantengono la corrispondenza ordinata con la richiesta: `RequestId` è la chiave della create, mentre `Id` è quella
della update.

Un `contoName` inesistente nella route della create invalida la risorsa padre comune e produce `404 Not Found` senza
avviare l'elaborazione. Un `Movimento.Id` inesistente nella update riguarda invece il solo item, viene classificato
come errore `Persistence` con codice `MovimentoNotFound` e segue la strategia di valutazione selezionata. Il risultato
riuscito usa `MovimentoConfigurationDto` e contiene la Formula normalizzata dal server.

### 3.7 Terzo vertical slice — Configurazione delle Voci ricorrenti

Il terzo vertical slice introduce la configurazione end-to-end delle Voci ricorrenti. Una Voce è un aggregato logico
formato da tutte le definizioni che condividono lo stesso `Nome`; ciascuna definizione persiste `Id`, `Nome`,
`DisplayName`, `Valore`, `CategoriaId`, `ValidoDa`, `ValidoA` e `Indice`. Nel presente slice `CategoriaId` rimane
sempre `null`. `Valore` è un `decimal` monetario espresso in euro e ammette al massimo due cifre decimali.

`Nome` segue le stesse regole del `Name` di Conto: viene normalizzato in PascalCase, deve iniziare con una lettera,
può contenere soltanto lettere e numeri ed è univoco senza distinzione di casing. `DisplayName` è obbligatorio e usa
la normalizzazione generale delle stringhe. Gli estremi temporali sono inclusivi, possono essere assenti e
`ValidoDa` non può essere successivo a `ValidoA`.

Le definizioni sono ordinate per `Indice`, sempre compatto da `0` a `n`; il valore più basso ha priorità maggiore.
La risoluzione a una data seleziona la prima definizione applicabile. Sovrapposizioni, intervalli coincidenti e
periodi scoperti sono validi. Una Voce deve contenere almeno una definizione. L'aggiunta a una Voce esistente copia
inizialmente tutti i campi della definizione meno prioritaria e inserisce la copia a indice `0`, senza imporre che
l'utente modifichi un valore prima di salvarla.

Il server espone:

```text
GET    /Finance/BackEnd/VoceRicorrente/List
GET    /Finance/BackEnd/VoceRicorrente/{nome}
POST   /Finance/BackEnd/VoceRicorrente
PATCH  /Finance/BackEnd/VoceRicorrente/{nome}
DELETE /Finance/BackEnd/VoceRicorrente/{nome}
POST   /Finance/BackEnd/Bulk/VoceRicorrente/Create
```

`POST` e `PATCH` ricevono l'aggregato completo. Nella modifica, un `Id` valorizzato identifica una definizione
esistente, un `Id` assente ne crea una nuova e una definizione persistita assente dal payload viene eliminata. Il
server applica atomicamente inserimenti, aggiornamenti, eliminazioni e riordino. Non vengono introdotti endpoint
puntuali per la singola definizione.

La Bulk Create adotta contratti, strategie ed esiti condivisi della pipeline Bulk MPS. Ogni item contiene
`RequestId`, `Nome` e la lista ordinata delle definizioni; l'ordine nel payload determina gli indici e il client non
li invia. Nomi normalizzati duplicati nello stesso payload invalidano l'intera richiesta prima dell'elaborazione.
Bulk Update e Bulk Delete restano fuori dal slice.

Finance.Desktop aggiunge `&Configurazione > &Voci ricorrenti`. La schermata usa un master-detail: il master presenta
una riga per `Nome`, il `DisplayName` della definizione a indice `0`, il periodo complessivo, il valore applicabile a
oggi e le azioni pianificazione, modifica ed eliminazione. L'azione di pianificazione viene collegata ma rimane
intenzionalmente senza comportamento in questo slice.

Il periodo complessivo usa il minimo `ValidoDa` e il massimo `ValidoA`; la presenza di un estremo aperto rende aperto
lo stesso lato dell'aggregato. La UI mostra `Sempre`, `Fino al gg/MM/aa`, `Dal gg/MM/aa` oppure
`gg/MM/aa – gg/MM/aa`. Il valore corrente è calcolato dal server usando la data odierna in `Europe/Rome`: `null`
indica assenza di copertura ed è visualizzato come `-`, mentre una definizione applicabile con valore zero è mostrata
come `0,00 €`.

La selezione master mostra il dettaglio ordinato con `DisplayName`, `Valore`, estremi temporali, comandi di riordino,
modifica ed eliminazione. Il primo `MoveUp` e l'ultimo `MoveDown` sono disabilitati; la cancellazione dell'ultima
definizione è consentita soltanto eliminando l'intera Voce dal master, previa conferma.

Il dialog completo di aggiunta e modifica lavora su una copia locale dell'aggregato: `Salva` applica tutte le
variazioni in modo atomico e `Annulla` le scarta. `Nome` è modificabile in creazione e read-only in modifica. La
singola definizione viene modificata in un dialog separato con `DisplayName`, `Valore` e due `DateTimePicker`
opzionali in formato italiano. Una nuova Voce parte con una definizione a indice `0`, valore `0,00`, estremi aperti
e `DisplayName` sincronizzato con `Nome` finché non viene modificato manualmente.

Sotto il dettaglio e nel dialog completo compare un grafico di copertura non in scala temporale. I confini sono
disposti a distanza uniforme, le righe seguono la priorità e distinguono copertura effettiva, porzioni oscurate e
definizioni completamente irraggiungibili. Il grafico si aggiorna sulle modifiche del draft e rende visibili anche
gli intervalli scoperti senza trasformarli in errori.

### 3.8 Quarto vertical slice — Formule dinamiche e Pianificazioni

La gestione API espone anche `GET /Finance/FrontEnd/Pianificazione/List?contoName=HelloBank`, dettaglio
`GET /Finance/FrontEnd/Pianificazione/{id}` e `DELETE /Finance/FrontEnd/Pianificazione/{id}?deleteMovimenti=true`.
Lista e dettaglio includono calendario e ID dei Movimenti ancora collegati. La DELETE restituisce 204, oppure
404 per un ID inesistente. Senza `deleteMovimenti=true` i Movimenti vengono conservati e scollegati; con true
vengono eliminati tutti quelli ancora collegati, incluse eventuali modifiche manuali: il parametro rappresenta
il consenso esplicito. I Movimenti già consolidati e scollegati non sono individuabili tramite la Pianificazione
e restano intatti. Le correlazioni vengono rimosse, ma non le altre Pianificazioni né la Periodicita condivisa.
Il Controller apre una Operation per rendere atomica l'operazione; il Repository invalida la cache per richiesta.
La GUI corrispondente è rinviata a BL-0058. Non sono necessarie migrazioni.

Il quarto vertical slice chiude il flusso `Voce ricorrente -> Pianificazione -> Movimenti`. L'azione di pianificazione
già presente nel master apre un dialog precompilato con formula `[nomeVoce]`, descrizione del Movimento derivata dal
`DisplayName`, descrizione della Pianificazione, Conto di destinazione obbligatorio, periodo di validità e ricorrenza
mensile. Formula e descrizioni restano modificabili; nessun Conto viene selezionato implicitamente.

`ValidoDa` parte dalla data corrente. `ValidoA` propone il 31 dicembre dell'anno corrente nei mesi da gennaio a
giugno e il 31 dicembre dell'anno successivo nei mesi da luglio a dicembre. Il giorno mensile segue inizialmente
`ValidoDa` e continua ad allinearsi alle sue modifiche finché l'utente non lo modifica esplicitamente; sono inoltre
disponibili intervallo mensile e modalità fine mese.

Il modello persistito implementa fin dall'inizio la struttura completa di `Periodicita`, comprendente frequenze
giornaliera, settimanale, mensile e annuale e i relativi parametri. Il dialog del quarto slice crea esclusivamente
Periodicita mensili. L'estensione successiva abilita anche la cadenza settimanale, con giorno della settimana e
intervallo intero positivo di N settimane. La prima occorrenza è il giorno scelto coincidente con o successivo a
`ValidFrom`; le successive distano esattamente `7 * N` giorni, fino a `ValidTo` incluso. Preview e creazione usano
lo stesso calendario, mantenendo formula e categoria ereditata dalla Voce ricorrente per ogni occorrenza.

Il contratto aggiunge `Frequency` (default `Mensile`, per compatibilità) e `DayOfWeek`. Per `Settimanale` il giorno
della settimana è obbligatorio, `DayOfMonth` deve essere null e `EndOfMonth` false; per `Mensile` non è ammesso
`DayOfWeek`. Le altre frequenze non sono ancora esposte dal flusso di creazione. La dialog mantiene Mensile come
default; la combo Cadenza si trova tra periodo e Categoria. Due pannelli sovrapposti mostrano alternativamente
Giorno/Fine mese oppure numero di settimane/giorno della settimana, conservando i valori al cambio di cadenza.
Non serve una migration.

Caso di regressione: Scuola Ballo su HelloBank, ogni quattro mercoledì dal 30/09/2026 al 30/06/2027, produce dieci
occorrenze: 30/09, 28/10, 25/11, 23/12/2026, 20/01, 17/02, 17/03, 14/04, 12/05 e 09/06/2027.

Una Periodicita equivalente già esistente può essere riutilizzata; le entità sono immutabili e
condivisibili.

Il server espone:

```text
POST /Finance/FrontEnd/Pianificazione/Preview
POST /Finance/FrontEnd/Pianificazione
```

La Preview è read-only e calcola lato server tutte le occorrenze comprese negli estremi inclusivi. Restituisce
Formula normalizzata, descrizione, numero di occorrenze, dipendenze individuate, validazione strutturale e, per ogni
data, valore nullable, stato `Valida`, `IntervalloScoperto` oppure `Errore` e relativi messaggi. Il dialog aggiorna
dinamicamente elenco e conteggio usando questa risposta.

L'assenza di una definizione temporale applicabile a una Voce ricorrente produce `0,00` e un warning non bloccante;
una definizione esplicita con valore zero è invece valida e non genera warning. Un errore dipendente dalla singola
data, come una divisione per zero, viene mostrato sulla relativa occorrenza ma non impedisce la creazione di una
Formula strutturalmente valida. Sintassi NCalc invalida, vocabolario non ammesso, riferimenti inesistenti o non ancora
supportati, cicli e risultati non monetari sono errori bloccanti.

Nel quarto slice il resolver supporta costanti, Voci ricorrenti, operatori aritmetici e funzioni `Min` e `Max`.
Riferimenti a Conti e Parametri del Conto restano semanticamente previsti, ma vengono rifiutati dalla validazione
finché il relativo modello non sarà implementato.

La creazione ripete la validazione senza affidarsi a fingerprint della Preview e considera autorevole lo stato
corrente. In un'unica Operation persiste Pianificazione, Periodicita necessaria e tutti i Movimenti, ciascuno con la
Formula dinamica e il collegamento operativo alla Pianificazione. La Categoria rimane fuori dal Contract e dai
Movimenti generati. La risposta `201 Created` ripropone il riepilogo della Preview e aggiunge l'Id della
Pianificazione e gli Id dei Movimenti creati, anche in presenza di warning o errori puntuali non bloccanti; gli errori
strutturali producono `400 Bad Request`.

Dopo il successo Finance.Desktop chiude il dialog, rimane nella schermata delle Voci ricorrenti e mostra un
riepilogo con nome, numero di Movimenti creati e numero di warning. Il vertical slice non comprende modifica,
eliminazione, rigenerazione, gestione dei conflitti o impact analysis.

La valutazione è esterna alle Entity. `IFormulaEvaluator` valida ed esegue la Formula alla data richiesta;
`IFormulaResolver` risolve i riferimenti di dominio. `ContoService` orchestra il calcolo del saldo attraverso questi
componenti. `Conto` e `Movimento` conservano stato e Formula, senza accedere alla persistenza o interpretare
direttamente le espressioni. NCalc è referenziato da `Finance.Api`, non da `Finance.DataModel`.

### 3.9 Quinto vertical slice — Categorie

Il quinto vertical slice introduce l'anagrafica piatta delle Categorie e la relativa classificazione di Voci
ricorrenti, Pianificazioni e Movimenti. Una Categoria persiste `Id`, `Nome` tecnico immutabile e `DisplayName`
modificabile. `Nome` segue la normalizzazione PascalCase e l'unicità case-insensitive già adottate per le altre
chiavi logiche Finance. L'associazione rimane opzionale in tutti i concetti classificabili.

Il BackEnd espone:

```text
GET    /Finance/BackEnd/Categoria/List
GET    /Finance/BackEnd/Categoria/{nome}
POST   /Finance/BackEnd/Categoria
PATCH  /Finance/BackEnd/Categoria/{nome}
DELETE /Finance/BackEnd/Categoria/{nome}
POST   /Finance/BackEnd/Bulk/Categoria/Create
PATCH  /Finance/BackEnd/Bulk/Categoria/Update
PATCH  /Finance/BackEnd/Movimento/{movimentoId}
```

La Bulk Create dei Movimenti accetta `CategoryName` opzionale in ogni item (`categoryName` nel JSON): identifica
una Categoria esistente tramite chiave logica e la assegna nello stesso salvataggio del movimento. Se omesso o
`null`, il movimento viene creato senza Categoria; i payload precedenti restano validi. Una Categoria inesistente
produce `CategoriaNotFound` sull'item, rispettando le strategie bulk `PartialSuccess` e `AllOrNothing`, senza
creare automaticamente categorie o lasciare un movimento privo dell'associazione richiesta.

La normale Bulk Update dei Movimenti viene estesa con `CategoryName` e `ClearCategory`. Il primo assegna la
Categoria identificata dalla chiave logica, il secondo rimuove l'associazione; sono mutuamente esclusivi. L'update
puntuale usa la stessa semantica dell'item bulk e la medesima logica applicativa, continuando a supportare anche
Data, Descrizione e Formula. Le richieste ricevono `CategoryName`; le risposte espongono invece un oggetto `Category`
nullable composto da `Name` e `DisplayName`.

La cancellazione di una Categoria inutilizzata è immediata. Se esistono riferimenti, la richiesta priva di conferma
restituisce `409 Conflict` con il numero di Voci ricorrenti, Pianificazioni e Movimenti interessati. Dopo conferma
esplicita, una singola Operation rimuove tutti i riferimenti e infine la Categoria. Le Pianificazioni che la usavano
in modalità esplicita passano a `Nessuna`, senza acquisire implicitamente l'eredità dalla Voce ricorrente.

Ogni definizione temporale di una Voce ricorrente può scegliere una Categoria differente. Il dialog di
Pianificazione propone `Ereditata dalla voce ricorrente` come default, `Nessuna categoria` e tutte le Categorie
esplicite. In modalità ereditata, ciascuna occorrenza usa la Categoria della definizione vincente alla propria data;
la Preview mostra la Categoria risolta oppure `-`. Una scelta esplicita sovrascrive invece tutte le occorrenze. La
Pianificazione conserva modalità e sorgente dell'eredità; i Movimenti ricevono una copia della Categoria risolta e
non vengono modificati da successive variazioni della Voce.

Finance.Desktop aggiunge `&Configurazione > &Categorie`, con griglia `Nome`, `DisplayName`, numero complessivo di
utilizzi e azioni di modifica ed eliminazione, oltre al comando `Nuova categoria...`. In modifica il Nome è
read-only. La conferma di eliminazione descrive separatamente gli elementi che perderanno la Categoria.

Il dialog della singola definizione di Voce ricorrente espone il selettore Categoria. La timeline dei Movimenti non
aggiunge colonne né modifica puntuale: la bonifica iniziale viene eseguita tramite il normale flusso Bulk Update. Una
futura resa grafica mediante icona, colore o tooltip e la modifica puntuale dalla GUI restano evoluzioni separate.

### 3.10 Sesto vertical slice — Parametri del Conto e carta a saldo

Il sesto vertical slice introduce la configurazione end-to-end dei Parametri del Conto e usa come primo caso concreto
un secondo Conto `HelloCard`, con `DisplayName` `Hello Card` e saldo iniziale zero. Il Conto rappresenta una carta a
saldo senza persistere un discriminatore `TipoConto`: le capacità cicliche emergono dalla presenza dei cinque
Parametri convenzionali `plafond`, `percentualeScoperto`, `chiusuraCiclo`, `addebito` e `ripristinoPlafond`.

Il BackEnd espone CRUD e Bulk per i Parametri appartenenti al Conto:

```text
GET    /Finance/BackEnd/Conto/{contoName}/Parametro/List
POST   /Finance/BackEnd/Conto/{contoName}/Parametro
PATCH  /Finance/BackEnd/Conto/{contoName}/Parametro/{parameterName}
DELETE /Finance/BackEnd/Conto/{contoName}/Parametro/{parameterName}
POST   /Finance/BackEnd/Bulk/Conto/{contoName}/Parametro
PATCH  /Finance/BackEnd/Bulk/Conto/{contoName}/Parametro/Update
```

Ogni gruppo di Parametri conserva Nome e Tipo immutabili, una lista ordinata di definizioni temporali e almeno una
definizione permanente. L'eliminazione dell'intero gruppo viene rifiutata se una Formula lo referenzia. Gli override
possono essere riordinati e rappresentati mediante lo stesso grafico di copertura usato dalle Voci ricorrenti.

Finance.Desktop aggiunge `&Configurazione > &Parametri conti`. La schermata seleziona il Conto e presenta una vista
master-detail generica con Nome, DisplayName, Tipo, valore corrente, copertura complessiva, definizioni temporali e
relative azioni. Importi, percentuali, interi e decimali usano controlli numerici coerenti; le percentuali sono
visualizzate in forma percentuale ma persistite come coefficienti.

La schermata espone `Configura carta a saldo...`. La dialog raccoglie plafond, percentuale di scoperto, giorni di
chiusura, addebito e ripristino, Conto di addebito e intervallo di Pianificazione. Propone 10%, 21, 5 e 6; il plafond
è obbligatorio e privo di default. `Pianifica dal` propone oggi e `Pianifica fino al` il 31 dicembre del decimo anno
successivo.

Il bootstrap viene orchestrato atomicamente dal BackEnd:

```text
POST /Finance/BackEnd/Conto/{contoName}/Configurazione/CartaASaldo
```

Il profilo revolving usa il distinto endpoint `POST /Finance/BackEnd/Conto/{contoName}/Configurazione/CartaRevolving`.
Contratto, parametri, atomicità e limiti del bootstrap sono descritti nella [specifica AmEx](AmexRevolving.md#api-di-configurazione).
L'operazione revolving è aperta e completata dal controller; i calcoli vengono verificati prima del commit.

La richiesta crea o aggiorna i cinque Parametri, crea la Categoria convenzionale `Tecnico` se assente, genera le
Pianificazioni `Addebito {DisplayName}` e `Ripristino plafond {DisplayName}` e persiste fra esse una correlazione
simmetrica. I Movimenti sul Conto di addebito usano come descrizione il `DisplayName` della carta, non hanno Categoria
e restano visibili; i Movimenti di ripristino usano la Categoria `Tecnico` e vengono nascosti nelle viste ordinarie.
Entrambe le serie usano `-[contoCarta.saldoUltimoCicloChiuso]`.

Il bootstrap è idempotente soltanto quando trova la coppia esatta attesa. Configurazioni parziali o incompatibili e
tentativi di cambiare l'intervallo di Pianificazioni già create producono `409 Conflict`; modifica, rigenerazione e
rinnovo delle Pianificazioni rimangono nella feature futura dedicata. La correlazione viene implementata nel modello
come coppia canonicalizzata, senza introdurre ancora impact analysis o propagazione automatica.

Il FrontEnd arricchisce `ContoDto` con un oggetto opzionale `CycleIndicators`. La card generica continua a mostrare
saldo e prima previsione negativa. Quando gli indicatori ciclici sono presenti, la card mostra invece speso nel ciclo,
plafond residuo, disponibilità comprensiva di scoperto e, soltanto quando differisce dallo speso corrente, l'importo
del ciclo chiuso in addebito. Il saldo matematico complessivo rimane disponibile al calcolo ma non viene visualizzato.

Il superamento corrente del plafond è arancione e il superamento di plafond più scoperto è rosso. La card mostra
inoltre la prima eccedenza futura del plafond in arancione e il primo superamento futuro del limite complessivo in
rosso. Una soglia già superata oggi non viene ripetuta come previsione; rimane possibile mostrare la prima violazione
della soglia successiva.

La navigazione della carta usa una timeline per ciclo:

```text
GET /Finance/FrontEnd/Conto/{contoName}/Ciclo/List?month=9&year=2026
```

Mese e anno identificano il mese di chiusura; se omessi indicano il ciclo contenente oggi. La risposta comprende il
ciclo selezionato e l'estensione adiacente necessaria alla soglia minima già usata dalla timeline. Ogni gruppo espone
intervallo, totale speso, Movimenti visibili e progressivo del ciclo dopo ciascun Movimento. I gruppi sono ordinati
dal più vecchio al più recente; il ciclo corrente parte espanso e gli altri collassati. I Movimenti `Tecnico` sono
esclusi dalla risposta FrontEnd e dai futuri riepiloghi di spesa, ma continuano a concorrere al saldo.

La chiusura di ciascun gruppo è la prima data di chiusura maggiore o uguale al suo inizio, non necessariamente
nel mese successivo. Con `ChiusuraCiclo = 31` ogni ciclo coincide con il mese solare; nei mesi più corti il giorno
viene limitato all'ultimo disponibile, incluso febbraio bisestile. I gruppi restano consecutivi e non sovrapposti,
anche quando una chiusura 28, 29 o 30 determina un inizio al primo del mese seguente.

La prima popolazione di `HelloCard` importa tutti i singoli acquisti e rimborsi dal 22 dicembre 2025. Il saldo iniziale
rimane zero. I ripristini storici dal 6 febbraio 2026 sono Movimenti negativi costanti; il ripristino concettuale nullo
del 6 gennaio non viene persistito. Gli addebiti già presenti su `HelloBank` vengono verificati ma non duplicati. Le
Formule dinamiche sono usate per le occorrenze non ancora consolidate.

### 3.11 Cache di valutazione per richiesta

`FormulaEvaluationCache` ha lifetime DI `Scoped`: ogni richiesta HTTP possiede una cache distinta, condivisa
tra i calcoli dei Conti coinvolti. Nessun risultato viene persistito o riutilizzato da richieste successive.
Le chiavi sono Formula e data di valutazione per il risultato completo (inclusa la segnalazione di intervallo
scoperto), Conto e data effettiva di chiusura per `SaldoUltimoCicloChiuso`. Movimenti diversi con la stessa Formula
e data possono condividere il risultato: attualmente la valutazione dipende solo da questi input e dai dati
Finance visibili nella richiesta. Eventuali futuri input impliciti richiederanno una revisione della chiave.

Si conservano solo risultati completati senza errori; il controllo dei riferimenti circolari rimane attivo.
La memoizzazione evita che ciascun ripristino rivaluti ricorsivamente tutti i ripristini precedenti: lo storico
di una chiusura viene letto una sola volta nella richiesta di consultazione. Non elimina tutte le scansioni
dello storico e non implica un costo complessivo lineare nel numero dei Movimenti.

I Repository invalidano la cache quando modificano dati, anche nelle operazioni con transazione aperta. Da quel
momento, per prudenza, i risultati vengono riutilizzati solo dentro la singola valutazione ricorsiva e non fra
valutazioni successive della stessa richiesta. Si aggiornano anche le cache di validazione e risoluzione dei
riferimenti. Questo evita risultati obsoleti attraverso commit, rollback e checkpoint, mantenendo comunque
la memoizzazione necessaria a impedire la crescita esponenziale durante un singolo calcolo.

I test coprono 120 cicli mensili, anche a importo zero, isolamento fra scope, riutilizzo dei risultati,
invalidazione dopo modifica di Movimenti, Voci ricorrenti e Parametri, e commit/rollback nella stessa richiesta.

### 3.12 Conferma selettiva dei Movimenti

`POST /Finance/BackEnd/Movimento/Consolida`, autenticata con la policy desktop, richiede il payload
`{ "ids": ["guid", "guid"] }`: conferma esclusivamente i Movimenti selezionati. La selezione deve essere
non vuota, senza duplicati o GUID vuoti. Gli identificativi inesistenti producono `404`; quelli già confermati
non vengono modificati. Non esiste più una variante senza payload che confermi automaticamente tutto il passato.

Il Controller apre una `Service.Operation`, che apre la transazione del Repository. Il Service legge i Movimenti
selezionati e valuta le Formule, comprese le dipendenze tra Conti risolte dall'evaluator. Tutte
le valutazioni terminano prima della prima modifica, preservando la cache e la coerenza dei dati utilizzati.
Il Repository sostituisce le Formule con costanti canoniche a due decimali e rimuove `PianificazioneId`.
Anche i Movimenti selezionati già costanti vengono scollegati quando ancora gestiti da una Pianificazione.
Il flag persistito `IsConfirmed` viene impostato a `true` per tutti i Movimenti selezionati, anche già costanti e
scollegati. Il solo cambio del flag conta come modifica nel risultato; una seconda esecuzione resta idempotente.
Non vengono modificati date, descrizioni, categorie, identità dei Movimenti o definizioni delle Pianificazioni.

Il Controller completa l'operazione solo dopo tutte le modifiche. Un errore di valutazione restituisce `422`
con `FormulaEvaluationErrorDto`; un errore di scrittura non lascia modifiche parziali. La risposta di successo
è `200` con `ConsolidamentoMovimentiDto.ConsolidatedCount`, numero dei Movimenti effettivamente modificati.
Ripetere la stessa selezione già confermata restituisce zero.

All'avvio Finance.Desktop legge i Conti e cerca i Movimenti non confermati con `Date <= oggi`, senza effettuare
scritture. Se presenti, propone di aprire la dialog di revisione. L'utente può confermare i selezionati,
modificare/spostare o eliminare una singola occorrenza, oppure chiudere e rimandare. La stessa dialog resta
disponibile dal menu Conti > Da confermare. Un errore nel controllo non impedisce la consultazione dei Conti.
I Movimenti non confermati continuano a partecipare ai saldi e vengono identificati nella timeline.

`GET /Finance/BackEnd/Movimento/List` usa `pendingOnly=true` di default; con `false` e i filtri facoltativi
`contoName`, `from`, `to` consente la gestione mensile del Conto. La risposta contiene stato, importo valutato
ed eventuale errore della Formula, così un Movimento non valutabile può comunque essere corretto o eliminato.
`POST /Finance/BackEnd/Movimento` crea un Movimento puntuale; la PATCH esistente supporta anche `IsConfirmed`.
`DELETE /Finance/BackEnd/Movimento/{id}` elimina solo quel Movimento, mai la Pianificazione o altre occorrenze.
Le modifiche puntuali sono transazionali. Confermare da PATCH congela l'importo e scollega la Pianificazione.

La PATCH accetta anche `ContoName` opzionale per spostare una singola occorrenza, dalla revisione o dalla normale
modifica. Data, descrizione, categoria, stato e legami restano invariati se non modificati esplicitamente;
la Pianificazione e le altre occorrenze non vengono spostate. La Formula ricevuta mantiene la convenzione
di segno del conto originale: il server ne inverte il segno se cambia la semantica conto corrente/carta,
preservando il significato spesa/accredito. Le formule di voci ricorrenti rimangono dinamiche.
Lo spostamento non conferma automaticamente: `IsConfirmed` resta una scelta esplicita, nella stessa transazione.
Movimenti tecnici, interessi/bollo/rimborsi, pedaggi e formule con parametri di conto non sono trasferibili;
il server restituisce un errore senza salvare modifiche parziali. Nei gruppi non è consentito scegliere
un conto già usato da un altro membro. Nessuna migrazione necessaria.

Dal menu del singolo Conto e dalla timeline si aprono Nuovo movimento e Gestisci movimenti. La dialog propone
confermato per date fino a oggi e non confermato per il futuro, con scelta modificabile. L'importo è numerico,
il segno è determinato da Spesa/Entrata e dalla semantica del Conto; la categoria è facoltativa. Modificare solo
data/descrizione/categoria conserva la Formula originale; modificare l'importo la sostituisce con una costante.
Il menu Conti ordina Nuovo conto, Da confermare, separatore ed elenco Conti. La revisione mantiene i checkbox
selezionati e la riga corrente per identificativo dopo una modifica. Il salvataggio dal dettaglio ricarica lo stesso
Conto e mese/ciclo senza tornare alla home. La dialog usa il profilo completo del Conto, anche quando aperta dalla
timeline: Spesa applica il segno negativo al conto corrente e positivo alle carte.
Al focus dell'importo viene selezionato l'intero testo, dopo l'elaborazione del click iniziale.
Nel campo importo il punto digitato (anche dal tastierino numerico) viene convertito nel separatore
decimale della cultura corrente prima del parsing: con formato italiano `11.9` diventa `11,90`,
non un importo con separatore delle migliaia. La virgola continua a essere accettata normalmente.
Il caricamento asincrono di conti, categorie e stazioni non sposta il focus dopo l'apertura delle dialog.
Le combobox consentono la ricerca per prefisso: caratteri digitati entro un secondo vengono concatenati,
senza distinzione di maiuscole o accenti; una pausa o il cambio di focus avvia una nuova ricerca.
Nella revisione, come nella timeline, il menu contestuale offre Modifica, Elimina e Conferma; doppio click
sinistro apre la modifica e click centrale conferma la sola riga cliccata. La colonna dei checkbox rimane
dedicata alla selezione multipla. Conferma non è disponibile per righe già confermate o non confermabili.
Le azioni concorrenti sono ignorate mentre una richiesta è in corso. La conferma dalla timeline chiama
direttamente la POST, che verifica atomicamente validità delle tariffe e correlazioni, senza una GET preliminare.
Le richieste di revisione e conferma hanno un limite di 30 secondi; non vengono ritentate automaticamente.
Le risposte di errore non JSON mostrano il codice HTTP anziché il contenuto HTML. In caso di errore o timeout
si invita ad aggiornare prima di riprovare, poiché la scrittura potrebbe essere già stata completata dal server.
Il DTO Conto espone `HasBillingCycle`, derivato dal parametro ChiusuraCiclo valido oggi, anche nelle
risposte timeline prive degli indicatori della home. La navigazione usa questa capacità (con fallback
agli indicatori per compatibilità); non deduce il raggruppamento dal nome del conto.
Nel dettaglio dei conti con AbilitaPedaggi il pulsante principale è Nuovo pedaggio e apre la dialog
dedicata; accanto resta disponibile Nuovo movimento per parcheggi, canoni e altre spese
non legate a una tratta. Entrambe le azioni sono disponibili anche dal menu del conto e
dal menu contestuale della card. I movimenti ordinari partecipano al saldo e al ciclo normalmente.

Server e client devono essere aggiornati insieme: il vecchio client effettua una POST senza selezione, ora
rifiutata senza scritture. Non occorre una nuova migration per lo step 2.

#### Introduzione della conferma selettiva: rilascio preparatorio

La migration `AddMovimentoConfirmation` aggiunge `Movimenti.IsConfirmed` non nullable con default database
`false`, applicato sia ai dati esistenti sia ai nuovi inserimenti. Non assegna conferme in base alla data durante
la migration. Il flag rappresenta uno stato del Movimento indipendente da Pianificazione e tipo di Formula.

Lo step 1 mantiene invariati endpoint, contratti e client: dopo il deploy del server e la migration automatica
all'avvio, il client esistente richiama il consolidamento e conferma tutto lo storico con `Date < oggi`.
I Movimenti di oggi e futuri restano non confermati. Prima dello step 2 occorre verificare in produzione che
il consolidamento sia completato correttamente e che una seconda chiamata senza variazioni restituisca zero.
Lo step 1 è stato eseguito e verificato con `ConsolidatedCount = 0` al secondo giro. Lo step 2 sostituisce
il comportamento preparatorio con la conferma selettiva e la gestione puntuale descritti sopra.

## 4. Finance.Desktop

Il vertical slice revolving AmEx ha calcolo, persistenza, API server e UI implementati; resta il collaudo operativo. La
[specifica consolidata](AmexRevolving.md) raccoglie parametri, calendario, interessi, dipendenze acicliche,
presentazione della home e casi empirici verificati dai test.

`Applications/Finance/Finance.Desktop` è un'applicazione Windows Forms su .NET 10 e costituisce il client principale del dominio. La scelta privilegia la manutenibilità diretta e non condiziona il futuro `Finance.Mobile`, che rimane un client separato con superficie funzionale più ristretta.

Finance.Desktop utilizza esclusivamente Finance.Api e non referenzia Finance.DataModel, Repository o altri componenti interni del server. Le chiamate HTTP, i modelli del client e lo stato dell'interfaccia rimangono separati dal codice dei Form, senza imporre preventivamente un framework architetturale aggiuntivo.

Form, dialog e UserControl vengono mantenuti compatibili con il designer di Visual Studio. In particolare, i rispettivi file `*.Designer.cs` seguono lo stile generato dallo strumento come previsto dalle convenzioni di coding, così che una successiva modifica visuale produca una diff circoscritta alla sola variazione effettuata.

La prima home comprende:

- un Conto principale evidenziato;
- l'elenco degli altri Conti;
- il saldo corrente di ciascun Conto;
- accesso dal menu al comando per creare un nuovo Conto;
- aggiornamento della home dopo una creazione riuscita;
- rappresentazione comprensibile degli errori di validazione, dei conflitti e dell'indisponibilità del server.

Le card dei Conti mostrano soltanto `DisplayName` e saldo corrente. Il `Name` tecnico non compare nella home e rimane destinato ai contratti e alle schermate di configurazione che ne richiedano la consultazione. Un saldo negativo viene evidenziato in rosso; zero e valori positivi usano il normale colore del testo, senza associare automaticamente il verde a una semantica finanziaria favorevole. Dal secondo vertical slice il clic seleziona la card e il doppio clic apre i relativi Movimenti.

Finance.Desktop visualizza gli importi monetari secondo la cultura italiana, con separatore delle migliaia, virgola decimale, due cifre decimali sempre presenti e simbolo euro, per esempio `1.234,56 €` e `-1.234,56 €`. Le date vengono visualizzate nel formato italiano `gg/MM/aa`; contratti e logica applicativa mantengono valori data tipizzati e non dipendono dalla rappresentazione testuale adottata dal client.

Quando non esistono ancora Conti, la home mostra semplicemente l'elenco vuoto e il comando `&Conti > &Nuovo conto...` rimane disponibile nel menu. Il comando espone anche la scorciatoia globale `Ctrl+N`. Il primo vertical slice non introduce uno stato grafico dedicato a una condizione limitata al solo avvio iniziale né comportamenti differenti tra la creazione del primo Conto e quelle successive. In accordo con le convenzioni adottate per i menu desktop, `&` definisce il mnemonico per la navigazione da tastiera e i puntini di sospensione indicano che la voce apre un dialog anziché eseguire immediatamente l'azione.

Quando esistono Conti, il menu `&Conti` mostra dopo `&Nuovo conto...` e un separatore una voce dinamica per ciascun
Conto. Ogni voce espone il comando `&Movimenti`, equivalente al doppio clic sulla relativa card e aperto sul mese
corrente. Il menu usa il `DisplayName`; eventuali caratteri `&` presenti nel testo vengono mostrati letteralmente e
non introducono mnemonici accidentali.

Il dialog di creazione espone `Name`, `DisplayName` e `InitialBalance`, oltre ai comandi `Crea` e `Annulla`; all'apertura assegna immediatamente il focus a `Name`. Le etichette e i comandi espongono i mnemonici distinti `&Nome`, `Nome &visualizzato`, `&Saldo iniziale`, `&Crea` e `&Annulla`. `Crea` è l'azione predefinita attivabile con `Invio`, mentre `Esc` equivale ad `Annulla` e chiude il dialog senza inviare richieste né conservare modifiche. L'ordine di tabulazione è `Name`, `DisplayName`, `InitialBalance`, `Crea`, `Annulla`. `InitialBalance` è precompilato a `0,00 €` e rimane liberamente modificabile prima della conferma. Durante la compilazione, le modifiche a `Name` aggiornano automaticamente il suggerimento di `DisplayName` soltanto finché quest'ultimo non è stato modificato esplicitamente dall'utente. Dal primo intervento manuale su `DisplayName` i due campi proseguono indipendentemente; l'automatismo non deve sovrascrivere una scelta consapevole. Il form mostra inoltre il `Name` normalizzato che verrà persistito e utilizzato nelle Formule prima di confermare la creazione.

I dati numerici vengono inseriti mediante controlli numerici e non tramite textbox con parsing manuale. Il controllo di `InitialBalance` espone due cifre decimali, il separatore delle migliaia e il valore iniziale `0,00`; accetta valori positivi e negativi nell'intero intervallo tecnico supportato da `decimal`, senza limiti applicativi arbitrari introdotti dal client.

Gli errori riferiti a un singolo campo vengono mostrati in prossimità del controllo interessato. La posizione può essere a destra oppure sotto il controllo in base alle dimensioni e alla leggibilità effettiva del dialog: è vincolante l'associazione visiva inequivocabile, non una geometria preventiva. Errori generali come indisponibilità del server o conflitti vengono invece mostrati in un'area riepilogativa del dialog.

Il `409 Conflict` prodotto da un `Name` normalizzato già esistente viene ricondotto al campo `Name`, mostrato inline e seguito dallo spostamento del focus sul relativo controllo. Soltanto i conflitti che non possono essere attribuiti con certezza a un singolo campo rimangono nell'area riepilogativa generale.

Ogni campo dispone di una funzione di validazione dedicata e leggera, richiamata in prima istanza durante il relativo evento `TextChanged`. Per `Name` la validazione condivide il flusso già necessario a mostrare il valore normalizzato e ad aggiornare il suggerimento di `DisplayName`. In questo modo gli errori evidenti possono emergere durante la digitazione; qualora la validazione reattiva rendesse l'interfaccia poco fluida, l'attivazione potrà essere spostata alla perdita del focus senza modificare le regole funzionali. La validazione del server rimane in ogni caso autorevole quando viene richiesta la creazione.

Il comando `Crea` rimane attivo anche in presenza di errori locali. Alla pressione esegue una validazione completa, aggiorna contemporaneamente i messaggi di tutti i campi invalidi e, se la richiesta non può essere inviata, assegna il focus al primo controllo errato secondo l'ordine di tabulazione. La prima implementazione mantiene questa responsabilità nel dialog Finance; l'eventuale estrazione di UserControl riutilizzabili che accorpino etichetta, editor, validazione e messaggio d'errore verrà valutata soltanto dopo l'emersione di ulteriori casi concreti, senza introdurre preventivamente un nuovo componente Shared.

Dopo una creazione riuscita il dialog si chiude e la home aggiorna l'elenco dei Conti. Non viene mostrato un popup di conferma: la comparsa del nuovo Conto nella home costituisce il feedback visivo sufficiente dell'operazione completata.

Il Conto evidenziato viene scelto dal client. Nel primo vertical slice, in assenza di una selezione esplicita, Finance.Desktop evidenzia il primo Conto dell'elenco già ordinato per `DisplayName` e quindi per `Name`; questo fallback rimane una scelta puramente visiva e non viene salvato automaticamente come preferenza. La creazione di un nuovo Conto aggiorna l'elenco visualizzato e non lo rende automaticamente principale quando l'ordinamento individua un diverso primo elemento.

Il primo vertical slice non espone ancora l'azione `Imposta come principale`: finché esiste un solo Conto, il fallback è sufficiente e non occorre persistere alcuna scelta. La selezione locale diventerà utile quando l'interfaccia gestirà più Conti; l'eventuale persistenza server-side di un layout condiviso tra più client rimane un'evoluzione separata e non modifica il modello del primo vertical slice.

### 4.1 Autenticazione del client

Il primo vertical slice utilizza una API key Finance dedicata, distinta dalle credenziali degli altri domini e inviata da Finance.Desktop mediante l'header `X-Finance-Api-Key`. La stessa chiave viene utilizzata sui PC di casa e di lavoro e consente l'accesso sia alla superficie FrontEnd sia alla superficie BackEnd del dominio.

Come nell'implementazione iniziale di Portfolio, la chiave identifica una chiamata proveniente da un client considerato autorevole e impedisce l'esecuzione casuale degli endpoint dalla documentazione Scalar. Non identifica la persona che utilizza il client e non costituisce una protezione forte contro un attore che conosca la chiave.

Per il primo vertical slice è esplicitamente accettato che la chiave sia presente nella configurazione di Finance.Desktop e versionata nel repository. Questa scelta privilegia la disponibilità rapida del flusso end-to-end e accetta il rischio che un soggetto in possesso della chiave possa consultare o alterare la rappresentazione interna di Finance. Tali operazioni non producono effetti sui sistemi finanziari reali; Finance rimane una proiezione correggibile della situazione personale e non dispone di integrazioni dispositive con banche o altri operatori.

Fuori dall'ambiente `Development`, tutti gli endpoint Finance richiedono comunque la chiave. Una chiave mancante o invalida produce `401 Unauthorized`; eventuali future chiavi con capacità limitate possono produrre `403 Forbidden` quando non autorizzano la superficie richiesta. In `Development` la policy viene soddisfatta senza chiave, coerentemente con Portfolio, per consentire l'uso diretto di Scalar durante il debug senza indebolire la configurazione di produzione.

L'autenticazione Microsoft con sessione persistente rimane l'evoluzione pianificata dopo il completamento funzionale iniziale del dominio. Dovrà consentire allo stesso account personale di accedere da entrambe le installazioni senza dipendere dall'utente Windows locale e senza richiedere credenziali a ogni avvio.

L'introduzione della MFA per l'account Finance è una feature pianificata ma non ancora schedulata. Non costituisce un requisito del primo vertical slice e verrà affrontata dopo il completamento funzionale iniziale del dominio. Questa decisione è specifica di Finance: non rende la MFA obbligatoria per Portfolio o per gli altri domini, che possono continuare a valutarla esclusivamente in presenza di un'esigenza concreta.

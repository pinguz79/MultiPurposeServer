# Finance — Domain Model

## 1. Scopo

Questo documento descrive il modello di dettaglio del dominio Finance e approfondisce i concetti definiti in [Finance — Dominio](Domain.md).

Il documento raccoglie le decisioni consolidate relative alle entità persistite, alle loro relazioni, ai contratti trasversali e alla valutazione delle Formule. I dettagli puramente implementativi non ancora decisi restano esplicitamente aperti.

## 2. Inventario

Il modello dei conti comprende quattordici entità persistite:

1. `Conto`
2. `Movimento`
3. `Categoria`
4. `VoceRicorrente`
5. `ParametroConto`
6. `Pianificazione`
7. `Periodicita`
8. `GruppoMovimenti`
9. `CorrelazionePianificazione`
10. `Casello`
11. `TariffaTratta`
12. `Pedaggio`
13. `FondoAccantonamento`
14. `QuotaFondo`

L'estensione [Accantonamenti](Accantonamenti.md) associa opzionalmente un fondo a un conto. La fotografia
iniziale e le quote a decorrenza variabile non sono movimenti: gli indicatori reali includono soltanto i
confermati successivi alla fotografia, mentre la timeline mensile include anche quelli previsti. Il saldo
iniziale ordinario non viene sommato a quello della fotografia. La specifica dedicata governa il calendario
di maturazione, la separazione dalla liquidità disponibile e i contratti di configurazione.

L'estensione [Finanziamenti](Finanziamenti.md), approvata e non ancora implementata, aggiunge le entità logiche
`Finanziamento` e `RiallineamentoFinanziamento`. Le singole rate sono proiezioni calcolate, non entità persistite
né Movimenti di un Conto. La specifica dedicata governa calcolo, calendario, riallineamenti e chiusura.

Sono inoltre previsti due contratti trasversali:

- `IEvaluable`;
- `IOverrideable`.

Gli identificatori delle entità sono previsti come `Guid`.

Il modello non contiene ownership persistita: Finance possiede un unico owner implicito e non introduce identificatori utente o tenant nelle entità.

## 3. Entità

### 3.1 Conto

La home desktop affianca al saldo principale `(mp importo €)` con carattere più piccolo.
Il contratto FrontEnd espone `PreviousPeriodBalance`: saldo alla fine del mese precedente
per i conti ordinari; debito alla fine del ciclo precedente per le revolving; speso visibile
del ciclo precedente per le carte a saldo (esclusi i movimenti Tecnico). Il giorno di chiusura
appartiene ancora al ciclo corrente. Per conti con ciclo configurato ma senza indicatori,
si mostra il saldo alla chiusura precedente. Si usa ChiusuraCiclo valido oggi e si limita
il giorno alla durata del mese. Il calcolo riusa i movimenti e le valutazioni del saldo
attuale, senza chiamate HTTP aggiuntive per card. Un server precedente che non restituisce
il campo non produce un falso zero: il client omette l'indicazione.

```text
Conto
├── Id
├── Nome
├── DisplayName
├── SaldoIniziale
├── Movimenti
├── Parametri
├── SaldoAllaData(data)       [calcolato]
└── Saldo                     [calcolato]
```

`Nome` costituisce l'identificatore logico del Conto e viene mantenuto in PascalCase nei dati persistiti; nelle Formule può essere rappresentato in camelCase. Può essere corretto mediante un rename esplicito. Quando esisteranno Formule dinamiche persistite, il rename dovrà aggiornare atomicamente anche tutti i riferimenti al Conto, preservandone la validità.

`DisplayName` è il nome human-readable destinato alla UI e può essere modificato senza alterare l'identità logica del Conto.

Non è prevista una `DataSaldoIniziale`: il saldo iniziale costituisce la base matematica del calcolo indipendentemente dalla data richiesta.

Il saldo iniziale è atemporale ed è valido anche per date precedenti al primo Movimento.

`SaldoAllaData(data)` restituisce il saldo iniziale sommato ai valori dei Movimenti con `Data <= data`.

`Saldo` equivale a `SaldoAllaData(Oggi())`.

### 3.2 Movimento

```text
Movimento : IEvaluable
├── Id
├── Data
├── Descrizione
├── Formula
├── ContoId
├── Conto
├── CategoriaId?
├── Categoria?
├── PianificazioneId?
├── Pianificazione?
├── CorrelazioniComeA
├── CorrelazioniComeB
├── Valore                    [calcolato]
└── Variabili                 [calcolabile]
```

Il valore economico del Movimento è determinato dalla `Formula`.

La `Data` è rappresentata mediante `DateOnly`: Finance non attribuisce alcun significato all'orario di un Movimento.
La `Descrizione` è obbligatoria, partecipa alla normalizzazione comune delle stringhe e non introduce inizialmente un
limite applicativo di lunghezza. La Formula viene valutata usando la Data del Movimento come data di riferimento.

Nel primo vertical slice che introduce i Movimenti, la Formula accetta soltanto costanti monetarie. Il Contract usa
comunque fin dall'inizio la proprietà `Formula`, anziché un temporaneo `Amount`, così che il successivo supporto delle
espressioni non richieda una breaking change. Il valore valutato non viene persistito separatamente.

`PianificazioneId` rappresenta il legame operativo con la Pianificazione che gestisce il Movimento. Tale legame può essere rimosso dal consolidamento.

Le dipendenze contenute nella Formula possono essere ricavate a runtime e utilizzate per navigazione e impact analysis. Non è necessario persisterle nella prima versione.

### 3.3 Categoria

```text
Categoria
├── Id
├── Nome
├── DisplayName
├── Movimenti
├── VociRicorrenti
└── Pianificazioni
```

Le Categorie sono piatte e non introducono una gerarchia.

`Nome` costituisce la chiave logica immutabile, viene normalizzato in PascalCase ed è univoco senza distinzione di
casing. `DisplayName` è modificabile.

La cancellazione di una Categoria utilizzata richiede conferma esplicita. Quando confermata, l'operazione elimina la
Categoria e rimuove atomicamente tutti i riferimenti da Voci ricorrenti, Pianificazioni e Movimenti. Una
Pianificazione che usava esplicitamente la Categoria passa alla modalità `Nessuna`; non deve diventare
implicitamente `Ereditata`.

Le navigation inverse possono essere caricate lazy.

### 3.4 VoceRicorrente

```text
VoceRicorrente : IOverrideable
├── Id
├── Nome
├── DisplayName
├── CategoriaId?
├── Categoria?
├── Valore
├── ValidoDa?
├── ValidoA?
└── Indice
```

Una VoceRicorrente rappresenta una voce economica utilizzabile direttamente nella generazione dei Movimenti, il
cui valore monetario può cambiare nel tempo. Non contiene una Formula: `Valore` è un `decimal` espresso in euro,
con un massimo di due cifre decimali.

Le definizioni con lo stesso `Nome` costituiscono un aggregato logico. La risoluzione di `ValoreAllaData(data)`
appartiene al Service/Evaluator che ordina le definizioni per `Indice` e seleziona la prima applicabile; non è una
responsabilità della singola Entity persistita.

Sono esempi di Voci ricorrenti il canone di affitto, il valore ordinario dello stipendio, il canone periodico di un servizio o l'importo ordinario di una spesa ricorrente.

L'identità logica del gruppo di override è `Nome`.

`DisplayName` è obbligatorio ma può differire fra override dello stesso Parametro. Questo permette alla UI di rendere comprensibile il significato delle differenti definizioni temporali.

`Categoria` è opzionale.

`DisplayName` e `Categoria` costituiscono valori di default per l'authoring di una Pianificazione basata sulla Voce.
Il valore effettivamente scelto viene memorizzato nella Pianificazione e non mantiene una dipendenza dinamica dal
default della Voce.

### 3.5 ParametroConto

```text
ParametroConto : IEvaluable, IOverrideable
├── Id
├── ContoId
├── Conto
├── Nome
├── DisplayName
├── Tipo
├── Valore
├── ValidoDa?
├── ValidoA?
├── Indice
└── ValoreAllaData(data)
```

Un ParametroConto rappresenta un'informazione funzionale associata a uno specifico Conto e necessaria a determinarne
il comportamento o a calcolare valori economici. A differenza di una VoceRicorrente, non rappresenta direttamente
una voce economica destinata a generare Movimenti.

Sono esempi di Parametri del Conto il plafond di una carta, il giorno di chiusura del ciclo di fatturazione, la rata
ordinaria, la percentuale utilizzata per determinare la rata e il valore minimo previsto per la rata.

L'identità logica del gruppo di override è `ContoId + Nome`. `Valore` è persistito come `decimal`; il `Tipo`
del gruppo può essere `Importo`, `Percentuale`, `Intero` o `Decimale` e governa rappresentazione e validazione senza
modificare il valore numerico fornito all'Evaluator.

`Nome` e `Tipo` sono immutabili. `DisplayName` è obbligatorio, modificabile e può differire fra override dello stesso gruppo per descriverne il significato nei differenti intervalli temporali.

Il `Nome` non può collidere con proprietà persistite o calcolate di `Conto`.

Il modello temporale viene mantenuto anche per Parametri del Conto che nella pratica potrebbero non cambiare mai.

Ogni gruppo `ContoId + Nome` deve contenere almeno una definizione permanente con `ValidoDa = null` e `ValidoA = null`. Tale fallback non può essere eliminato se lascerebbe il gruppo privo di una definizione permanente.

### 3.6 Pianificazione

```text
Pianificazione
├── Id
├── Descrizione
├── FormulaMovimento
├── DescrizioneMovimento
├── ModalitaCategoria
├── VoceRicorrenteCategoriaNome?
├── CategoriaId?
├── Categoria?
├── ValidoDa
├── ValidoA
├── PeriodicitaId
├── Periodicita
├── ContoId
├── Conto
├── Movimenti
├── CorrelazioniComeA
└── CorrelazioniComeB
```

`DescrizioneMovimento` è obbligatoria.

Quando una Pianificazione viene creata a partire da una VoceRicorrente, il `DisplayName` della Voce può essere
utilizzato come valore di default per la descrizione del Movimento.

La Categoria adotta una delle modalità `Ereditata`, `Nessuna` o `Esplicita`. `Ereditata` conserva il Nome logico
della Voce ricorrente dalla quale è stato aperto il flusso e risolve, per ogni occorrenza, la Categoria della
definizione temporale vincente in quella data. `Esplicita` applica la Categoria scelta a tutte le occorrenze;
`Nessuna` genera Movimenti privi di Categoria. La Categoria risolta viene copiata sul Movimento e non mantiene una
dipendenza dinamica: modifiche successive alla Voce ricorrente non aggiornano Pianificazioni o Movimenti esistenti.

La Pianificazione memorizza il valore effettivo scelto. Le dipendenze di calcolo dalle Voci ricorrenti continuano a
essere ricavate dai riferimenti contenuti in `FormulaMovimento`; la modalità Categoria ereditata conserva soltanto
il Nome logico della Voce sorgente e non introduce una foreign key verso una singola definizione temporale.

Una Pianificazione gestisce i Movimenti ad essa collegati finché il legame operativo non viene rimosso.

La riapplicazione della stessa entità Pianificazione aggiorna i Movimenti gestiti; due Pianificazioni distinte con gli stessi parametri generano invece serie distinte.

L'aggiornamento propaga selettivamente le proprietà corrispondenti:

```text
FormulaMovimento      -> Formula
DescrizioneMovimento  -> Descrizione
Categoria             -> Categoria
Periodicita           -> Data
ValidoDa / ValidoA    -> insieme dei Movimenti gestiti
```

Per ogni proprietà coinvolta, Finance ricostruisce il valore atteso secondo i parametri precedenti della Pianificazione. Se il valore corrente coincide, lo aggiorna automaticamente; se differisce, richiede conferma perché il dato è stato modificato manualmente. Il rifiuto preserva la proprietà sul singolo Movimento, che rimane collegato e gestito.

Quando la nuova serie contiene meno occorrenze, i Movimenti eccedenti richiedono conferma prima della cancellazione. Gli elementi preservati vengono scollegati e diventano autonomi. Quando contiene più occorrenze, vengono creati nuovi Movimenti senza adottare elementi autonomi esistenti.

Il riallineamento cronologico può produrre falsi positivi dopo il consolidamento di alcune occorrenze. Un eventuale identificatore tecnico dell'occorrenza originaria rimane un improvement candidato, non un requisito della V1.

Le operazioni che comportano eliminazioni implicite, perdita di modifiche manuali o altri effetti potenzialmente distruttivi richiedono warning e approvazione dell'utente.

### 3.7 Periodicita

L'ordine previsto delle proprietà è:

```text
Periodicita
├── Id
├── Frequenza
├── Intervallo
├── GiornoSettimana?
├── SettimanaMese?
├── GiornoMese?
├── MeseAnno?
├── FineMese
└── Pianificazioni
```

La Periodicita è immutabile e condivisibile.

Le frequenze iniziali sono giornaliera, settimanale, mensile e annuale. Un'operazione una tantum è un Movimento non pianificato e non richiede una Periodicita dedicata.

`Intervallo` consente di esprimere ricorrenze come ogni due giorni, tre settimane, sei mesi o due anni.

Le combinazioni valide sono:

- giornaliera: utilizza soltanto `Intervallo`;
- settimanale: richiede `GiornoSettimana`;
- mensile: richiede una sola modalità fra `GiornoMese`, `FineMese` oppure `SettimanaMese + GiornoSettimana`;
- annuale: richiede `MeseAnno` e una sola delle modalità mensili.

Le proprietà non pertinenti alla modalità scelta devono essere assenti.

L'ancoraggio della ricorrenza appartiene alla Pianificazione ed è determinato da `ValidoDa`.

La prima occorrenza è quella conforme uguale o successiva a `ValidoDa`; le successive applicano `Intervallo` e devono rimanere minori o uguali a `ValidoA`. Entrambi gli estremi sono inclusivi.

Per una ricorrenza ogni due venerdì:

```text
ValidoDa 20/08/2026 -> 21/08/2026, 04/09/2026, ...
ValidoDa 22/08/2026 -> 28/08/2026, 11/09/2026, ...
```

Vengono persistite solo Periodicita effettivamente utilizzate. La rimozione delle Periodicita non più referenziate è un problema di housekeeping e non modifica la semantica del dominio.

Quando `GiornoMese` non esiste nel mese considerato viene utilizzato l'ultimo giorno disponibile. Sono ammesse sia la configurazione `GiornoMese = 31` sia la modalità esplicita `FineMese`. Una ricorrenza annuale fissata al 29 febbraio cade il 28 febbraio negli anni non bisestili.

Rimane aperta la semantica della quinta occorrenza di un giorno della settimana quando il mese ne contiene soltanto quattro: dovrà essere scelto, sulla base di un caso d'uso reale, se continuare fino alla prima occorrenza del mese successivo oppure utilizzare l'ultima occorrenza disponibile nel mese corrente.

### 3.8 GruppoMovimenti

```text
GruppoMovimenti
├── Id
└── Movimenti[]
```

Il Movimento ha un riferimento opzionale al gruppo e appartiene al massimo a un gruppo.
La decisione del 2 ottobre 2026 sostituisce le coppie `CorrelazioneMovimento`: tutti i membri
sono correlati, senza distinzione diretto/indiretto. Con meno di due membri il gruppo viene rimosso.
La conferma consolida atomicamente tutti i membri, anche futuri, e scioglie il gruppo.
La decisione del 4 dicembre 2026 sostituisce il precedente salvataggio in due fasi: prima di qualsiasi
scrittura si sceglie se modificare solo il movimento selezionato, estendere la modifica agli altri membri
oppure annullare. La proposta è selettiva e personalizzabile per membro; il salvataggio finale è atomico.
L'eliminazione è selettiva
e atomica e mantiene il gruppo dei superstiti quando sono almeno due.
Specifica completa e stato implementativo: [Trasferimenti e gruppi](Trasferimenti.md).

### 3.9 CorrelazionePianificazione

```text
CorrelazionePianificazione
├── Id
├── PianificazioneAId
├── PianificazioneA
├── PianificazioneBId
└── PianificazioneB
```

La relazione fra Pianificazioni rimane a coppie simmetriche canonicalizzate, senza self-reference
né duplicati A/B e B/A. Non viene convertita in `GruppoMovimenti`.

Le correlazioni supportano l'impact analysis. Una modifica alla Pianificazione A segnala le sole Pianificazioni correlate direttamente; qualora l'utente modifichi anche B, vengono quindi analizzati i correlati diretti di B e i Movimenti da essa gestiti. Gli elementi già esaminati non vengono riproposti durante la stessa operazione.

La correlazione non implica propagazione automatica delle modifiche.

### 3.10 Casello

```text
Casello
├── Id
├── Name                     [nome leggibile, univoco]
├── TariffeComeA
├── TariffeComeB
└── Tariffe                  [calcolata]
```

La distinzione fra `TariffeComeA` e `TariffeComeB` è necessaria alla relazione persistita.

La proprietà calcolata `Tariffe` espone invece semanticamente tutte le tariffe del Casello:

```csharp
TariffeComeA.Union(TariffeComeB)
```

### 3.11 TariffaTratta

```text
TariffaTratta : IEvaluable, IOverrideable
├── Id
├── CaselloAId
├── CaselloA
├── CaselloBId
├── CaselloB
├── Formula
├── ValidoDa?
├── ValidoA?
└── Indice
```

La coppia di Caselli è non orientata: la tariffa fra Genova Est e Genova Ovest è la stessa entità logica indipendentemente dalla direzione di percorrenza.

La coppia viene canonicalizzata per la persistenza.

L'identità logica del gruppo di override è `CaselloA + CaselloB`.

La tariffa è rappresentata mediante `Formula` e non mediante un semplice valore `decimal`, così da utilizzare lo stesso meccanismo di valutazione temporale degli altri concetti valutabili.

### 3.12 Pedaggio

```text
Pedaggio
├── Id
├── MovimentoId
├── Movimento
├── CaselloEntrataId
├── CaselloEntrata
├── CaselloUscitaId
└── CaselloUscita
```

`Pedaggio` è associato a un Movimento e conserva i Caselli orientati di entrata e uscita, anche dopo il congelamento della formula. Non è più un semplice marker: questi riferimenti identificano la tratta senza doverla ricostruire dalla descrizione o dalla formula.

La navigabilità è intenzionalmente disponibile soltanto da `Pedaggio` verso `Movimento`. `Movimento` non espone una navigation verso `Pedaggio`.

Data, descrizione, valore e Categoria appartengono al Movimento e non vengono duplicati.

La presenza di `Pedaggio` esprime semanticamente che il Movimento appartiene anche all'insieme dei pedaggi. La Categoria del Movimento può quindi continuare a rappresentare una dimensione differente, per esempio Lavoro o Svago.

Questo pattern può essere riutilizzato quando emerge la necessità di attribuire a un Movimento una seconda classificazione che rappresenta in realtà un concetto autonomo del dominio, prima di introdurre genericamente una relazione N:N con Categoria.

## 4. IEvaluable

Contratto concettuale:

```csharp
public interface IEvaluable
{
    string Formula { get; }

    object ValoreAllaData(DateOnly data)
        => Evaluator.Evaluate(this, data);
}
```

La firma concreta potrà essere adeguata durante l'implementazione, in particolare qualora l'Evaluator richieda un context.

Il contratto deve supportare almeno valori `decimal` per gli importi monetari e `int` per informazioni come il giorno di chiusura del ciclo di fatturazione.

Le implementazioni previste sono:

- `Movimento`;
- `ParametroConto`;
- `TariffaTratta`.

## 5. IOverrideable

Contratto concettuale:

```csharp
public interface IOverrideable
{
    DateOnly? ValidoDa { get; }
    DateOnly? ValidoA { get; }
    int Indice { get; }
}
```

Le implementazioni previste sono:

- `VoceRicorrente`;
- `ParametroConto`;
- `TariffaTratta`.

`IOverrideable` definisce esclusivamente le informazioni comuni necessarie alla risoluzione temporale. Non conosce l'identità logica del gruppo di override, che dipende dall'entità:

```text
VoceRicorrente -> Nome
ParametroConto -> Conto + Nome
TariffaTratta      -> CaselloA + CaselloB
```

Gli estremi sono inclusivi. `null` indica assenza del limite nella relativa direzione; due estremi null indicano validità permanente. `ValidoDa > ValidoA` non è valido.

Ogni gruppo di override è una lista ordinata dall'utente e viene valutato dalla prima definizione all'ultima. La persistenza deve conservare esattamente tale ordine, senza attribuire significato funzionale alla direzione numerica dell'indice.

I vincoli logici di unicità dell'ordine sono:

```text
VoceRicorrente -> Nome + Indice
ParametroConto -> Conto + Nome + Indice
TariffaTratta      -> CaselloA + CaselloB + Indice
```

La coppia di Caselli viene canonicalizzata prima di applicare il vincolo della TariffaTratta.

## 6. Formula ed Evaluator

### 6.1 Sintassi Finance

Finance adotta come sintassi persistita V1 il sottoinsieme controllato della sintassi NCalc descritto di seguito.

La sintassi V1 è JS-like:

```text
letterali          21, 123.45
variabili          [affitto]
member access      [helloCard.Plafond]
self               [this.Plafond]
operatori          + - * /
unario             -
raggruppamento     ( )
funzioni           Min(...) Max(...)
argomenti          ,
```

Le parentesi quadre identificano un parametro NCalc e costituiscono direttamente la sintassi Finance V1 persistita.
Finance non mantiene una seconda grammatica e non introduce un translator preventivo.

Il carattere `.` all'interno del nome del parametro esprime semanticamente l'accesso a un membro dell'oggetto risolto.
Per NCalc il contenuto delle parentesi rimane invece un nome opaco: la navigazione appartiene al resolver Finance e non
espone direttamente oggetti o metodi del dominio all'expression engine.

La risoluzione dei codici è case-insensitive. Prima della persistenza, ogni segmento dei riferimenti viene
normalizzato secondo il codice autorevole di Voci ricorrenti, Conti e Parametri del Conto. La rappresentazione
persistita e visualizzata è camelCase, per esempio `[AffItTo] -> [affitto]` e
`[HELLOCARD.quotarata] -> [helloCard.quotaRata]`.

### 6.2 Risoluzione delle variabili

Una variabile semplice, per esempio `[affitto]`, viene risolta individuando la VoceRicorrente corrispondente e
selezionandone la definizione applicabile alla data di valutazione.

Se nessuna definizione temporale risulta applicabile, nella V1 il valore restituito è `0`. Questo default non garantisce che la Formula sia valutabile: operazioni successive possono produrre errori, per esempio una divisione per zero o una data inesistente.

Per una variabile che identifica un Conto, per esempio `[helloCard.Plafond]`:

1. viene risolto il Conto `HelloCard`;
2. `Plafond` viene cercato fra le proprietà persistite o calcolate del Conto;
3. se la proprietà non esiste, viene cercato un ParametroConto `Plafond` associato al Conto;
4. il Parametro applicabile viene valutato alla data richiesta.

`[this]` rappresenta l'oggetto `IEvaluable` corrente.

Prima del salvataggio una Formula deve essere validata per sintassi, vocabolario ammesso, risoluzione dei riferimenti, compatibilità del tipo risultante e assenza di cicli diretti o indiretti, compresi quelli che attraversano proprietà calcolate.

La UI può offrire una preview eseguendo realmente l'Evaluator. La data candidata è quella del Movimento, la prima occorrenza della Pianificazione oppure una data di prova appropriata al contesto. Un errore dipendente dalle condizioni della data scelta non invalida automaticamente una Formula strutturalmente corretta e deve essere mostrato separatamente dall'esito della validazione.

Durante un calcolo effettivo, un errore di valutazione interrompe il calcolo interessato e identifica puntualmente Formula ed entità responsabile; Finance non produce saldi parziali presentandoli come validi.

### 6.3 Dipendenze

È utile poter ricavare le variabili dalle quali dipende una Formula.

Questa informazione può essere utilizzata per:

- navigazione;
- impact analysis;
- individuazione dei Movimenti influenzati da una modifica a una VoceRicorrente o a un ParametroConto;
- warning prima di operazioni potenzialmente distruttive.

Le dipendenze non devono essere necessariamente persistite nella prima versione e possono essere ricavate dalla Formula.

La strategia per tradurre efficientemente queste ricerche in query database viene demandata all'implementazione.

### 6.4 Expression engine

Lo spike tecnico comparativo fra NCalc e Dynamic Expresso ha selezionato NCalc.

Entrambi i motori valutano il corpus reale di formule Finance, comprendente Voci ricorrenti, rata minima Amex, rata
Agos limitata al debito residuo, scoperto e interessi. NCalc è preferito perché nasce come expression evaluator ed
espone un linguaggio più ristretto, maggiormente coerente con il vocabolario controllato del dominio.

Finance adotta direttamente la sintassi NCalc come sintassi persistita V1. Questa decisione evita un translator senza
rinunciare al controllo semantico: validazione, normalizzazione, risoluzione temporale, dependency discovery, cycle
detection, arrotondamento monetario ed errori rimangono responsabilità dell'Evaluator Finance.

NCalc valuta l'intera espressione mantenendo la precisione `decimal` disponibile. L'Evaluator Finance converte il
risultato in valore monetario e applica una sola volta, al termine del calcolo, l'arrotondamento a due decimali con
`MidpointRounding.AwayFromZero`.

I letterali numerici persistiti seguono la sintassi NCalc con punto decimale e senza separatore delle migliaia. Le
costanti italiane già memorizzate dai vertical slice precedenti vengono convertite una sola volta mediante migrazione,
per esempio `38,90 -> 38.90` e `3.480,50 -> 3480.50`; Finance non mantiene due parser concorrenti.

Un'eventuale sostituzione futura del motore verrà gestita mediante migrazione delle Formule persistite oppure mediante
un adapter dal formato V1, scegliendo la soluzione più semplice sulla base del nuovo motore concreto.

## 7. Consolidamento

Il consolidamento ha lo scopo di rendere un Movimento indipendente dalle informazioni dinamiche utilizzate per calcolarlo.

Per un Movimento dinamico il risultato concettuale è:

```text
prima:
Formula = espressione dinamica
PianificazioneId = <id>

dopo:
Formula = valore costante valutato
PianificazioneId = null
```

Il Movimento persiste lo stato `IsConfirmed`: una Formula costante non implica che sia confermato.
Il precedente consolidamento globale automatico all'avvio è stato sostituito dalla conferma selettiva.
Le GET rimangono di sola lettura. Con l'estensione [Trasferimenti](Trasferimenti.md), implementata nelle API,
la conferma di un membro include tutti i membri del gruppo, anche futuri: valutazione prima delle scritture,
congelamento valori, rimozione dei collegamenti alle Pianificazioni e scioglimento del gruppo, atomicamente.

Un Movimento con Formula già costante è già indipendente dalle condizioni al contorno, anche se la sua Data è futura.

Un Movimento futuro può essere consolidato anticipatamente quando si desidera congelarne esplicitamente il valore.

Il consolidamento non rende il Movimento immutabile e non impedisce successive operazioni di Bonifica.

## 8. Pianificazioni e impact analysis

Revisione del 4 dicembre 2026: il flusso approvato di modifica/eliminazione da un movimento è
descritto in [Trasferimenti](Trasferimenti.md#occorrenze-pianificate---approvazione-del-4-dicembre-2026).
Le scelte di ambito e l'anteprima precedono ogni scrittura; la conferma finale applica atomicamente
movimento iniziale, correlati e occorrenze selezionate, preservando i confermati negli interventi di serie.
Il modello distingue gruppo e pianificazione, ma non identifica ancora la coppia di occorrenze
fra serie correlate. Le API attuali coprono gruppi e creazione/consultazione/eliminazione di serie,
non ancora la modifica o ripianificazione da un'occorrenza. I paragrafi seguenti descrivono il
modello previsto, non una funzionalità di rigenerazione già disponibile.

Una Pianificazione gestisce i Movimenti ad essa collegati finché il relativo legame operativo rimane attivo.

La modifica di una proprietà della Pianificazione deve propagarsi esclusivamente alla proprietà corrispondente dei Movimenti gestiti e non deve sovrascrivere indiscriminatamente gli altri dati. Se il valore corrente non coincide più con quello atteso secondo i parametri precedenti, la sovrascrittura richiede conferma esplicita.

Gli override manuali devono essere preservati quando non sono direttamente coinvolti.

Le correlazioni fra Pianificazioni estendono progressivamente l'impact analysis: inizialmente vengono segnalati soltanto i correlati diretti; se l'utente modifica anche uno di essi, vengono analizzati i suoi correlati diretti. Una modifica non viene propagata automaticamente e gli elementi già esaminati non vengono riproposti durante la stessa operazione.

Il quarto vertical slice ha introdotto creazione e consultazione necessarie alla generazione iniziale.
Al 4 dicembre 2026 esiste anche l'eliminazione della Pianificazione, con opzione di eliminazione dei Movimenti
collegati; non comprende ancora i nuovi ambiti selettivi e l'anteprima approvati. Modifica, ripianificazione,
rigenerazione, gestione delle modifiche manuali e impact analysis fra Voci ricorrenti, Pianificazioni e Movimenti
costituiscono un'evoluzione separata. Le dipendenze verso le Voci ricorrenti
verranno ricavate dalle Formule senza introdurre preventivamente una foreign key verso una singola Voce.

## 9. Telepass

### 9.1 Principi

Telepass non richiede un sottotipo di Conto.

I workaround utilizzati nel foglio Excel non vengono trasferiti nel modello:

- il parcheggio non è una tratta;
- il canone mensile non è una tratta;
- le due direzioni della stessa coppia di caselli non richiedono due tariffe.

Il canone può essere rappresentato come VoceRicorrente e utilizzato da una Pianificazione.

Un parcheggio è un normale Movimento.

### 9.2 Tariffario

`TariffaTratta` rappresenta il costo fra due Caselli indipendentemente dalla direzione.

Ogni tratta dispone di una tariffa base con `ValidoDa = null` e `ValidoA = null`. La base viene aggiornata direttamente quando si conosce il prezzo; non occorre conservarne lo storico per proteggere Movimenti già confermati. Eventuali variazioni future già note sono eccezioni temporali con priorità superiore, secondo l'ordinamento degli override.

Un Movimento da confermare, anche passato, mantiene la formula della tratta valutata alla propria Data. La conferma sostituisce la formula con il valore calcolato; i successivi aggiornamenti del tariffario non modificano quell'importo.

Si distinguono tratta con tariffa, tratta presente senza tariffa e tratta assente. Durante l'inserimento, una tariffa mancante viene creata come base zero; se necessario viene creata anche la tratta. Zero significa sempre tariffa sconosciuta, mai gratuita. Il Movimento resta valutabile a zero ma non può essere confermato, neppure se richiesto già confermato alla creazione. Il flusso di conferma mostra "Tariffa non disponibile"; non serve un ulteriore flag per distinguere lo zero.

I nomi dei Caselli sono univoci senza distinzione di maiuscole/minuscole e normalizzati negli spazi secondo le convenzioni MPS; la UI non richiede codici tecnici. Il tariffario è condiviso fra i Conti.

Il client espone `Configurazione → Tariffario pedaggi`: elenco delle tratte bidirezionali con filtro per nome stazione, tariffa di oggi e scadenza. Doppio click o matita aprono la modifica di importi e validità, con eccezioni ordinate per priorità e base sempre ultima, senza limiti temporali e non eliminabile. Le modifiche vengono inviate insieme con Salva; Annulla non scrive dati. Il valore zero è mostrato come tariffa sconosciuta. I pedaggi confermati restano invariati, quelli con formula usano la tariffa valida alla propria data.

Il menu contestuale delle card nella home offre anche le scorciatoie del dettaglio conto: `Nuovo movimento…`, affiancato da `Nuovo pedaggio…` quando `AbilitaPedaggi` è attivo, e `Modifica / elimina movimenti…`. Le dialog ricevono il conto selezionato; le azioni sono disponibili anche facendo clic destro sul contenuto della card. Parcheggi e canoni possono così essere registrati come movimenti ordinari senza creare tratte.

La modalità `Gestisci stazioni` permette creazione, rinomina ed eliminazione. La cancellazione di stazioni (incluse le tratte collegate) e tratte richiede conferma esplicita e rispetta i vincoli di utilizzo del server. Le nuove tratte continuano a essere create dal flusso di inserimento pedaggio o tramite API.

### 9.3 Pedaggi

`Pedaggio` identifica semanticamente un Movimento come pedaggio senza duplicarne i dati.

La Categoria del Movimento rimane libera di rappresentare un'altra dimensione:

```text
Movimento.Categoria = Lavoro
Pedaggio presente   = sì
```

È quindi possibile interrogare sia i Movimenti appartenenti alla Categoria sia l'insieme complessivo dei Pedaggi.

La Categoria iniziale del pedaggio è Nessuna ed è selezionabile dall'utente. Non viene attribuita alla tratta; suggerimenti per destinazione restano fuori perimetro.

### 9.4 Inserimento e modifica desktop — decisioni del 29 settembre 2026

Stato: persistenza, API e dialog desktop implementate; collaudo operativo e distribuzione ancora da eseguire.

- `AbilitaPedaggi` è un Parametro booleano del Conto: assente o false nasconde l'azione, true mostra "Nuovo pedaggio…" accanto a "Nuovo movimento…" nel menu del Conto. Non si introduce un sottotipo o un riconoscimento per nome.
- La dialog propone la data odierna, entrata, uscita, costo in sola lettura e Categoria facoltativa. La tariffa non si modifica dalla dialog, ma dalla schermata Tariffario pedaggi o tramite API.
- Entrata: tutti i Caselli noti e "Aggiungi nuova stazione…".
- Uscita: normalmente solo Caselli collegati all'entrata da tratte note, incluse quelle a zero. Il flag "Mostra altre stazioni" passa al solo insieme complementare, con "Aggiungi nuova stazione…" disponibile in questa modalità. L'entrata è sempre esclusa.
- Il toggle azzera l'uscita selezionata. Per un'entrata senza tratte note si attiva automaticamente "Mostra altre stazioni".
- La scelta fra una combo con due elenchi precaricati e due combo sovrapposte show/hide è implementativa: verificare prestazioni, focus, selezione e sfarfallii con un numero realistico di stazioni. Il toggle non richiede nuove chiamate API; punto di partenza preferito è una combo con elenchi in memoria.
- Descrizione precompilata "Entrata → Uscita", editabile e aggiornata al cambio dei Caselli solo finché non personalizzata. La direzione è conservata anche se la tariffa è simmetrica.
- Da confermare: modifica di data o Caselli ricalcola la formula. Confermato: conserva il valore congelato anche cambiando data o Caselli; eventuali correzioni dell'importo sono esplicite nella normale modifica del Movimento.
- Riutilizzare la gestione selettiva dei Movimenti da confermare, impedendo lato server e client di congelare una tariffa sconosciuta. Un importo noto può essere congelato direttamente se si inserisce un pedaggio già confermato.

Verifiche previste: tariffa simmetrica e viaggio orientato; creazione di tratta/tariffa zero; blocco conferma a zero; rivalutazione dei pedaggi pendenti dopo aggiornamento base; immutabilità degli importi confermati; precedenza delle eccezioni temporali; unicità Caselli normalizzati; insiemi disgiunti delle combo e descrizione personalizzata preservata.

### 9.5 Contratti implementati

- `GET /Finance/BackEnd/Casello/List`, `POST /Finance/BackEnd/Casello`, `PATCH /Finance/BackEnd/Casello/{id}`: elenco, creazione e modifica del nome leggibile. Payload `{ "name": "Genova Est" }`; conflitto di unicità restituisce 409.
- `GET /Finance/BackEnd/Tariffa/List` e `GET /Finance/BackEnd/Tariffa/{entrataId}/{uscitaId}`: lettura del tariffario, senza scritture implicite.
- `DELETE /Finance/BackEnd/Casello/{id}`: elimina atomicamente una stazione e tutte le definizioni tariffarie delle tratte collegate. Non elimina né modifica movimenti.
- `DELETE /Finance/BackEnd/Tariffa/{entrataId}/{uscitaId}`: elimina tutte le definizioni della tratta, indipendentemente dal verso, mantenendo le stazioni. Le cancellazioni restituiscono 204 se riuscite, 404 se l'oggetto non esiste, 409 se usato da pedaggi (anche confermati) o formule di movimenti/pianificazioni. Nessuna cancellazione parziale in caso di conflitto. Entrata uguale a uscita restituisce 400. Gli endpoint richiedono l'autenticazione BackEnd esistente; nessuna nuova migration.
- `POST` e `PATCH /Finance/BackEnd/Tariffa/{entrataId}/{uscitaId}`: creazione e sostituzione delle definizioni ordinate. Payload `definitions` con `value`, `validFrom`, `validTo`; l'ultima definizione deve essere l'unica base senza limiti. Gli importi accettati sono costanti non negative con massimo due decimali; vengono persistiti come Formula costante invariabile per cultura.
- `POST /Finance/BackEnd/Pedaggio`, `GET` e `PATCH /Finance/BackEnd/Pedaggio/{movimentoId}`: creazione e modifica del pedaggio con `contoName`, `date`, `entrataId`, `uscitaId`, `description`, `categoryName`, `isConfirmed`. La cancellazione usa la normale DELETE del Movimento e cancella il collegamento Pedaggio, non il tariffario.
- La formula generata è un parametro NCalc `[Pedaggio:<caselloAId N>:<caselloBId N>]`, con coppia canonicalizzata e indipendente dai nomi modificabili delle stazioni. Il collegamento orientato rimane in Pedaggio.
- La lista di revisione Movimenti espone `pedaggio`, `canConfirm` e `confirmationWarning`; la conferma server verifica nuovamente la tariffa. Riaprire un pedaggio confermato ripristina la formula dinamica.
- `TipoParametroConto.Booleano` aggiunge il valore enum 4 senza cambiare quelli esistenti; persistenza e contract del valore restano numerici, limitati a 0/1. `AbilitaPedaggi` è valutato alla data odierna per l'abilitazione del conto.

La migrazione `AddTariffarioEPedaggi` aggiunge soltanto Caselli, TariffeTratte e Pedaggi, senza bonificare Movimenti o abilitare automaticamente conti di produzione. La UI precarica stazioni e tariffe all'apertura; il toggle lavora in memoria. Rimangono da collaudare con l'utente resa visuale, focus e fluidità su dati reali.

Verifica locale: 209 test API, 5 test DataModel e 64 test desktop superati. Il test sintetico con 2000 stazioni esegue 100 toggle in circa 93 ms, senza richieste HTTP aggiuntive; non sostituisce il collaudo visuale della finestra aperta. La combo unica rimane quindi la soluzione iniziale, senza introdurre controlli sovrapposti.

## 10. Decisioni volutamente aperte

Per l'estensione revolving consultare [AmEx revolving](AmexRevolving.md): sono approvati saldo visibile unico,
distinzione interna capitale/oneri e rimborso unico con ripartizione interna. La natura contabile è persistita su Movimento
e Pianificazione, senza derivare il ruolo dalla Categoria e senza modificare il comportamento degli altri conti.

Restano da definire durante gli spike o l'implementazione:

- firma definitiva dell'Evaluator e necessità di un context;
- tipo concreto di ritorno e conversioni di `IEvaluable`;
- strategia efficiente per dependency e impact query lato database;
- dettagli EF, indici e constraint fisici;
- eventuale differenziazione futura del comportamento per valori temporali mancanti rispetto al default `0` della V1;
- semantica della quinta occorrenza settimanale non presente nel mese;
- eventuale identificatore tecnico dell'occorrenza originaria dei Movimenti pianificati;
- strategia definitiva di cleanup delle Periodicita non più referenziate.

Questi punti non modificano le decisioni funzionali consolidate nel presente documento.

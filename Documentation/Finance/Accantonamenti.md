# Finance — Accantonamenti

## Stato e perimetro

Modello funzionale approvato il 9 dicembre 2026. Implementati localmente calcolo, persistenza, API,
home, proiezioni e configurazione desktop. Resta il collaudo operativo dell'utente dopo il rilascio coordinato
di server e client. Nessun fondo reale creato e nessuna modifica ai dati di produzione.

Il fondo rappresenta somme destinate all'accantonamento, anche quando nella realtà transitano su un conto
postale e vengono poi trasformate in buoni postali. Non è necessario rappresentare questi passaggi interni:
si può monitorare un unico fondo aggregato, senza modellare strumenti finanziari, rendimenti o valorizzazioni.

## Fondo e regola di accantonamento

Il fondo è un Conto con movimenti reali in entrata e in uscita. Il suo saldo viene mostrato separatamente
dalla liquidità disponibile per le spese, ma rimane incluso nel patrimonio complessivo, senza duplicazioni.

La regola di accantonamento è distinta dai movimenti del conto e comprende:

- conto del fondo;
- data della fotografia iniziale;
- saldo reale iniziale e accantonamento previsto già maturato a quella data;
- quota mensile con validità temporale;
- giorno mensile di maturazione oppure opzione fine mese.

L'accantonamento previsto è un riferimento cumulativo, non denaro disponibile e non un debito verso terzi.
La quota di 300 euro è il caso d'uso iniziale, non una costante del sistema.

## Fotografia iniziale

Saldo reale iniziale e accantonamento previsto iniziale si riferiscono alla stessa data e includono tutto
ciò che è avvenuto o maturato fino a quella data inclusa. Successivamente si aggiungono soltanto i movimenti
e le scadenze con data strettamente successiva, senza ricontare lo storico compreso nella fotografia.

È quindi possibile partire dai due totali dell'Excel senza ricostruire ogni vecchio versamento e prelievo.
Uno scostamento iniziale negativo viene conservato; non implica che il fondo reale abbia un saldo negativo.
Con fotografia al 31 dicembre, la prima nuova quota mensile è quella di gennaio.

## Maturazione delle quote

- La quota matura ogni mese nel giorno configurato oppure nell'ultimo giorno effettivo del mese.
- Se il giorno numerico 29, 30 o 31 non esiste nel mese, si usa l'ultimo giorno disponibile, senza saltare la quota.
- A ciascuna scadenza si applica il valore della quota valido in quella data, senza proporzioni giornaliere.
- Una nuova quota con decorrenza futura non sostituisce retroattivamente quelle applicate alle scadenze precedenti.
- La maturazione avviene indipendentemente da data, importo e conferma dei trasferimenti effettivi.
- La maturazione non genera automaticamente movimenti o trasferimenti.

Esempio: quota di 300 euro fino al 15 giugno e di 200 euro dal 16 giugno, con maturazione a fine mese.
Il 30 giugno maturano 200 euro; le quote dei mesi precedenti restano invariate.

## Indicatori a una data

Per una data di riferimento uguale o successiva alla fotografia iniziale:

| Indicatore | Calcolo |
| --- | --- |
| Saldo reale | Saldo reale iniziale + movimenti confermati successivi alla fotografia e fino alla data di riferimento inclusa |
| Accantonamento previsto | Previsto iniziale + quote maturate dopo la fotografia e fino alla data di riferimento inclusa |
| Scostamento | Saldo reale − accantonamento previsto |

I movimenti futuri, anche se già confermati, non contribuiscono al saldo reale prima della propria data.
I movimenti da confermare non contribuiscono al saldo reale, anche se hanno una data già trascorsa.
Questa distinzione riguarda l'indicatore reale del fondo e non modifica implicitamente la semantica delle
normali proiezioni di Finance: un eventuale saldo previsionale deve essere distinto da quello reale.

Scostamento negativo significa accantonamento inferiore al programma; positivo significa superiore.
Ad esempio, saldo reale di 400 euro e previsto di 900 euro producono uno scostamento di −500 euro.
Versamenti saltati, parziali e prelievi non riducono il previsto: cambiano il reale e quindi lo scostamento.

## Trasferimenti

Si riutilizzano i [trasferimenti e gruppi di movimenti](Trasferimenti.md), senza una seconda registrazione
all'atto della conferma. Un trasferimento previsto rimane lo stesso trasferimento quando viene confermato.

- È possibile versare sul fondo e trasferire somme dal fondo verso un altro conto.
- Il versamento previsto può avere un importo diverso dalla quota mensile e può essere modificato prima della conferma.
- Un versamento saltato può essere conservato con importo zero, invece di cancellarlo.
- La creazione di un nuovo trasferimento mantiene il vincolo di importo strettamente positivo; per un prelievo si invertono origine e destinazione.
- Le modifiche dei movimenti collegati seguono il flusso assistito previsto dalla specifica dei trasferimenti.

La possibilità di conservare un versamento a zero è un requisito del flusso di accantonamento, non una
dichiarazione che ogni percorso attuale di creazione o modifica lo supporti già.
I trasferimenti non sono nuove spese o entrate economiche: spostano disponibilità tra conti.

## Verifiche previste per l'implementazione

- Fotografia iniziale senza doppio conteggio di movimenti o quote nello stesso giorno.
- Fine mese e giorni 29–31, inclusi febbraio bisestile e non bisestile.
- Cambio quota prima, dopo o esattamente nella data di maturazione, senza pro rata.
- Versamento previsto, confermato, parziale, aggiuntivo, saltato a zero e trasferimento inverso.
- Movimento confermato futuro escluso dal reale prima della sua data.
- Scostamento storico negativo conservato e previsto indipendente dai prelievi.
- Fondo distinto dalla liquidità disponibile e conteggiato una sola volta nel patrimonio.

La configurazione del fondo non genera trasferimenti mensili: questi restano movimenti separati, previsti
o confermati, gestiti tramite le funzioni esistenti.

## Primo blocco tecnico locale

`AccantonamentoCalculator` riceve fotografia iniziale, giorno mensile (null per fine mese), cronologia delle
quote e movimenti già valutati del solo conto interessato. Non effettua I/O né modifica i saldi degli altri conti.
Ogni decorrenza di quota sostituisce la precedente; decorrenze duplicate e scadenze prive di una quota valida
sono rifiutate, evitando una sottostima silenziosa. Una quota zero rappresenta un periodo senza maturazione.
Il servizio fornisce soltanto i movimenti del fondo ed effettua la valutazione delle relative formule.

## Persistenza e API locali

La migrazione `20261209095017_AddAccantonamenti` aggiunge `FondiAccantonamento` (un fondo per conto) e
`QuoteFondi` (una quota per decorrenza e fondo). Gli importi sono memorizzati in centesimi interi.
La configurazione del fondo conserva la propria fotografia senza riscrivere `Conto.InitialBalance` o movimenti.
Il saldo iniziale del conto ordinario resta memorizzato ma, per il fondo, la fonte autorevole è la fotografia.
La modifica generica di `Conto.InitialBalance` viene rifiutata per i fondi: usare la configurazione dedicata.
Un conto con `ChiusuraCiclo` non può diventare fondo; analogamente non si può aggiungere un ciclo a un fondo.

| Operazione | Endpoint |
| --- | --- |
| Lettura configurazione | `GET /Finance/BackEnd/Conto/{contoId}/Accantonamento` |
| Creazione o sostituzione completa | `PUT /Finance/BackEnd/Conto/{contoId}/Accantonamento` |
| Indicatori a una data (oggi se omessa) | `GET /Finance/FrontEnd/Conto/{contoId}/Accantonamento?date=2027-01-31` |

Il PUT riceve `SnapshotDate`, `InitialBalance`, `InitialExpected`, `DayOfMonth` (null per fine mese) e
`Quotas`, elenco di `ValidFrom`/`Amount`. L'intera cronologia viene sostituita con un unico salvataggio atomico;
il client deve pertanto ripresentare anche le quote precedenti che intende conservare. Non sono previste patch
implicite della cronologia. Previsto iniziale e quote sono non negativi; zero consente di sospendere la maturazione.
Occorre almeno una quota con decorrenza non successiva alla fotografia; importi con più di due decimali,
giorni fuori intervallo e decorrenze duplicate sono rifiutati prima di modificare la configurazione.

La lettura indicatori restituisce `Date`, `ActualBalance`, `ExpectedBalance` e `Difference`.
Il servizio valuta soltanto i movimenti confermati del conto, successivi alla fotografia e non successivi
alla data richiesta: formule non risolvibili nello storico inglobato, nel futuro o nei movimenti da confermare
non devono impedire il calcolo reale. Date precedenti alla fotografia producono 400, fondo/conto assente 404
e formula non valutabile nei movimenti inclusi 422. Le route usano la normale autorizzazione Finance.

## Home e proiezioni

La risposta del conto espone `IsAccantonamento`, `SnapshotDate` e gli indicatori `Accantonamento`.
Per un fondo, il `Balance` della home e della lettura conto è il saldo reale: fotografia più movimenti
confermati fino a oggi. Il confronto `(mp ...)` usa il saldo reale a fine mese precedente, se non anteriore
alla fotografia. Con fotografia futura gli indicatori sono assenti e la home indica che il reale non è
ancora disponibile, anziché mostrare come già presente un accantonamento futuro.

La home desktop mantiene tutti i conti nell'elenco e nei menu, ma presenta i fondi in una sezione separata
«Fondi accantonati — separati dalla liquidità disponibile». La card mostra reale, previsto maturato e
scostamento, rosso se negativo. Non viene introdotto un nuovo totale patrimoniale generale: il fondo rimane
una singola posizione, senza duplicare il suo valore in un conto tecnico.

Il dettaglio mensile è una proiezione: parte dal saldo reale della fotografia e include tutti i movimenti
successivi, anche da confermare e futuri. Quelli fino alla fotografia inclusa non vengono nuovamente valutati
o sommati. La pagina lo segnala esplicitamente e usa «Saldo previsto» anziché «Saldo attuale» nel riepilogo
mensile. Il periodo visibile è limitato inferiormente al giorno successivo alla fotografia; la richiesta
di un mese interamente precedente viene rifiutata con 400. Lo storico non viene cancellato e resta accessibile
tramite gestione/revisione dei movimenti, ma non costituisce una ricostruzione verificabile del fondo prima della fotografia.

## Configurazione desktop

Dal sottomenu del conto oppure dal menu contestuale della card, «Configura accantonamento…» apre la dialog
dedicata per i conti senza ciclo. Per creare un nuovo fondo si crea prima un conto ordinario, poi lo si configura.
La schermata espone fotografia, reale iniziale, previsto iniziale, giorno/fine mese e cronologia quote.

Le quote si selezionano nell'elenco e si aggiungono/aggiornano tramite decorrenza e importo; la stessa decorrenza
aggiorna la riga, una nuova decorrenza aggiunge un periodo senza rimuovere i precedenti. È possibile rimuovere
una quota dall'elenco; nessuna modifica viene persistita prima di «Salva». Una quota modificata nell'editor
deve essere aggiunta/aggiornata nell'elenco prima del salvataggio. Gli importi supportano selezione del testo
al focus e punto del tastierino come separatore decimale. Esc annulla; durante il salvataggio la chiusura è inibita.

Il salvataggio richiede conferma esplicita sul significato inclusivo della fotografia e sostituisce atomicamente
l'intera configurazione. Non ci sono retry automatici: in caso di esito incerto il salvataggio viene disabilitato
e si richiede di chiudere/riaprire per verificare lo stato server. Le modifiche dei trasferimenti e l'eventuale
registrazione a zero di un versamento saltato continuano a usare la gestione dei movimenti collegati.

## Rilascio

Distribuire prima il server con la migrazione, poi Finance.Desktop. Piano mirato:
`Deployment/Aruba/Plans/finance-accantonamenti.json`. Non usare il vecchio client per configurare il fondo.
La migrazione aggiunge soltanto le nuove tabelle; non converte automaticamente conti esistenti né crea quote
o trasferimenti. Nessun nuovo package runtime richiesto da questa funzionalità.

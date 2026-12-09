# Blocco 3 - scaletta e scheda voti del prototipo

## Funzionalità disponibili

Dal menu **Scaletta e voti** si prepara la suddivisione iniziale delle coreografie in blocchi
di dimensione scelta. Dal 2 dicembre 2026 la UI non propone più l'assegnazione manuale del blocco:
si riordina la scaletta con le frecce e si preme **Prepara blocchi** per ricavare numeri e blocchi.
Le colonne distinguono **Posizione scaletta**, **Numero scheda** e **Blocco**.
Prima dell'avvio uno spostamento effettivo revoca le conferme dei blocchi. Se numeri/blocchi
non corrispondono più all'ordine, si mostra **Da rigenerare** e conferma/avvio sono impediti
anche dalla persistenza. Tornando esattamente all'assetto coerente è sufficiente riconfermare.
Cambiare la capienza nella schermata richiede di applicarla con Prepara blocchi prima di proseguire.
**Conferma blocchi** convalida numeri e appartenenza; **Avvia manifestazione** è un
passaggio distinto e richiede blocchi confermati, criteri presenti, giurie di almeno tre
giudici e una sola categoria PRO. L'ordine operativo resta distinto dalla numerazione.
La capienza scelta viene salvata nell'archivio: 12 coreografie con capienza 5 generano blocchi
da 5, 5 e 2. Nuove coreografie ricevono numero successivo e occupano l'ultimo blocco solo
se non confermato, non inizializzato e con spazio disponibile; altrimenti aprono un nuovo
blocco supplementare da confermare. Le aggiunte successive possono riempire tale blocco.
Prima dell'avvio è possibile rigenerare anche blocchi confermati, previa conferma esplicita
della rinumerazione e della revoca delle conferme; l'ordine operativo viene conservato.
Eventuali schede già distribuite devono essere sostituite. Con capienza 5, l'ottava esibizione
diventa numero 8, terza del blocco 2. Dopo l'avvio la rigenerazione è vietata per preservare
schede e voti: gli spostamenti aggiornano esclusivamente l'ordine operativo. I blocchi
supplementari restano confermabili. Non sono necessarie migrazioni dell'archivio.

**Scheda voti** apre il blocco dell'esibizione selezionata: una riga per esibizione e una
colonna per ciascuna coppia giudice/criterio. Frecce precedente/successivo navigano i blocchi
confermati. Le colonne si adattano alla finestra, con scorrimento quando necessario.

- Voti 0–10, al massimo un decimale, punto o virgola; vuoto è diverso da zero.
- Il voto valido viene salvato lasciando la cella. Un errore blocca l'uscita dalla cella,
  mostra un popup di avviso oltre al messaggio in basso e seleziona il testo dopo OK.
  Il popup non si duplica in caso di validazione rientrante. Esc annulla l'edit non salvato.
- Invio passa al voto successivo oppure alla stessa colonna dell'esibizione successiva;
  Tab/Shift+Tab saltano le celle non modificabili.
- Due preferenze modificabili nella barra della scheda: direzione di Invio e colore della
  disciplina sulla prima colonna. Persistono localmente, non nell'archivio manifestazione.
- Conferma singola o delle righe complete; le incomplete restano aperte. La conferma non
  equivale alla chiusura della gara. La riapertura esplicita conserva i voti.

## Presenze e protezioni

### Avvisi per atleti in esibizioni ravvicinate

Dal 9 dicembre 2026 la scaletta mostra gli **Atleti** accanto alla coreografia e una colonna
**Avvisi vicinanza**. Il controllo usa le posizioni operative, non numero scheda o blocco,
e confronta le identità degli atleti anche fra scuole diverse. Non modifica l'ordine e non
impedisce preparazione, conferma, avvio o votazione.

La distanza è il numero di esibizioni interposte: due esibizioni consecutive hanno distanza zero.
Il selettore **Avvisa entro N esibizioni interposte** offre 2 (default) e 3, inclusi gli estremi;
è una scelta della finestra, non una nuova impostazione persistita. La soglia definitiva resta
da confermare con l'operatore. Gli avvisi mostrano posizione e nome dell'altra coreografia,
distanza e atleti comuni; tooltip e riquadro di dettaglio della riga selezionata rendono leggibili
anche gli elenchi lunghi. Si ricalcolano dopo
ogni spostamento o ritiro. Non presentate e squalificate non producono avvisi; la distanza
resta riferita alle posizioni visibili della scaletta, senza ricompattamenti impliciti.

Il pulsante **Ritira atleta…** permette di gestire le partecipazioni anche in modalità Gara,
senza dover entrare nelle anagrafiche. Vedere [ritiro selettivo](ScuoleECoreografie.md#ritiro-selettivo-dalle-esibizioni).

### Presentazione approvata (23 ottobre 2026)

La scheda riprende i due mockup in Assets: intestazione su due livelli con giudice unico
e criteri sottostanti; numero, nome, scuola/composizione ed etichette della gara sulla sinistra;
caselle voto distinte; totale, stato e azione Conferma/Riapri su ciascuna riga.
Conferma è disabilitato finché mancano voti richiesti. Dopo l'ultimo voto valido, Tab
porta al pulsante abilitato della riga; Invio e Spazio lo attivano. Shift+Tab permette
di tornare al voto precedente. I giudici assenti/non appartenenti alla giuria non
richiedono voti. La preferenza di Invio fra voti/esibizioni resta invariata nelle celle voto.
Il totale è la somma dei voti della scheda completa, non una classifica né una normalizzazione
delle giurie; per una scheda incompleta si mostra un trattino.

La variante neutra usa etichette colorate; l'altra estende il colore della disciplina
allo sfondo della colonna esibizione. La preferenza resta modificabile nella barra superiore.
La conferma delle righe complete è in basso, con conteggi; navigazione e comandi restano
visibili mentre scorrono le esibizioni. Presenze e sblocchi sono nel menu contestuale
del voto (tasto destro). I criteri troppo lunghi hanno un tooltip con il nome completo.
Le colonne si adattano allo spazio, con scorrimento quando giudici/criteri non entrano.
Il controllo WinForms sottostante resta lo stesso per conservare il comportamento di editing:
la nuova presentazione non cambia persistenza, conferma o validazione dei voti.

L'anagrafica giudici permette di indicare **Assente** senza decorrenza. La prima apertura
del blocco fotografa le presenze; riaperture successive non cambiano la scheda. Celle di
giudici assenti sono visibili ma disabilitate. Sono disponibili abilitazione della riga
e dell'intera colonna del giudice, limitate alla pagina. Senza voto inserito lo sblocco non
modifica la presenza; il primo voto rende obbligatori tutti i criteri di quel giudice.
Per segnare assente un giudice sulla riga occorre prima svuotarne esplicitamente tutti i voti.
Giudici non appartenenti alla giuria non diventano votanti tramite lo sblocco.

Dopo l'avvio non si aggiungono giudici e non si modificano i criteri. La giuria e i dati
strutturali delle coreografie con scheda già predisposta non si modificano; restano nome
e durata. La conferma protegge i voti fino alla riapertura esplicita.

## Persistenza e limiti del blocco

Formato SQLite v10: capienza persistita in EventState.BlockSize, oltre a stato manifestazione, blocchi, esibizioni, presenze per esibizione,
voti in decimi interi e stato confermato. Aggiornamento esplicito da v1–v4, transazionale,
con backup predefinito o rinuncia esplicita come nei blocchi precedenti. L'aggiornamento
degli archivi fino a v9 non ricompone i blocchi esistenti e imposta capienza iniziale 20,
poiché il valore precedentemente scelto non era memorizzato; una nuova preparazione lo aggiorna.

Prima di confermare voti viene salvata una copia SQLite consistente
`.before-confirm-<identificativo>.bak` accanto all'archivio. Un errore nella copia impedisce
la conferma. Non si cancellano copie. Questo è un presidio tecnico del prototipo, **non**
il catalogo separato dei backup né il ripristino guidato previsto dalle specifiche.

Restano fuori da questo blocco: orari, pause e premiazioni della scaletta; classifiche,
chiusura gara, esclusioni automatiche dei voti, squalifica/non presentata, notifiche e
catalogo/ripristino dei backup. Usare esclusivamente manifestazioni dimostrative.

## Prova manuale consigliata

1. Creare almeno due coreografie, tre giudici e verificare la giuria.
2. Preparare due blocchi, cambiare ordine e verificare Da rigenerare; preparare nuovamente, confermare e avviare.
3. Inserire voti con tastiera, inclusi zero, punto decimale e un valore errato; provare Esc.
4. Lasciare una riga incompleta e confermare quelle complete; provare modifica e riapertura.
5. Segnare un giudice assente prima di aprire un blocco nuovo, poi provare gli sblocchi.
6. Cambiare modalità Invio e colore; chiudere/riaprire il programma e verificare persistenza.

I test automatici verificano modello, migrazioni, salvataggi, conferme e controlli WinForms;
non sostituiscono la prova visuale e di usabilità sul PC dell'operatore.

Regressione validazione: il solo `EndEdit` non garantisce la validazione della cella WinForms.
Navigazione da tastiera, azioni e chiusura verificano esplicitamente il voto pendente prima di
concludere l'editor. Il cambio cella rispetta l'annullamento senza usare il setter che genera
un'eccezione quando la validazione viene rifiutata. Test con editor reale coprono Invio, Tab,
correzione successiva e tentativo di chiusura con voto non valido.

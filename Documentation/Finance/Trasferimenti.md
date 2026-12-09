# Finance — Trasferimenti e gruppi di movimenti

## Stato e perimetro

Decisioni approvate il 2 ottobre 2026. Prima implementazione delle sole API pubblicata e distribuita
con il commit `961dd7f`. Implementata la GUI di creazione trasferimenti: menu Conti,
pulsante nel dettaglio e menu contestuale delle card (questi ultimi precompilano la destinazione).
La dialog mostra i segni risolti tramite i parametri validi alla data scelta; salva i due movimenti
con una singola richiesta e mantiene aperto il dettaglio conto. Nessun invio automatico ripetuto
in caso di errore; un esito incerto richiede di verificare i movimenti prima di riprovare.
Implementate localmente le dialog di modifica assistita e cancellazione parziale dei gruppi,
raggiungibili dal dettaglio conto e dalla revisione movimenti. Il rilascio richiede prima il server
aggiornato (PATCH di gruppo con conferma atomica), poi il client; nessuna nuova migrazione.
Il 4 dicembre 2026 è stato approvato il flusso preventivo A/B/C e l'estensione alle occorrenze
pianificate descritti sotto. Sostituiscono il precedente salvataggio in due fasi: nessuna scrittura
deve precedere la scelta dell'ambito e la conferma finale. L'estensione alle pianificazioni
resta solo specificata: non è implementata né distribuita.
Questa specifica sostituisce la correlazione fra coppie di Movimenti precedentemente prevista,
non la correlazione fra Pianificazioni già esistente. Nessuna operazione dispone trasferimenti reali:
Finance registra o prevede soltanto i relativi movimenti.

## Creazione del trasferimento

Una singola operazione crea atomicamente due Movimenti su conti distinti. Tutti i conti sono
selezionabili: non si introducono abilitazioni o restrizioni per tipologia. Origine e destinazione
non possono coincidere. Importo strettamente positivo; data, descrizione e stato di conferma
inizialmente comuni, categoria nessuna. I movimenti possono successivamente avere date,
descrizioni e valori differenti.

Il sistema determina i segni secondo la semantica dei conti, non imponendo segni opposti:

| Origine → destinazione | Movimento origine | Movimento destinazione |
| --- | ---: | ---: |
| Carta → conto corrente | +importo | +importo |
| Conto corrente → carta | −importo | −importo |
| Conto corrente → conto corrente | −importo | +importo |
| Carta → carta | +importo | −importo |

La dialog mostra un riepilogo prima della creazione. Saldo o plafond insufficienti non bloccano
l'operazione: rimangono le normali segnalazioni di criticità. L'importo trasferito è uguale
economicamente sui due movimenti alla creazione; non è un vincolo permanente del gruppo.

- Da confermare: crea entrambi i Movimenti e il gruppo nella stessa operazione atomica.
- Già confermato: crea due Movimenti con valori costanti, senza gruppo.
- Un errore non deve lasciare un solo Movimento né un gruppo incompleto.

## Gruppo di movimenti correlati

Modello logico: `GruppoMovimenti` con identificativo e membri; sul Movimento un riferimento
opzionale al gruppo. Ogni Movimento appartiene al massimo a un gruppo. Non esistono archi
A–B, distinzione diretto/indiretto o propagazione a tappe: tutti i membri sono correlati.
Un gruppo con meno di due membri viene rimosso; l'eventuale superstite resta indipendente.
Il gruppo non è una Pianificazione e non impone uguaglianza di importo, data o descrizione.

### Conferma

Confermare un membro conferma automaticamente tutti i membri, anche futuri e anche con formule
già costanti. Si congelano le formule ai rispettivi valori mantenendo le date, si impostano
i Movimenti come confermati e si rimuovono i collegamenti operativi alle Pianificazioni e il gruppo.
Tutto avviene atomicamente: se un membro non è consolidabile non si modifica alcun membro.
La conferma non rende i dati immutabili e non equivale necessariamente all'avvenuto accredito:
rimane possibile bonificare in seguito anche un Movimento futuro confermato.

### Modifica assistita

Prima di salvare il movimento selezionato, se appartiene a un gruppo si propone:

- **A - Modifica solo questo:** salva soltanto il movimento iniziale, mantenendo il collegamento.
- **B - Modifica anche i collegati:** mostra l'anteprima dell'intervento sul movimento iniziale
  e sui correlati. Ogni membro mostra conto e valori attuali, una selezione di inclusione e
  campi indipendenti precompilati con i nuovi valori delle sole proprietà modificate.
- **C - Annulla:** non scrive nulla, nemmeno sul movimento iniziale; torna alla maschera di modifica.

Le proprietà non modificate restano invariate. Per gli importi si rispetta la semantica del conto,
lasciando comunque modificabile la proposta: la correlazione generica non impone importi uguali.

L'utente può, ad esempio, assegnare descrizioni diverse o anticipare di un giorno la data del
movimento sulla carta rispetto all'accredito. Può escludere singoli membri o annullare l'intervento.
Solo alla conferma finale tutti gli aggiornamenti selezionati, incluso quello iniziale, vengono
salvati atomicamente. In caso di errore nessuno viene applicato e la dialog resta aperta per correggere.
Non si ripropongono ricorsivamente i membri già elaborati.

### Eliminazione selettiva

Prima di cancellare si offre la stessa scelta: **solo questo**, **anche i collegati**, **annulla**.
Nel secondo caso si mostra l'intero gruppo, con il Movimento iniziale già selezionato e
selezione indipendente dei membri. Annullare non modifica nulla. Si eliminano atomicamente
solo i Movimenti scelti; i superstiti conservano il gruppo se sono almeno due. Non occorre
ricostruire collegamenti transitivi. Con zero o un superstite il gruppo viene eliminato.

## Occorrenze pianificate - approvazione del 4 dicembre 2026

Il collegamento a un gruppo e il collegamento a una Pianificazione sono dimensioni distinte,
eventualmente presenti entrambe. La UI deve proporre esplicitamente l'ambito, non trattare
automaticamente tutte le occorrenze come membri di un trasferimento.

| Operazione | Ambiti proposti |
| --- | --- |
| Eliminazione | Solo questa occorrenza; questa e le successive; intera pianificazione |
| Modifica importo | Solo questa occorrenza; questa e le successive |
| Cambio data | Solo questo movimento; ripianifica da questa occorrenza in avanti |
| Annullamento | Nessuna scrittura, inclusa la modifica iniziale |

Le occorrenze già confermate restano intatte, anche se future o se si elimina l'intera
pianificazione. Una bonifica esplicita di un movimento confermato resta una normale operazione
puntuale, non viene inclusa automaticamente nelle modifiche di serie.
Gli ambiti sulle ricorrenze sono proposti solo quando esiste ancora un legame operativo;
la conferma lo rimuove e non si deve ricostruirlo per somiglianza di descrizione/data/importo.

**Solo questa occorrenza** non deve cambiare la definizione della serie né la Voce ricorrente
richiamata dalla formula. Una quota zero conserva la traccia di un versamento saltato;
la creazione di un nuovo trasferimento continua a richiedere un importo positivo, invertendo
origine/destinazione per un prelievo. Le limitazioni specifiche dei pedaggi sconosciuti restano valide.

**Da questa in avanti** conserva le occorrenze precedenti e tutte quelle confermate.
La modifica dell'importo riguarda solo il campo scelto; gli altri dati e le personalizzazioni
non coinvolte devono rimanere invariati. Le sovrascritture di eccezioni manuali sono esplicite
nell'anteprima. Non si modifica implicitamente una Voce ricorrente condivisa da altre serie.

**Ripianifica da qui** usa la nuova data come riferimento mantenendo la frequenza e l'intervallo:
mensile dal 10 al 15 significa scadenze successive al 15, non uno spostamento indiscriminato
di cinque giorni. L'anteprima deve mostrare tutte le date risultanti e le occorrenze escluse
perché confermate. La Periodicita può essere condivisa: non va mutata alterando altre serie.
I casi particolari (fine mese, giorno 29/30/31, scadenze spostate oltre ValidTo, eccezioni già
spostate manualmente) devono avere una regola esplicita prima di implementare la rigenerazione;
non si considerano già approvate nuove regole di proroga o recupero delle scadenze.

L'eliminazione dell'intera pianificazione riguarda la definizione e le sue occorrenze gestite
non confermate, senza eliminare movimenti confermati né le pianificazioni correlate.
L'eliminazione da questa occorrenza deve impedire che una successiva rigenerazione ricrei le
occorrenze cancellate; analogamente le eccezioni puntuali non devono essere perse silenziosamente.

Se sono presenti anche correlati, una seconda sezione della stessa anteprima permette di scegliere
quali coinvolgere e come modificarli. La sola ambiguità nel riconoscere una coppia non autorizza
la modifica dell'intera serie. L'utente deve scegliere l'ambito più ampio esplicitamente.
Nessuna propagazione automatica a ricorrenze non selezionate. Un'unica conferma finale applica
tutto oppure nulla: anche la modifica iniziale partecipa alla stessa transazione.

### Verifica delle API e del modello (aggiornata al 9 dicembre 2026)

- `Movimento` conserva separatamente `GruppoMovimentiId` e `PianificazioneId`.
  `CorrelazionePianificazione` collega le definizioni delle serie, non una coppia certa di
  occorrenze: non esiste un identificativo persistito del ciclo/occorrenza comune per accoppiarle.
- `MovimentoConfigurationDto` espone il gruppo ma non la pianificazione; il modello desktop
  `MovimentoEdit` ora acquisisce il gruppo. Resta da estendere il contesto con la pianificazione.
- Il client consulta e invoca le API di gruppo per modifica e cancellazione assistita;
  i movimenti indipendenti mantengono le operazioni singole. La conferma usa la logica di gruppo.
- GET/PATCH/DELETE `BackEnd/GruppoMovimenti` permettono già lettura e operazioni selettive atomiche:
  per B il PATCH può includere anche il membro iniziale, senza salvarlo prima separatamente.
- `FrontEnd/Pianificazione` offre GET lista/dettaglio, POST creazione, POST Preview della creazione
  e DELETE con `deleteMovimenti`. Non ci sono PATCH di serie, cutoff per occorrenza o anteprima
  di modifica/eliminazione/ripianificazione. Preview della creazione non è una preview di modifica.
- La DELETE corrente con `deleteMovimenti=true` rimuove tutti i movimenti ancora collegati;
  non filtra esplicitamente `IsConfirmed`. Normalmente la conferma stacca la pianificazione,
  ma la nuova protezione deve essere esplicita e testata, non basata solo su questa consuetudine.
- La conferma di gruppo comprende membri futuri, congela le formule e scioglie il gruppo.
  Togliere successivamente la conferma non ricrea i legami. La correlazione fra pianificazioni
  non equivale a questa espansione. Nessuna deduzione sui dati di produzione è stata effettuata.

### Sequenza tecnica e attività residue

1. Completato per i gruppi espliciti: contesto nel client e flusso A/B/C riusando gli endpoint atomici.
   L'anteprima elenca valori attuali e proposti; Personalizza apre l'editor del singolo correlato senza scritture.
   Per correggere il movimento iniziale si annulla e si torna all'editor di partenza.
2. Definire un'anteprima di impatto senza scritture e un comando di applicazione unico per gli ambiti
   della pianificazione, con protezione dei confermati, delle eccezioni e delle serie condivise.
3. Rappresentare in modo affidabile l'identità delle occorrenze e i collegamenti fra quelle di serie
   correlate; non accoppiare automaticamente per sola uguaglianza della data o dell'importo.
4. Collegare la UI alla preview; al salvataggio rivalidare esistenza, legami, stato e valori originari.
   Se l'archivio cambia nel frattempo, richiedere un'anteprima aggiornata anziché applicare una scelta obsoleta.

Route e DTO nuovi, gestione delle eccezioni persistenti e segmentazione temporale della serie
restano scelte implementative da definire; non sono descritti come API già disponibili.

## Client desktop

La stessa dialog è raggiungibile da:

- menu `Conti → Trasferimento…`;
- pulsante `Trasferimento…` nel dettaglio conto;
- menu contestuale della card, tasto destro → `Trasferimento…`.

Gli ultimi due accessi precompilano il conto come destinazione, comunque modificabile.
Default: data odierna, importo zero (da correggere prima del salvataggio), descrizione vuota,
Confermato non selezionato. Origine e destinazione sono modificabili.

Nei campi numerici di inserimento/modifica Movimento e della dialog Trasferimento:

- acquisendo il focus si seleziona l'intero testo;
- il separatore decimale del tastierino viene interpretato come virgola nel formato italiano.

Queste regole riguardano il controllo numerico, non il parser delle Formule o i formati delle API.

## API e persistenza

L'orchestrazione resta nei Controller, con Service.Operation/Repository.Transaction condivise,
senza operazioni annidate. Non sono autorizzate bonifiche automatiche dei movimenti esistenti.
La conferma valuta i valori prima di applicare le scritture del gruppo.

- `POST /Finance/BackEnd/Trasferimento`: OrigineName, DestinazioneName, Amount, Date,
  Description, IsConfirmed (default false). Restituisce `201` con i due Movimenti, origine prima.
- `GET /Finance/BackEnd/GruppoMovimenti/{id}`: membri attuali, dati e formule per la modifica assistita.
- `PATCH /Finance/BackEnd/GruppoMovimenti/{id}`: Items con Id e Changes (campi del normale
  UpdateMovimentoRequest). Modifica solo i membri selezionati, atomicamente. IsConfirmed non è
  ammesso sui singoli Items. Il parametro opzionale Confirm (default false) conferma tutto il gruppo
  dopo gli aggiornamenti nella stessa transazione: restituisce 204, avendo sciolto il gruppo.
  Senza Confirm restituisce il gruppo aggiornato. La GET include importi valutati e avvisi.
- `DELETE /Finance/BackEnd/GruppoMovimenti/{id}`: body Ids, selezione non vuota e senza duplicati;
  tutti gli identificativi devono appartenere al gruppo. Risposta `204`.
- `POST /Finance/BackEnd/Movimento/Consolida`: il comando esistente espande la selezione ai gruppi,
  deduplica i membri e restituisce il numero effettivo di movimenti confermati.
- `PATCH /Finance/BackEnd/Movimento/{id}` con IsConfirmed=true applica la medesima conferma del gruppo.
  La normale DELETE singola mantiene la pulizia del gruppo superstite.

Le risposte configurazione e timeline dei Movimenti espongono GruppoMovimentiId opzionale.
Nel nuovo flusso sia A sia B usano il PATCH di gruppo, con uno o più elementi selezionati.
Si consulta il gruppo prima di scrivere e si invia un unico PATCH includendo il movimento iniziale e i correlati scelti,
senza uguaglianze imposte dal server. Le operazioni combinate sulle pianificazioni richiedono
un nuovo confine atomico; concatenare chiamate già committate non soddisfa il requisito.
Non viene introdotto un endpoint generico per raggruppare retroattivamente movimenti esistenti.

Errori: `400` input/selezione non validi, `404` risorsa mancante, `422` errore di valutazione durante
la conferma. Autenticazione Finance esistente obbligatoria. Nessuna scrittura nelle GET.
Il segno è ricavato dal profilo carta a saldo/revolving alla data richiesta, usando i parametri
esistenti (nessun parametro di abilitazione nuovo); in assenza di profilo il conto ha semantica ordinaria.

Migrazione AddGruppiMovimenti: tabella GruppiMovimenti e FK nullable su Movimenti con indice e
SetNull alla rimozione del gruppo. Nessun raggruppamento o modifica automatica dei dati preesistenti.

## Verifiche

Verifica storica della prima implementazione: 241 test API e 5 test DataModel, compresi segni,
rollback, conferma futura, eliminazione parziale e persistenza della modifica iniziale quando
fallisce la seconda fase. Quest'ultimo caso descrive il vecchio flusso, non il nuovo requisito.
Il 4 dicembre sono stati rieseguiti con esito positivo 28 test locali dei trasferimenti, incluso
PATCH con conferma del gruppo. Non provano la nuova UI o la ripianificazione, ancora da implementare.
Verifica del 9 dicembre: 123 test desktop e tutti i 293 test API (di cui 30 sui trasferimenti) superati.
Coperti annullamento senza scritture, invio atomico della selezione, segni e conservazione dei campi
non modificati, rollback complessivo e modifica con conferma di tutto il gruppo. Resta la prova manuale
di usabilità della nuova anteprima; le pianificazioni non fanno parte di questo blocco.

Verificare: segni nelle quattro combinazioni, conti uguali e importi non positivi rifiutati;
rollback di creazione/conferma/modifica complessiva/eliminazione; conferma di membri futuri;
date preservate; rimozione legami; modifica indipendente e annullamento prima di ogni scrittura;
eliminazione parziale con due, uno o zero superstiti; accessi GUI e default;
selezione testo e separatore del tastierino. Nessun deploy o import è implicato da questa specifica.

Per la nuova pianificazione aggiungere test su ambito puntuale/da qui/intero, confermati anche futuri
preservati, zero e prelievi, riancoraggio mensile/settimanale/annuale, fine mese, orizzonte di validità,
eccezioni conservate, nessuna duplicazione alla rigenerazione, Periodicita e Voci condivise immutate,
identificazione non ambigua dei correlati, preview senza scritture e conflitti tra preview e applicazione.

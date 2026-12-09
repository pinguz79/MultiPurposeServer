# Scuole e coreografie - blocco 1 del prototipo

Implementazione richiesta da Marco il 22 ottobre 2026. Questa pagina descrive la
funzionalità da provare, senza attribuire nuove approvazioni al cliente.

## Flusso disponibile

Dal 1 dicembre 2026 gli elenchi hanno una ricerca rapida per frammenti di testo, senza
distinzione tra maiuscole e minuscole. Più parole devono comparire tutte, anche in ordine diverso.
Gli atleti si cercano per nome/cognome, le scuole per nome e le coreografie per nome o atleti.
Atleti e coreografie hanno anche il filtro scuola, combinabile con il testo e mantenuto dopo Aggiorna.
La scuola dell'atleta è dedotta dalle coreografie: un atleta associato a più scuole compare per
ognuna, senza duplicati. Tutte le scuole include anche chi non ha coreografie; Senza coreografie
permette di individuare specificamente questi atleti. Azzera ricerca ripristina testo e scuola.
Nella classifica della singola gara si cerca il nome della coreografia: il filtro non ricalcola
posizioni, punteggi o condizioni di chiusura. La stampa, come per la vista podio, mostra le righe
visibili: azzerare la ricerca per stampare tutta la classifica.
I contatori distinguono elementi visibili e totali. Le ricerche non scrivono nell'archivio.
La funzionalità è indipendente dalla griglia sperimentale; su quel branch i filtri di colonna
si aggiungono alla ricerca rapida e mantengono il proprio comando di azzeramento.

1. Creare o aprire un archivio dimostrativo; il formato corrente è v10.
2. Nel menu Anagrafiche inserire scuole, atleti, discipline, categorie e livelli.
3. Aprire Coreografie, scegliere Nuova coreografia e compilare nome, scuola,
   disciplina/categoria/livello, composizione, durata e componenti.
4. Salvare, oppure annullare senza scritture. Modifica e doppio clic riaprono la scheda.

I cataloghi vengono riletti a ogni apertura della scheda. **Aggiungi atleta** apre
l'anagrafica atleti senza chiudere la coreografia: al ritorno aggiorna l'elenco mantenendo
campi, filtro e componenti selezionati. I nuovi atleti non vengono selezionati automaticamente.
Per aggiungere elementi mancanti negli altri cataloghi, chiudere la scheda,
inserirli dall'anagrafica e riaprirla.
Il salvataggio è disabilitato quando manca un intero catalogo necessario.
La chiusura dopo modifiche richiede conferma di abbandono.

Il filtro atleti cerca parti di nome e cognome senza distinguere maiuscole/minuscole.
Più parole devono essere tutte presenti, in qualsiasi ordine (es. "rossi anna").
Non cerca nelle scuole o nelle altre informazioni visualizzate. Cambiare filtro non
modifica la selezione: il salvataggio include anche gli atleti selezionati non visibili.
Il contatore mostra visibili, totale e selezionati; svuotare il filtro ripristina l'elenco.

## Regole applicate

- Una scuola per coreografia. Nessun legame esclusivo atleta/scuola (DS-053).
- Assolo: un atleta; Duo: due; Gruppo: almeno tre. Non si ricava la composizione dal
  testo della disciplina: Assolo/Duo può restare una disciplina unica.
- Nome, scuola, disciplina, categoria e livello obbligatori.
- Nessun atleta ripetuto nella stessa coreografia.
- Stessi atleti nella stessa gara ammessi con nomi diversi (DS-040).
  Il duplicato con identico nome e insieme di componenti viene rifiutato, indipendentemente
  dall'ordine dei componenti. Nessun vincolo generale sul nome tra composizioni diverse.
  Il confronto dei nomi ignora maiuscole/minuscole e spazi esterni, come nei cataloghi.
- Durata in minuti/secondi, anche zero, senza range regolamentare o avvisi (DS-059).
- Aggiornare una coreografia conserva l'identificativo; cambiare i componenti non elimina
  le persone dall'anagrafica. Un riferimento mancante impedisce l'intero salvataggio.
- Nome scuola obbligatorio e univoco ignorando maiuscole/minuscole: scelta iniziale del
  prototipo coerente con gli altri cataloghi, da verificare nell'uso.

L'elenco mostra scuole, classificazione e componenti delle coreografie. Il riepilogo
conta atleti partecipanti distinti e anagrafica completa separatamente, segnalando quanti
atleti rappresentano più scuole. Nella selezione dei componenti compaiono numero di
coreografie e scuole rappresentate; gli omonimi sono distinti da un identificativo breve.
Non vengono introdotte quote o regole di pagamento.

## Verifiche e limiti

Test di modello, persistenza e GUI: cardinalità, durata, duplicati, riuso degli atleti,
aggiornamenti atomici, conservazione delle identità, precompilazione e salvataggio
della scheda, migrazione v1/v2 e cataloghi mancanti.

Prova manuale: creare due scuole e tre atleti; inserire un duo, cambiarne un componente
e riaprire l'archivio. Inserire gli stessi atleti in una seconda coreografia con nome
diverso e scuola diversa; verificare riepilogo e associazioni. Provare a salvare un duo
con un solo componente e un duplicato esatto: nessuna scrittura deve essere effettuata.

Gare derivate e giurie sono ora disponibili nel blocco [Gare e giurie](GareEGiurie.md).
Dal 17 novembre 2026 è disponibile **Elimina** nelle anagrafiche scuole/atleti e nelle
coreografie, con conferma esplicita. Le scuole utilizzate da coreografie non possono
essere eliminate; nel modello corrente il legame scuola/atleta passa dalle iscrizioni,
non esiste un'associazione diretta. Nessuna cancellazione a cascata di altre anagrafiche.
Le coreografie si eliminano solo prima dell'avvio della manifestazione: si rimuovono
iscrizione e appartenenza alla scaletta, conservando tutti gli atleti. L'ordine viene
ricompattato, il blocco interessato richiede nuova conferma e quelli vuoti vengono rimossi.
Una gara rimasta vuota libera giuria locale e colore. Dopo l'avvio usare gli esiti reversibili
Non presentata/Squalificata. Non disponibili ripristino guidato dei backup, notifiche o gestione completa
delle partecipazioni per scuola. Solo dati dimostrativi; verifica visiva e di usabilità
con l'operatore ancora necessaria.

## Eliminazione guidata degli atleti

Prima dell'avvio della manifestazione, Elimina nell'anagrafica atleti mostra un riepilogo
scorrevole delle coreografie coinvolte, con scuola e combinazione disciplina/categoria/livello:

- assolo: eliminazione della coreografia;
- duo: trasformazione in assolo;
- gruppo di tre: trasformazione in duo;
- gruppo più numeroso: rimozione del componente, mantenendo il gruppo.

Disciplina, categoria, livello e gli altri atleti non cambiano. I blocchi interessati
richiedono riconferma; le iscrizioni eliminate vengono rimosse dalla scaletta, ricompattando
l'ordine senza rinumerare i numeri identificativi delle altre esibizioni.
Le gare rimaste vuote liberano giuria locale e colore.

Annulla non scrive nulla. Confermando, il sistema ricontrolla lo snapshot approvato e lo
stato della manifestazione, crea un backup SQLite consistente accanto all'archivio
(`.before-athlete-delete-<atleta>-<identificativo>.bak`) e applica tutto in una transazione.
Se backup o modifica falliscono, i dati originali restano invariati. Un eventuale backup
già completato viene conservato anche dopo un errore successivo. Il percorso è mostrato
dopo la cancellazione; per recuperarlo occorre lavorare su una copia del backup come archivio
`.skating`, senza sovrascrivere l'originale. Non viene introdotto il catalogo generale dei backup.

Uno snapshot superato richiede una nuova anteprima. Le modifiche che creerebbero coreografie
duplicate vengono respinte atomicamente. Dopo l'avvio, anche la cancellazione guidata di un
atleta non iscritto è bloccata. La funzione è indipendente da AdvancedDataGridView e non
richiede migrazioni dell'archivio.

## Ritiro selettivo dalle esibizioni

Dal 9 dicembre 2026 **Ritira dalle esibizioni…** nell'anagrafica atleti e **Ritira atleta…**
nella scaletta aprono una procedura distinta dall'eliminazione anagrafica. Mostra tutte le
partecipazioni, anche con scuole diverse, senza preselezionarle. Si scelgono solo le coreografie
da cui rimuovere l'atleta; anagrafica e partecipazioni escluse restano invariate.

La procedura è disponibile anche dopo l'avvio e dopo la predisposizione della scheda voti.
Sono protette le esibizioni con almeno un voto (anche zero o parziale), confermate, appartenenti
a gare chiuse o con stato Non presentata/Squalificata. Il motivo è visibile accanto alla riga.
Un assolo non può restare senza componenti: viene indicato di usare Non presentata, senza
cancellare automaticamente né la coreografia né l'atleta.

L'anteprima mostra gruppo di tre → duo, duo → assolo oppure riduzione dei componenti del gruppo.
Il salvataggio richiede conferma esplicita, rivalida stato e snapshot delle partecipazioni
selezionate sotto transazione, crea un backup `.before-athlete-withdrawal-<atleta>-<identificativo>.bak`
accanto all'archivio e applica tutto oppure nulla. Un backup già creato resta conservato anche
se l'operazione fallisce successivamente. Le coreografie duplicate risultanti sono rifiutate.

Disciplina, categoria, livello, gara, giurie, ordine, numeri e blocchi restano invariati;
le schede già distribuite non vengono rigenerate. Nessuna migrazione dell'archivio.
Il cambio automatico di gara in base alla composizione (punto 8 del feedback) è sospeso,
non è incluso in questa funzione. L'interfaccia lo segnala esplicitamente.

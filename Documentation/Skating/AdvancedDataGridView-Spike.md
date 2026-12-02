# Prova AdvancedDataGridView

Branch sperimentale `codex/skating-advanced-datagridview`, separato dalla preview.3
consegnata al cliente. Non rappresenta ancora l'adozione generale della libreria.

## Perimetro

- Elenchi Coreografie e Gare: menu nelle intestazioni per ordinamento e filtri Excel-like,
  selezione dei valori, filtri testuali e condizioni personalizzate.
- Filtri combinabili su nome, scuola, disciplina, categoria, livello, composizione e atleti.
- Nelle gare: disciplina, categoria, livello, numero di coreografie/giudici, giuria e
  configurazione; conteggi tipizzati numericamente, colori conservati dopo filtro e ordinamento.
- Doppio click sulle gare filtrate apre la giuria in modalità Anagrafica e la classifica
  in modalità Gara, sempre riferite alla combinazione selezionata.
- Ordinamento multicolonna supportato dalla sorgente DataView e dalla libreria.
- Contatore righe visibili/totali e comando «Azzera filtri e ordinamento».
- Aggiorna conserva filtro, ordinamento e selezione, se l'identità selezionata è ancora visibile.
- Modifica, elimina e doppio click risolvono sempre l'identità della riga visibile.
- Stato della vista mantenuto solo durante l'apertura della finestra; nessuna persistenza dei filtri.
- Durata ancora visualizzata m:ss: filtro e ordinamento disabilitati su questa sola colonna,
  evitando l'ordinamento lessicografico errato. Eventuale supporto tipizzato da valutare dopo la prova.

Nessuna modifica a schema, archivi esistenti, scaletta, scheda voti, calcolo delle classifiche
o colori assegnati alle gare. Non vengono ancora sostituite le altre griglie.

## Dipendenza e distribuzione

[DG.AdvancedDataGridView 1.2.32219.20](https://www.nuget.org/packages/DG.AdvancedDataGridView/1.2.32219.20),
[sorgente ufficiale](https://github.com/davidegironi/advanceddatagridview), licenza Ms-PL.
Versione fissata, riferimento solo nel progetto Desktop. Nessuna dipendenza dal server MPS.

La proiezione di presentazione usa DataTable/DataView in memoria: la List precedente non
implementava ordinamento e filtro richiesti dalla libreria. Il modello applicativo rimane invariato.
Menu localizzati in italiano all'avvio; traduzioni compilate nel client, nessun download a runtime.

Il publish deve includere `AdvancedDataGridView.dll` nella cartella `App` e la directory
`App/ThirdParty` con licenza e attribuzione. Non distribuire solo l'eseguibile.

## Verifica e prova manuale

Test automatici su filtri combinati, ordinamento, refresh con selezione, azzeramento dopo
zero risultati, eliminazione filtrata, doppio click dopo ordinamento e apertura menu.
Le gare includono verifiche su ordinamento numerico, colori e destinazione del doppio click
in entrambe le modalità operative.
I test usano archivi temporanei, mai i dati della manifestazione reale.

Per la prova manuale aprire preferibilmente una copia dell'archivio, quindi Coreografie:

1. Filtrare scuola e livello insieme con le frecce nelle intestazioni.
2. Cercare parte del nome e provare un filtro che non restituisca risultati.
3. Ordinare più colonne, verificando la priorità percepita dei criteri.
4. Selezionare una riga, premere Aggiorna e poi fare doppio click.
5. Azzerare la vista e verificare che tutte le coreografie tornino visibili.
6. Valutare leggibilità, dimensioni dei menu e fluidità sul monitor usato in gara.

Restano da validare con l'operatore usabilità, priorità degli ordinamenti e resa DPI reale;
non sono ancora stati misurati carichi con migliaia di coreografie né verificata l'esperienza
del designer Visual Studio. L'estensione alle altre anagrafiche dipende dall'esito della prova.

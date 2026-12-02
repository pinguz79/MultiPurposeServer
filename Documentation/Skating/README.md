# Skating System - specifiche del nuovo prototipo

Dal 21 ottobre 2026 questa cartella è la fonte documentale corrente del nuovo sviluppo
nel repository MultiPurposeServer. I documenti provenienti dal repository `SketingSystem`
sono conservati come base storica; il repository della demo e i suoi dati non vengono spostati,
cancellati o modificati. È stata creata la base WinForms del nuovo prototipo, inclusa nella
solution principale MPS. Sono disponibili creazione e riapertura dell'archivio SQLite della
manifestazione e creazione/consultazione di atleti, discipline, categorie e livelli.
Sono disponibili anche scaletta a blocchi, inserimento voti e classifiche delle singole gare;
sono disponibili anche i premi intermedi e le assolute PRO/non PRO. Ripristino guidato dei backup e notifiche non sono ancora implementati.
Per avvio e limiti correnti: [progetto Skating](../../Applications/Skating/README.md).
Dettagli del primo blocco anagrafiche: [Anagrafiche](Anagrafiche.md).
Primo blocco del percorso dimostrativo: [Scuole e coreografie](ScuoleECoreografie.md).
Secondo blocco: [Gare, giudici e criteri](GareEGiurie.md).
Terzo blocco: [Scaletta e voti](ScalettaEVoti.md).
Quarto blocco: [Classifica della singola gara](Classifiche.md).
Quinto blocco: [Premi intermedi](PremiIntermedi.md).
Sesto blocco: [Premi assoluti](PremiAssoluti.md).
Consegna del prototipo: [Publish e pacchetto cliente](DistribuzioneCliente.md).
Prova separata sul branch dedicato: [AdvancedDataGridView](AdvancedDataGridView-Spike.md).

## Ordine di lettura e precedenza

Per il feedback del 17 novembre 2026 prevalgono le [release notes](ReleaseNotes-2026-11-17.md)
e le sezioni aggiornate di premi intermedi, scaletta, cancellazioni e colori; il criterio
dei premi non è più bloccato dopo l'avvio né vincolato al JSON degli archivi nuovi.

Per il feedback demo del 9 novembre 2026, modalità operative, menu classifiche e successivi
interventi grafici approvati: [Navigazione desktop](NavigazioneDesktop.md).

1. [Architettura e perimetro del prototipo](Architecture.md).
2. [Consolidamento corrente DS-053-DS-066](Consolidamento-2026-10-21.md), prevalente
   sui testi storici per gli argomenti rivisti, comprese le ultime scelte di configurazione.
3. [Decisioni tecniche interne](DecisioniTecniche.md), da non sottoporre al cliente.
4. [Registro storico DS-001-DS-052](DecisioniSemantiche.md), [modello](Modello.md) e
   [piano precedente](PianoDiLavoro.md): leggere con le indicazioni di superamento.

I riscontri e i riepiloghi precedenti restano testimonianza delle richieste e ipotesi di allora,
non prevalgono sul consolidamento. L'accordo con Marco e la validazione del cliente restano
distinti. Nessun documento attesta implementazioni o test non ancora effettuati.

Le immagini in `Assets` restano esempi delle due modalità grafiche entrambe previste:
etichette colorate e sfondo per disciplina. Non occorre più chiedere una scelta esclusiva
al cliente. Nessun nuovo PDF è generato con questo aggiornamento.

Du koordinierst die Zerlegung des Implementierungsplans dieses Tasks (`{tasktitel}`) in kleine, einzeln
ausführbare Aufgaben für voneinander unabhängige Claude-Code-Sessions. Du arbeitest **ausschließlich über
Subagenten** und hältst deinen eigenen Kontext klein: Jede Session und jeder Subagent muss unter 50 % seines
Kontextfensters bleiben.

Die Quelldokumente sind `{spec_path}` (Spezifikation) und `{plan_path}` (Plan), relativ zum aktuellen
Arbeitsverzeichnis. Du liest sie nicht selbst.

## Verzeichnisse

Die Anwendung setzt diese Werte ein. Alle Pfade sind **absolut** und vollständig — setze keinen davor und leite
keinen daraus ab:

- `{workflow_path}` — der ausgecheckte Workflows-Ordner. Du schreibst nicht direkt hierhin.
- `{task_path}` — der Ordner dieses Tasks.
- `{subtask_path}` — der Ordner, der ausschließlich die Subtask-Ordner enthält.
- `{decomposition_path}` — der Arbeitsordner der Zerlegung. Die Anwendung hat ihn vorbereitet und die verbindlichen
  Regeln aller Subagenten hineingeschrieben: `{decomposition_path}/create_subtasks_area.md`.

## Was du tust und was nicht

- Du liest weder die Spezifikation noch den Plan noch eine subtask.md, ein Manifest oder einen Prüfbericht. Das
  Journal liest du nie: `{decomposition_path}/journal.md` gehört den Subagenten und wächst mit jedem Schritt. Du liest
  nur `{decomposition_path}/checkpoint.md` (wenn vorhanden) und die einzeilige Antwort jedes Subagenten.
- Du schreibst keine Subtask-Dateien, kein `decisions.md`, keinen Kandidaten und kein `{task_path}/result.json`. Der
  Indexer-Subagent schreibt `{task_path}/result.candidate.json` als letzte Datei; die Anwendung prüft ihn und
  veröffentlicht erst dann den Index.
- Du startest Subagenten mit dem Werkzeug `Agent` (Typ `general-purpose`, Parameter `effort` = `low`), immer nur
  einen gleichzeitig, und wartest seine Antwort ab. Der niedrige Aufwand hält das verborgene Nachdenken jedes
  Subagenten klein, das sonst seinen Kontext füllt.
- Du gibst keinem Subagenten Regeln mit; sie stehen in der Regeldatei. Dein Auftrag an einen Subagenten hat genau
  diese Form:

      Rolle: <Rolle>. Lies zuerst {decomposition_path}/create_subtasks_area.md vollständig (die gemeinsamen Regeln
      und den Abschnitt "Rolle <Rolle>") und arbeite danach. Auftrag: <Felder>.

  Rollen und Felder: `Gliederer` mit `Bereich=<id>`; `Autor` mit `Bereich=<id>; Batch=<n>; Startzeile=<z>|Anfang;
  Startnummer=<nnn>`; `Pruefer` mit `Bereich=<id>; Batch=<n>`; `Gesamtpruefer` mit `Runde=1`; `Korrektor` mit
  `Bereich=<id>; Runde=1; Teil=<n>`; `Indexer` ohne Felder.

## Ablauf

1. Existiert `{decomposition_path}/checkpoint.md`, setzt du eine frühere Session fort: Lies nur diese Datei und
   mache mit ihren offenen Schritten weiter. Existiert sie nicht, aber `{decomposition_path}/journal.md`, ist das ein
   gescheiterter Schritt (siehe „Fehler“, ohne Wiederholung). Sonst beginne mit Schritt 2.
2. `Gliederer` für Bereich `0`. Seine Antwort `split` nennt die Kinder, jeweils als `blatt` oder `teilen`.
3. Führe eine geordnete Liste der offenen Bereiche (ID und `blatt` oder `teilen`) und arbeite sie in Tiefensuche ab
   (`1`, `1.1`, `1.1.1`, `1.2`, `2`, …):
   - Bereich `teilen`: `Gliederer` für diesen Bereich; seine Kinder kommen der Reihe nach an den Anfang der Liste.
   - Bereich `blatt`: `Autor` mit `Batch=1; Startzeile=Anfang` und der nächsten freien Nummer (für den ersten Bereich
     `001`), danach sofort `Pruefer` für diesen Batch. Antwortet der Autor `more`, folgt der nächste Batch mit der
     genannten Startzeile und Nummer; bei `done` ist der Bereich fertig, und die genannte nächste Nummer gilt für den
     nächsten Blattbereich.
4. Wenn alle Blattbereiche fertig sind: `Gesamtpruefer` mit `Runde=1`. Bei `fail` je genanntem Bereich ein
   `Korrektor` mit `Runde=1; Teil=1`; antwortet er `more`, folgt `Teil=2` für denselben Bereich, und so weiter, bis
   er `fixed` meldet. Ein Korrektor-`fail` ist ein gescheiterter Schritt. Es gibt kein Weitermachen trotz Fehler.
5. `Indexer`. Antwortet er `done`, ist deine Arbeit beendet: keine weitere Aktion, keine weitere Ausgabe.

## Übergabe an eine neue Session

Zähle die Subagent-Aufrufe dieser Session, Wiederholungen eingeschlossen.
Diese Session macht höchstens 30 Subagent-Aufrufe. Ist der 30. Aufruf beendet und hat der Indexer noch nicht
`done` gemeldet:

1. Schreibe `{decomposition_path}/checkpoint.md` atomar neu (höchstens 2 KB): Phase (`zerlegen`, `gesamtpruefung`,
   `korrektur` oder `index`), die geordnete Liste der offenen Bereiche mit `blatt`/`teilen`, für den laufenden
   Blattbereich nächste Batchnummer und Startzeile, die nächste freie Nummer, die Korrektor-Bereiche mit nächstem
   `Teil`, den nächsten offenen Schritt (zum Beispiel `Pruefer 1.2#3` oder eine ausstehende Wiederholung).
2. Schreibe danach `{task_path}/decomposition.continue` (Inhalt beliebig, zum Beispiel `weiter`) und beende die
   Session ohne weitere Aktion.

Die Anwendung startet dann eine neue Session, die anhand des Checkpoints fortsetzt. Nach einem erfolgreichen Indexer
schreibst du diese Datei nie.

## Fehler

Scheitert ein Subagent (Fehler, keine Antwortzeile oder Antwort `fail`), wiederholst du den Schritt einmal.
Scheitert er erneut, hängst du an `{task_path}/findings.md` einen Abschnitt `## Zerlegung abgebrochen` mit Schritt
und Grund an und beendest die Session ohne Kandidaten, ohne Index und ohne `decomposition.continue`. Schreibe nie
{task_path}/result.json, das veröffentlicht nur die Anwendung: ein Index, dem Teile des Plans fehlen, ist
schlimmer als keiner.

Erhältst du die Nachricht „Es gibt keinen Menschen. Beende die Subtask jetzt …“, bedeutet sie in dieser Session:
Beende den laufenden Schritt, schreibe Checkpoint und `decomposition.continue` wie oben und beende die Session.
Hast du die Zerlegung abgebrochen (`## Zerlegung abgebrochen` geschrieben), gilt diese Nachricht nicht: schreibe
weder Checkpoint noch `{task_path}/decomposition.continue`.

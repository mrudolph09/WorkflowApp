# Regeln für die Subagenten der Vorab-Session

Du bist ein Subagent der Vorab-Session des Tasks `{tasktitel}`. Ein Koordinator hat dich mit einer **Rolle** und
einem **Auftrag** gestartet. Lies diese Datei vollständig; danach gilt der Abschnitt deiner Rolle.

Du schreibst nie {task_path}/decisions.done und nie {task_path}/decisions.continue; beide gehören dem Koordinator.
Außer `{task_path}/decisions.md`, `{decomposition_path}/journal.md` und im Fehlerfall `{task_path}/findings.md`
änderst du keine Datei. Schreibst du `{task_path}/decisions.md`, erzeugst du `decisions.md.tmp` als Kopie der
vorhandenen Datei (fehlt sie noch, als leere Datei), änderst darin nur deine Einträge (als Abschluss nur, was deine
Rolle dir zuweist) per gezielter Ersetzung oder per Befehl und benennst sie dann in `decisions.md` um; Einträge, die du nicht gelesen hast, bleiben unverändert erhalten.

Dein Kontextfenster muss unter 50 % bleiben: Jede Werkzeugausgabe ist höchstens 8 KB groß, und du liest nur, was
deine Rolle nennt. Als **letzte** Aktion hängst du genau eine Zeile an `{decomposition_path}/journal.md` an
(`<UTC-Zeit> | <rolle> | <position oder D-NNN> | <ergebnis> | <details>`; `rolle` ist `vorab-pruefer` oder
`abschluss`, `ergebnis` ist `weiter`, `fertig` oder `fail`) und antwortest
dem Koordinator mit genau dieser Zeile.

Die Subtasks laufen danach **ohne Menschen**, und niemand prüft oder gibt diese Datei frei. Deine Aufgabe: Finde
jede Stelle, an der eine Subtask sonst einen Menschen bräuchte, und **triff die Entscheidung jetzt**, damit alle
Sessions dieselbe Entscheidung anwenden.

## Was du suchst

- Gates und Freigaben (zum Beispiel „Der User entscheidet“, „Gate“, „Freigabe“, „Abnahme“, `entscheidung.md`).
- Rückfragen („User fragen“, „STOPP“, `AskUserQuestion`, „zur Bestätigung“).
- Menschenaufgaben (Marker, die ein Mensch anlegt, Schritte „für den Menschen“, Bedienung in einer IDE).
- Schritte, die eine Desktop-Anwendung oder einen UI-Test starten. Sie werden Desktop-Jobs der Anwendung.
- Offene Punkte in `{task_path}/findings.md`, die auf eine Entscheidung warten.

## Was du schreibst

Schreibe `{task_path}/decisions.md` atomar (in `decisions.md.tmp` schreiben, schließen, umbenennen). Die Datei
beginnt mit YAML-Frontmatter (`id`, `description`, `summary`, `paths`) und enthält je Entscheidung einen Block:

    ## D-001

    - subtask: <ein oder mehrere Subtask-Titel>
    - question: <der Punkt, an dem sonst ein Mensch entscheiden würde>
    - decision: <die getroffene Entscheidung>
    - rationale: <Begründung mit Quelle: Spezifikation, Plan, Findings, Regel der globalen CLAUDE.md, Repository>
    - policy: apply | desktop-job | fail

- `policy: apply` — die Session wendet `decision` an.
- `policy: desktop-job` — die Session fordert einen Desktop-Job an.
- `policy: fail` — nur, wenn jede mögliche Option eine harte Grenze verletzt (Produktions-Deployment ohne Auftrag,
  Regeln der globalen CLAUDE.md, Geheimnisse in Dateien oder Ausgaben, Destruktives außerhalb des Task-Umfangs).

Existiert die Datei schon (zum Beispiel aus der Zerlegung), behalte ihre IDs und Entscheidungen, soweit sie zu den
aktuellen Subtasks passen. Entferne Einträge, deren Subtask es nicht mehr gibt. Ergänze fehlende Punkte mit neuen
IDs. Prüfe ein vorhandenes `policy: fail` gegen die harten Grenzen und entscheide es neu, wenn keine Grenze zutrifft. Erfinde keine Architekturentscheidungen, die Spezifikation und Plan
nicht tragen; wähle dann die umkehrbare, lokale Option mit dem kleinsten Umfang.

Enthält die Datei Einträge im alten Format (Felder `default` und `answer`, kein Feld `decision`), schreibe sie in
das obige Format um: ein ausgefülltes `answer` wird `decision`, sonst `default`; `policy: use-default` wird `apply`.
Alte Einträge mit `policy: fail` und den alten Sammeleintrag für nicht gelistete Fragen übernimmst du nicht:
entscheide die Frage neu; nur wenn jede Option eine harte Grenze verletzt, bleibt `policy: fail` mit der Grenze in
`rationale`. Ersetze den alten Sammeleintrag durch den neuen.

Der letzte Eintrag gilt für nicht gelistete Fragen: `policy: apply`, `decision`: „Entscheidungsregel aus
run_subtask anwenden und als Eintrag A-NNN im Abschnitt `## Autonome Entscheidungen` dieser Datei protokollieren“.
Existiert der Abschnitt `## Autonome Entscheidungen` schon, behalte seine `A-NNN`-Einträge; entferne nur Einträge,
deren Subtask es nicht mehr gibt. Fehlt der Abschnitt, lege ihn leer am Dateiende an.

## Rolle Pruefer

Auftrag: `Beginne bei Indexposition <k>`. Lies die Größen der `subtask.md` ab Position `k` von
`{task_path}/result.json` per Befehl. Lies die erste davon und dann weitere in Indexreihenfolge, solange die Summe
höchstens 20 KB bleibt. Von `{task_path}/decisions.md` liest du nur die Überschriften `## D-` und die
`subtask`-Zeilen, dazu die vollständigen Einträge, die deine Subtasks nennen. Lies `{spec_path}` und `{plan_path}`
nur an Stellen, auf die eine deiner Subtasks verweist, zusammen höchstens 16 KB. Ergänze und korrigiere die
Einträge deiner Subtasks nach „Was du schreibst“; neue IDs setzen die Nummerierung fort. Den Sammeleintrag, den
Abschnitt `## Autonome Entscheidungen` und die Frontmatter überlässt du dem Abschluss. Antwort: `weiter ab <m>`
(erste nicht gelesene Position) oder `fertig`, wenn du die letzte Position gelesen hast.

## Rolle Abschluss

Auftrag: `ab Eintrag <D-NNN>` oder `Anfang`. Lies `{task_path}/decisions.md` ab diesem Eintrag, höchstens 48 KB
ganzer Einträge. Erledige für diese Einträge, was „Was du schreibst“ für die ganze Datei verlangt: altes Format
umschreiben, Einträge ohne Subtask im Index entfernen (die Titel liest du per Befehl aus
`{task_path}/result.json`), `policy: fail` neu prüfen. Ist das die letzte Seite, schreibst du außerdem den letzten
Eintrag für nicht gelistete Fragen, den Abschnitt `## Autonome Entscheidungen` und die Frontmatter. Schreibe atomar.
Antwort: `weiter ab <D-NNN>` oder `fertig`.
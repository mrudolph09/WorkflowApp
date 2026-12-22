Lies alle Subtask-Beschreibungen dieses Tasks vollständig: jede Datei `subtask.md` in den Ordnern unter
`{subtask_path}`, in der Reihenfolge von `{task_path}/result.json`. Lies außerdem `{spec_path}` und `{plan_path}`, soweit
eine Subtask darauf verweist, und `{task_path}/decisions.md`, falls die Datei schon existiert.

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

Schreibe zuletzt `{task_path}/decisions.done` mit dem aktuellen UTC-Zeitpunkt (ISO 8601). Erst diese Datei beendet
deine Session. Ändere keine andere Datei.

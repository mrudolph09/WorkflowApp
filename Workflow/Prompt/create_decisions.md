Diese Session vervollständigt `{task_path}/decisions.md` für alle Subtasks in `{task_path}/result.json`. Die
Subtask-Beschreibungen sind zusammen zu groß für ein Kontextfenster. Deshalb arbeitest du über Subagenten (Werkzeug
`Agent`, Typ `general-purpose`, Parameter `effort` = `low`), immer nur einen gleichzeitig. Der niedrige Aufwand hält
das verborgene Nachdenken jedes Subagenten klein, das sonst seinen Kontext füllt. Du liest selbst keine subtask.md, nicht
`{task_path}/decisions.md` und nicht das Journal; jede Session und jeder Subagent muss unter 50 % seines
Kontextfensters bleiben. Die Regeln der Subagenten stehen in `{decomposition_path}/create_decisions_area.md`; die
Anwendung hat die Datei geschrieben. Du gibst keinem Subagenten Regeln mit.

## Vorgehen

1. Existiert `{decomposition_path}/checkpoint-decisions.md`, lies nur diese Datei und setze dort fort.
2. Prüfer-Batches, nacheinander, ab Indexposition 1: Auftrag „Rolle: Pruefer. Lies zuerst
   {decomposition_path}/create_decisions_area.md vollständig und arbeite danach. Auftrag: Beginne bei Indexposition
   <k>.“ Jeder Batch liest höchstens 20 KB `subtask.md`. Antwortet er `weiter ab <m>`, folgt der nächste mit `<m>`;
   bei `fertig` sind alle Subtasks gelesen.
3. Abschluss-Seiten: „Rolle: Abschluss. Lies zuerst {decomposition_path}/create_decisions_area.md vollständig und
   arbeite danach. Auftrag: Anfang.“ Antwortet er `weiter ab <D-NNN>`, folgt die nächste Seite mit
   `ab Eintrag <D-NNN>`.
4. Scheitert ein Subagent (Fehler, keine Antwortzeile oder `fail`), wiederholst du ihn einmal; scheitert er erneut,
   trägst du einen Abschnitt `## Vorab-Session abgebrochen` in `{task_path}/findings.md` ein und beendest die
   Session ohne `decisions.done` und ohne `decisions.continue`.

## Übergabe an eine neue Session

Zähle die Subagent-Aufrufe dieser Session, Wiederholungen eingeschlossen.
Diese Session macht höchstens 30 Subagent-Aufrufe. Ist der 30. Aufruf beendet und ist die Arbeit nicht fertig,
schreibst du `{decomposition_path}/checkpoint-decisions.md` atomar neu (höchstens 2 KB: nächste Indexposition oder
`prüfer fertig`, nächste Abschluss-Seite,
den nächsten offenen Schritt, zum Beispiel eine ausstehende Wiederholung), danach `{task_path}/decisions.continue`
(Inhalt beliebig) und beendest die Session ohne weitere Aktion. Die Anwendung startet dann eine neue Session.

## Abschluss

Du schreibst `{task_path}/decisions.done` nur, wenn ein Prüfer-Batch und die letzte Abschluss-Seite `fertig`
gemeldet haben: mit dem aktuellen UTC-Zeitpunkt (ISO 8601), als letzte Datei und atomar (in
`{task_path}/decisions.done.tmp` schreiben, dann in `decisions.done` umbenennen). Erst diese Datei beendet die
Vorab-Session. Erhältst du die Nachricht „Es gibt keinen Menschen. Beende die Subtask jetzt …“, beende den
laufenden Schritt, schreibe Checkpoint und `decisions.continue` wie oben und beende die Session.
Hast du die Vorab-Session abgebrochen (`## Vorab-Session abgebrochen` geschrieben), gilt diese Nachricht nicht:
schreibe weder Checkpoint noch `{task_path}/decisions.continue`.

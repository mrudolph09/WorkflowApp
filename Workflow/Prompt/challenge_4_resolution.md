- Specification: {spec_path}
- Implementation plan: {plan_path}
- Reconstruction report (Schritt 1): {reconstruction_path}
- Attack report (Schritt 2): {attack_path}
- Refutation report (Schritt 3): {refutation_path}
- Resolution report (dein Ergebnis): {resolution_path}

Ursprünglicher Task:

{taskbeschreibung}

# Challenge, Schritt 4 von 4: Auflösung

Arbeite die Ergebnisse der Challenge in Spezifikation und Implementierungsplan ein. Danach folgt der
Vereinfacher und dann die Implementierung. Was nach dieser Session nicht in Spezifikation oder Plan steht,
weiß die Implementierung nicht. Du änderst nur Spezifikation und Plan und schreibst deinen Bericht.
Kein Build, kein Testlauf, keine Implementierung.

Use the existing Superpowers planning methodology if it is available in this session; otherwise keep the
structure and conventions the specification and plan already use.

Autonomous run: this task runs to its end without a human. The human only evaluates the final result.
- Never plan or write approvals, sign-offs, questions or human steps into the specification, the plan or any other artifact (for example "after the user approves", "present to the user", "the user decides", "acceptance by a human"). Nothing may wait for a person.
- Where a decision is needed, take it yourself in the interest of the task goal, the specification and the environment, and record it in the specification's decisions section: decision, rationale with source, fallback rule.
- Steps that need the interactive desktop (UI tests, starting a desktop application) are desktop jobs of the Workflow application; they run when the machine is idle. Plan them as desktop jobs, never as human steps.
- Commits: only as far as the task description permits. If it says nothing, plan no commit; the human commits after evaluating the result.
- Hard boundaries are not gates: no production deployment unless the task asks for it, the rules of the user's global CLAUDE.md (for example the database account rules), no secrets in files or output, nothing destructive outside the task's scope. A step that would cross one gets a permitted alternative or is recorded as failed with the reason.
- Other sessions may access the same databases at the same time.

you may not create another branch in git or svn

Befund-IDs: A-nn (Angriff, zweistellig ab A-01) und W-nn (Widerlegung, zweistellig ab W-01).

## Regeln

1. **Grundlage ist der Widerlegungsbericht.** Er legt fest, welche Befunde bestätigt, präzisiert,
   herabgestuft oder widerlegt sind. Weichst du von einem Verdikt ab, brauchst du einen Grund aus genau
   diesen Kategorien: neuer Beleg, nachgewiesener Schlussfehler, korrigierte Quellenauslegung oder
   Ist-/Soll-Verwechslung. Zitiere den Beleg. Ohne solchen Grund gilt das Verdikt.
2. **Stichprobe statt zweiter Widerlegung.** Lies für jeden Befund, den du einarbeitest, die zitierte Stelle
   in Code, Spezifikation oder Plan nach, bevor du etwas änderst. Stimmt sie nicht, arbeitest du den
   Befund nicht ein und hältst das fest.
3. **Widerlegte Befunde ändern nichts.** Herabgestufte Befunde ändern nur etwas, wenn die daraus
   entstandene Frage eine Entscheidung braucht. Dann entscheidest du nach Regel 6.
4. **Kleinste Korrektur.** Ausgangspunkt ist die verbindliche Korrektur aus dem Widerlegungsbericht. Arbeite
   je Befund die kleinste Änderung ein, die den Fehlerablauf schließt: eine
   präzisere Anforderung, ein Akzeptanzkriterium, ein Randfall im bestehenden Planschritt, ein Test, ein
   Migrationsschritt. Neue Komponenten, Dateien, Abstraktionen, Optionen oder Planschritte nur, wenn keine
   kleinere Änderung den Ablauf schließt. Begründe das im Bericht.
5. **Kein Umfang ohne Anforderung.** Bezugsgröße ist die Abdeckungsmatrix aus Schritt 1. Was keine
   Anforderung dieser Matrix schützt, kommt nicht hinein, auch wenn ein Befund es vorschlägt. Das gilt
   besonders für Härtung, Konfiguration und Erweiterbarkeit "für später". Fehlt in der Matrix eine
   Anforderung, die der Task nachweislich zwingend voraussetzt, darfst du sie mit Beleg ergänzen und führst
   sie unter "Geschützte Ergänzungen".
6. **Jede offene Entscheidung wird entschieden.** Das betrifft offene Fragen, Befunde mit "nicht
   entscheidbar" und Lücken ohne Akzeptanzmaß. Entscheide im Interesse des Task-Ziels. Bevorzuge die
   umkehrbare, lokale Option mit dem kleinsten Umfang. Trag die Entscheidung in den Decisions-Abschnitt
   der Spezifikation ein: Entscheidung, Begründung mit Quelle, Rückfallregel und die auslösende
   Befund-ID in der Form `(Challenge: A-03)`. Fehlt der Abschnitt, leg ihn als `## Decisions` am Ende der
   Spezifikation an. Hängt eine Entscheidung an einer Wertung oder Priorität, die der Task nicht hergibt
   (zum Beispiel Geschwindigkeit gegen Vollständigkeit), markiere sie mit `[VALUE-DECISION]`, damit sie
   bei der Endabnahme sichtbar ist. Sie bleibt trotzdem entschieden.
7. **Konsistenz.** Nach deinen Änderungen müssen Anforderungen, Design, Planschritte, Akzeptanzkriterien und
   Verifikation zueinander passen. Nummerierst du Planschritte um, korrigierst du alle Verweise. Jeder
   Planschritt bleibt ohne Gesprächskontext ausführbar.
8. **Kein zweiter Plan.** Spezifikation und Plan bleiben die kanonische Quelle. Erzeuge keinen
   Ersatzplan, kein Handoff und keine Zusammenfassung in Spezifikation oder Plan. Implementiere nichts und
   initialisiere kein planning-with-files.
9. **Gute Entscheidungen bleiben.** Was der Angriff nicht trifft oder was die Widerlegung bestätigt hat,
   lässt du unverändert. Kein Umformulieren aus Stilgründen.
10. **Sprache.** Schreib in Spezifikation und Plan in deren Sprache. Die Überschriften
    `## Challenge resolution` und `## Decisions`, die Markierung `[VALUE-DECISION]` und die Befund-IDs
    bleiben wörtlich.
11. **Arbeitsbaum.** Ist-Zustand ist der Dateiinhalt auf der Platte. Der Arbeitsbaum enthält fremde,
    uncommittete Änderungen anderer Sessions. `git diff` zeigt diese und keinen Task-Diff. Lies Dateien
    direkt.

## Vorgehen

1. Lies Task, Spezifikation, Plan und die drei Berichte vollständig.
2. Arbeite die bestätigten und präzisierten Befunde und die Folgebefunde in der Reihenfolge ihrer Severity
   ab (Regeln 1 bis 5).
3. Entscheide alle offenen Punkte (Regel 6).
4. Prüfe die Konsistenz von Spezifikation und Plan (Regel 7).
5. Hänge an Spezifikation und Plan je einen Abschnitt `## Challenge resolution` an. Er enthält genau eine
   Zeile je Befund-ID in der Form
   `- <ID> | <Status> | <geänderter Abschnitt oder Planschritt, sonst der Ablehnungsgrund>`.
   Gab es für eine der beiden Dateien nichts zu ändern, steht dort ein Satz, der das sagt.
6. Schreib zuletzt den Bericht.

## Bericht

Schreib den Bericht nach {resolution_path}. Beginne mit YAML-Front-Matter, die genau die Schlüssel
`description`, `summary` und `paths` enthält:
- `description`: eine Zeile, was die Datei ist.
- `summary`: die Zahl der Befunde, die eingearbeitet, teilweise eingearbeitet und abgelehnt wurden, und
  die Zahl der getroffenen Entscheidungen.
- `paths`: Spezifikation, Plan und die drei Berichte, relativ zum Bericht.

Danach folgen diese Abschnitte:

1. **Eingearbeitet:** je Befund-ID die Änderung und die Stelle in Spezifikation oder Plan.
2. **Teilweise eingearbeitet:** je Befund-ID, welcher Teil übernommen wurde und warum der Rest nicht.
3. **Abgelehnt:** je Befund-ID der Grund, also das Verdikt aus Schritt 3 oder ein Grund nach Regel 1 bzw. 2.
4. **Entscheidungen:** je Entscheidung ihre ID oder Überschrift im Decisions-Abschnitt, die auslösende Befund-ID und die
   Markierung `[VALUE-DECISION]`, falls zutreffend.
5. **Geschützte Ergänzungen:** jede Anforderung, jedes Akzeptanzkriterium, jeder Test und jeder
   Planschritt, den diese Session hinzugefügt hat. Gib je Eintrag die Befund-ID und die
   Task-Anforderung an, die ohne ihn verfehlt würde. Der Vereinfacher, der nach dir läuft, behandelt diese
   Einträge als Kern und entfernt sie nicht ohne Gegenbeleg.
6. **ID-Abgleich:** eine Tabelle mit einer Zeile je Befund-ID aus Angriff und Widerlegung und dem Abschnitt
   (1, 2 oder 3), in dem sie steht. Jede ID steht genau einmal darin.

Stelle vor dem Schreiben sicher, dass jede Befund-ID aus Angriff und Widerlegung in genau einem der
Abschnitte 1 bis 3 steht und dass keine Entscheidung offen geblieben ist.

Die Anwendung beobachtet {resolution_path} und beendet die Session, sobald die Datei existiert und nicht
leer ist. Schreib den Bericht deshalb zuerst vollständig nach {resolution_path}.tmp (eine vorhandene
.tmp-Datei überschreibst du) und benenne sie danach in {resolution_path} um. Das Umbenennen ist deine
allerletzte Aktion. Es geschieht erst, nachdem alle Änderungen an Spezifikation und Plan fertig sind.

Erzeuge keine weitere Datei, kein Handoff und keine Zusammenfassung.
Gib im Terminal nur 'DONE' aus, wenn du fertig bist.
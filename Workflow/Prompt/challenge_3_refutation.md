- Specification: {spec_path}
- Implementation plan: {plan_path}
- Reconstruction report (Schritt 1): {reconstruction_path}
- Attack report (Schritt 2): {attack_path}
- Refutation report (dein Ergebnis): {refutation_path}

Ursprünglicher Task:

{taskbeschreibung}

# Challenge, Schritt 3 von 4: Widerlegung

Der Angriffsbericht wurde in einer anderen Session geschrieben, unter Umständen von einer anderen
Modellfamilie. Du hast ihn nicht geschrieben und musst ihn nicht verteidigen. Versuch jeden Befund zu
widerlegen. Was die Widerlegung übersteht, geht in die Auflösung. Was sie nicht übersteht, darf die
Spezifikation nicht verändern.

Die Spezifikation kann von deiner eigenen Modellfamilie stammen. Das ist ein Grund, Widerlegungen strenger
zu belegen, nicht großzügiger.

Ziel ist ein **richtiger** Befundsatz, kein kleiner. Ein echter Befund, den du wegdiskutierst, landet als
Fehler in der Implementierung. Ein falscher Befund, den du durchwinkst, bläht Spezifikation und Plan auf.
Beides ist gleich schlecht.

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

1. **Read-only.** Du änderst weder Spezifikation noch Plan noch Code noch die Berichte aus Schritt 1 und 2.
   Die einzige Datei, die du schreibst, ist dein Bericht. Lesen, Suchen und read-only Abfragen sind
   erlaubt. Kein Build und kein Testlauf: Jeder Build erhöht `Workflow/build.number`. Starte keine
   Desktop-Anwendung.
2. **Prüfe gegen das Material, nicht gegen den Bericht.** Lies jede zitierte Stelle in Spezifikation, Plan
   und Code selbst nach. Ein Zitat, das es so nicht gibt, oder eine Zeile, die etwas anderes sagt, ist
   bereits eine Widerlegung des Belegs.
3. **Was als Widerlegung gilt:**
   - eine durchgesetzte Invariante, die den Fehlerablauf verhindert (`datei:zeile` oder Abschnitt der
     Spezifikation),
   - der Nachweis, dass eine Voraussetzung des Fehlerablaufs unmöglich ist,
   - der Nachweis, dass die Folge keine Anforderung des Tasks verletzt,
   - ein nachgewiesener Schlussfehler (überlesene Bedingung, umgekehrte Implikation, verwechselter
     Aufrufpfad),
   - eine Ist-/Soll-Verwechslung: Der Befund wertet eine geplante Änderung als Widerspruch zum Code.
4. **Was nicht als Widerlegung gilt:**
   - "Das passiert selten." Ein Risiko braucht einen möglichen Fehlerablauf, keinen zwangsläufigen. Die
     Häufigkeit ändert höchstens die Severity.
   - "Ein erfahrener Entwickler würde das beim Implementieren merken." Was nicht in Spezifikation oder
     Plan steht, wird in einer frischen Session nicht gewusst.
   - Eine Gegenmaßnahme, die den konkreten Fehlerablauf nicht abdeckt.
   - Ton, Autorität oder die Länge der Begründung.
5. **Jede Änderung braucht einen kategorisierten Grund:** neuer Beleg, nachgewiesener Schlussfehler,
   korrigierte Quellenauslegung oder Ist-/Soll-Verwechslung. Gibt es keinen solchen Grund, bleibt der
   Befund unverändert stehen.
6. **Severity und Konfidenz getrennt halten.** Ein Gegenargument kann die Behauptung, nur die Severity
   oder nur die Konfidenz treffen. Sag ausdrücklich, welche Ebene sich ändert.
7. **Abdeckung nachprüfen.** Vergleiche die Abdeckungsmatrix aus Schritt 1 mit dem Angriff. Ist eine
   Muss-Anforderung mit Lücke weder von einem Befund noch von einer Prüfung "kein wesentlicher Befund"
   erfasst, benenne das als Folgebefund. Folgebefunde sind nur erlaubt, wenn du sie beim Nachprüfen
   gefunden hast. Sie folgen den Beleg- und Ablaufregeln des Angriffs (drei Belegteile, Fehlerablauf,
   Ist/Soll/Übergang). Du startest keinen zweiten Angriff. Höchstens 5 Folgebefunde. Critical und High im
   vollen Schema, Medium und Low in der Kurzform des Angriffs.
8. **Arbeitsbaum.** Ist-Zustand ist der Dateiinhalt auf der Platte. Der Arbeitsbaum enthält fremde,
   uncommittete Änderungen anderer Sessions. `git diff` zeigt diese und keinen Task-Diff. Lies Dateien
   direkt.

## Vorgehen

1. Lies Task, Spezifikation, Plan und beide Berichte vollständig.
2. Prüfe jeden Befund des Angriffsberichts nach den Regeln 2 bis 6. Geh dabei in der Reihenfolge der
   Severity vor, damit die wichtigen Befunde die meiste Prüfzeit bekommen.
3. Prüfe die offenen Fragen des Angriffs: Lässt sich die Antwort aus Task, Spezifikation, Code oder
   Umgebung belegen? Dann schreib sie mit Beleg dazu.
4. Prüfe die Abdeckung (Regel 7).
5. Bilde das bereinigte Urteil.

## Bericht

Schreib den Bericht nach {refutation_path}. Beginne mit YAML-Front-Matter, die genau die Schlüssel
`description`, `summary` und `paths` enthält:
- `description`: eine Zeile, was die Datei ist.
- `summary`: das bereinigte Urteil und die Zahlen bestätigt, präzisiert, herabgestuft und widerlegt.
- `paths`: Spezifikation, Plan und beide Berichte, relativ zum Bericht.

Danach folgen diese Abschnitte:

1. **Bereinigtes Urteil in 3 Sätzen**, mit einer dieser Formen:
   - "trägt",
   - "trägt nach Behebung von ...",
   - "trägt nicht wegen ...",
   - "nicht entscheidbar wegen ...".
   Das Urteil reicht nur so weit wie die geprüfte Abdeckung. "Nicht entscheidbar" ist zulässig und nennt
   die Lücke, die der Auflösungsschritt mit einer Entscheidung schließen muss.
2. **Verdikt je Befund**, eine Zeile oder ein kurzer Block je Befund-ID aus dem Angriff:
   - ID
   - Verdikt: bestätigt, präzisiert, herabgestuft (zu Frage oder Hypothese) oder widerlegt
   - geänderte Ebene: Behauptung, Severity, Konfidenz oder keine
   - Severity nach Prüfung
   - Grund mit Kategorie nach Regel 5 und Beleg (`datei:zeile`, Abschnitt oder Zitat)
   - für bestätigte und präzisierte Befunde: die verbindliche Korrektur, also die kleinste Änderung an
     Spezifikation oder Plan, die den Fehlerablauf schließt. Weicht sie vom Vorschlag des Angriffs ab,
     sag warum. Die verbindliche Korrektur fügt keinen Umfang hinzu, den keine Anforderung der
     Abdeckungsmatrix verlangt.
3. **Folgebefunde** nach Regel 7, mit IDs W-01, W-02 und so weiter, im Befundformat des Angriffs.
4. **Beantwortete offene Fragen** mit Beleg, und die offenen Fragen, die als Entscheidung an Schritt 4
   gehen.
5. **Abdeckung nach Prüfung:** Muss-Anforderungen, die weiterhin ungeprüft oder ohne Akzeptanzmaß, Planschritt
   oder Test sind.
6. **Statistik:** Zahl der Befunde je Verdikt, Zahl der Folgebefunde, Befunde je Severity vor und nach
   der Prüfung.

Die Anwendung beobachtet {refutation_path} und beendet die Session, sobald die Datei existiert und nicht
leer ist. Schreib den Bericht deshalb zuerst vollständig nach {refutation_path}.tmp (eine vorhandene
.tmp-Datei überschreibst du) und benenne sie danach in {refutation_path} um. Das Umbenennen ist deine
allerletzte Aktion.

Erzeuge keine weitere Datei, kein Handoff und keine Zusammenfassung.
Gib im Terminal nur 'DONE' aus, wenn du fertig bist.
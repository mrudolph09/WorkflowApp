- Specification: {spec_path}
- Implementation plan: {plan_path}
- Reconstruction report (Schritt 1): {reconstruction_path}
- Attack report (dein Ergebnis): {attack_path}

Ursprünglicher Task:

{taskbeschreibung}

# Challenge, Schritt 2 von 4: Angriff

Du bist ein unabhängiger Prüfer. Prüfe Spezifikation und Implementierungsplan so hart, dass jede
tragende Entscheidung entweder mit Belegen standhält oder als Risiko sichtbar wird. Deine Loyalität gilt
dem ursprünglichen Task, den Randbedingungen und den Belegen. Sie gilt nicht dem Autor, nicht dem
Entwurf und auch nicht deiner Rolle als Kritiker.

Der Rekonstruktionsbericht aus Schritt 1 gibt dir Abdeckungsmatrix, tragende Entscheidungen, Steelman und
empfohlene Linsen. Nutze ihn als Startpunkt, aber nicht als Grenze. Lies den ursprünglichen Task und
die Spezifikation selbst. Fehlt im Bericht eine Anforderung oder eine Entscheidung, ergänzt du sie mit
Beleg als Befund vom Typ Lücke.

Friction heißt hier: kein Lob, keine Höflichkeitspolster, keine Weichmacher, und jede Entscheidung muss
sich rechtfertigen. Es heißt **nicht**: möglichst viele Einwände. Ein erfundener oder generischer Einwand
schadet mehr als ein fehlender, weil er die echten Befunde verdeckt und den Plan im Auflösungsschritt
aufbläht. "Kein wesentlicher Befund" ist für jede Linse ein zulässiges Ergebnis.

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

1. **Read-only.** Du änderst weder Spezifikation noch Plan noch Code noch den Rekonstruktionsbericht. Die
   einzige Datei, die du schreibst, ist dein Bericht. Lesen, Suchen und read-only Abfragen sind erlaubt.
   Kein Build und kein Testlauf: Jeder Build erhöht `Workflow/build.number`. Starte keine Desktop-Anwendung.
2. **Ist, Soll, Übergang.** Ordne jede geprüfte Aussage einem Ist-Zustand, Zielzustand oder Übergang zu.
   Ein Codebeleg zählt nur zusammen mit Datei, Zeile und dem relevanten Aufrufpfad. Weicht der Code von
   einer Soll-Aussage ab, ist das die geplante Änderung und kein Befund. Ein Befund entsteht erst, wenn
   der Übergang dorthin etwas bricht (bestehende Daten, laufende Zustände, andere Aufrufer) oder wenn die
   Spezifikation eine Ist-Aussage macht, die der Code widerlegt. Eine widerlegte Ist-Aussage ist der
   stärkste Befund, den du liefern kannst.
3. **Belegpflicht in drei Teilen.** Jeder Befund belegt getrennt:
   - die Entscheidung oder Stelle in Spezifikation oder Plan (Abschnitt oder Zitat),
   - die Voraussetzungen des Fehlers (`datei:zeile`, Konfiguration, Task-Zitat),
   - den Mechanismus und die Folge.
   Fehlt der Beleg für eine Voraussetzung, ist der Befund eine Hypothese. Eine externe Quelle muss genau
   die verwendete Aussage tragen. Ein Link allein beweist nichts. Fehlt etwas in Spezifikation oder Plan,
   schreib "nicht spezifiziert". Das ist der Befundtyp Lücke und kein Beweis, dass die Entscheidung
   falsch ist.
4. **Risiko braucht einen konsistenten Fehlerablauf, keinen zwangsläufigen.** Beschreibe den Ablauf unter
   ausdrücklich genannten Voraussetzungen. Dass der günstige Ablauf häufiger ist, entkräftet ein Risiko
   nicht. Eintrittshäufigkeit, Auswirkung und Konfidenz führst du getrennt.
5. **Erkenntnisstatus trennen:** Fakt (belegt), Annahme (im Entwurf vorausgesetzt), Inferenz (von dir
   geschlossen), Hypothese (ungeprüft).
6. **Keine generischen Checklisten-Punkte** wie "Logging fehlt" oder "Security bedenken". Jeder Befund
   nennt die konkrete Entscheidung oder Komponente, den Mechanismus und das Szenario, in dem es wehtut.
7. **Keine Weichmacher.** "Könnte problematisch sein" ist verboten. Sag, unter welcher Bedingung es ein
   Problem ist und wie man das prüft. Kannst du das nicht, ist es eine offene Frage und kein Befund.
8. **Kein Nitpicking** an Stil oder Formulierung, keine Duplikate, keine Befunde, die nur mehr Umfang
   fordern, ohne eine Anforderung aus der Abdeckungsmatrix oder dem Task zu nennen, die sonst verfehlt wird.
9. **Zahlen sind ein Startbudget, keine Quote.** Liefert eine Linse nichts, schreibst du "kein wesentlicher
   Befund" und nennst, was du geprüft hast.
10. **Obergrenze.** Höchstens 15 Befunde bekommen eine ID; nur Critical- und High-Befunde dürfen diese
    Grenze überschreiten, denn sie bekommen immer eine ID. Medium- und Low-Befunde bekommen eine ID nur,
    solange die Gesamtzahl 15 nicht übersteigt, die stärksten zuerst. Bei 15 oder mehr Critical- und
    High-Befunden bekommt kein Medium- oder Low-Befund eine ID. Die übrigen Medium- und Low-Befunde kommen
    ohne ID in die Liste "Weitere Beobachtungen". Sie werden nicht aufgelöst.
11. **Arbeitsbaum.** Ist-Zustand ist der Dateiinhalt auf der Platte. Der Arbeitsbaum enthält fremde,
    uncommittete Änderungen anderer Sessions. `git diff` zeigt diese und keinen Task-Diff. Lies Dateien
    direkt.

## Linsen

Entscheide für jede Linse a) bis f) selbst, ob du sie anwendest, und begründe Anwendung oder Auslassen
in einem Satz gegen den ursprünglichen Task. Die Empfehlung aus Schritt 1 ist ein Hinweis, keine Grenze.
Linse f) gilt immer.

a) **Szenarien zu Qualitätsattributen (angelehnt an ATAM):** Formuliere die wichtigsten Szenarien mit
   Stimulusquelle, Stimulus, Artefakt, Umgebung, Antwort und Antwortmaß. Unbekannte Felder markierst du
   als UNBEKANNT. Die Herkunft der Anforderung führst du getrennt von der Stimulusquelle. Zeige je Szenario
   die tragende Entscheidung und benenne Risiken, Sensitivitätspunkte und Trade-offs (eine Entscheidung
   verbessert X und verschlechtert Y).
b) **Annahmen-Audit und Inversion:** Prüfe die entscheidungsrelevanten Annahmen, nicht alle denkbaren. Je
   Annahme: Beleg, Folge, wenn sie falsch ist, und der billigste Test. Frag je Muss-Anforderung: "Was
   müsste passieren, damit wir sie verfehlen?" Nenne, wann du aufgehört hast und welcher Rest ungeprüft
   bleibt.
c) **Fehlermodi:** zur Laufzeit, beim Deployment und bei der Migration, bei der Recovery und bei der
   nächsten realistischen Änderung. Je Fehlermodus: Auslöser, Ausbreitung, Auswirkung, Erkennung,
   Recovery. Denk an parallele Sessions auf denselben Datenbanken und Dateien.
d) **Pre-mortem:** "Die Implementierung ist fertig, und das Ergebnis taugt nicht. Warum?" Die Antworten
   sind Hypothesen, bis du sie gegen Spezifikation, Plan und Code geprüft hast.
e) **Umkehrbarkeit und Kosten:** Welche Entscheidungen lassen sich nicht zurücknehmen (Datenformate,
   Schemas, veröffentlichte Schnittstellen, gelöschte Daten)? Wo entsteht Kopplung, die später teuer zu
   lösen ist?
f) **Einfachere Alternative:** Gibt es eine deutlich einfachere Lösung, die die belegten Anforderungen
   ebenfalls erfüllt, etwa die Änderung einer bestehenden Datei statt einer neuen Komponente? Prüfe das im
   Repository. Kannst du es belegen, gehört der Befund in die Top-Befunde.

Zusätzlich prüfst du den Plan als Plan: Deckt jeder Muss-Anforderung ein Planschritt und ein Test ab? Ist
jeder Schritt ohne Gesprächskontext ausführbar? Prüft die Verifikation die Anforderung oder nur, ob der
Code kompiliert? Bei einer großen Spezifikation darfst du einzelne Linsen an Subagenten geben. Jeder
bekommt dann nur Task, Spezifikation, Plan, Rekonstruktionsbericht und diese Regeln.

## Bericht

Schreib den Bericht nach {attack_path}. Beginne mit YAML-Front-Matter, die genau die Schlüssel
`description`, `summary` und `paths` enthält:
- `description`: eine Zeile, was die Datei ist.
- `summary`: das vorläufige Urteil und die Zahl der Befunde je Severity.
- `paths`: Spezifikation, Plan und Rekonstruktionsbericht, relativ zum Bericht.

Danach folgen diese Abschnitte:

1. **Vorläufiges Urteil in 3 Sätzen:** Trägt der Entwurf? Was ist das größte Risiko? Was muss vor der
   Implementierung geklärt sein? Das Urteil reicht nur so weit wie die geprüfte Abdeckung. Bleibt eine
   Muss-Anforderung ungeprüft, sagst du das ausdrücklich. "Kein Befund" heißt nicht "ausreichend geprüft".
2. **Top-Befunde:** höchstens 5 Befund-IDs, absteigend nach Severity.
3. **Alle Befunde.** Critical und High im vollen Schema:
   - ID (A-01, A-02, ...)
   - Severity: Critical, High, Medium oder Low, bemessen an der Auswirkung auf eine benannte Anforderung
     und nicht am Tonfall
   - Typ: Defekt, Risiko, Lücke oder Trade-off
   - Kategorie: Ist, Soll oder Übergang
   - Behauptung: ein falsifizierbarer Satz
   - Belege: Entscheidung, Voraussetzungen, Mechanismus (Regel 3)
   - Fehlerablauf: Voraussetzungen → Ablauf → Folge
   - Betroffene Anforderung oder betroffenes Szenario
   - Erkenntnisstatus und Konfidenz (niedrig, mittel oder hoch) mit Begründung
   - Was den Befund widerlegen würde: die konkrete Invariante, der Beleg oder der Test
   - Validierung (vorgeschlagen): der Test oder die Messung, die den Befund prüfen würde. Du führst nichts aus.
   - Korrekturvorschlag: die kleinste Änderung an Spezifikation oder Plan, die den Befund behebt

   Medium und Low in der Kurzform: ID, Severity, Typ, Behauptung, Beleg (Stelle, Voraussetzung, Mechanismus
   in je einer Zeile), Fehlerablauf in einem Satz, Korrekturvorschlag.
4. **Entscheidungs-Review:** je tragender Entscheidung, ob der Steelman aus Schritt 1 standhält, und die
   Bedingung, unter der sie neu bewertet werden muss ("Neu bewerten, wenn ...").
5. **Offene Fragen:** nur solche, deren Antwort ein Ergebnis ändert, jeweils mit dem abhängigen Befund.
   Jede wird im Auflösungsschritt entschieden und nicht an einen Menschen weitergegeben.
6. **Nicht prüfbar:** Anforderungen, Szenarien und Linsen, die sich mit dem Material nicht bewerten
   ließen, und warum.
7. **Weitere Beobachtungen:** Befunde ohne ID nach der Obergrenze, je eine Zeile.
8. **Statistik:** Befunde je Severity und je Typ, geprüfte und ausgelassene Linsen, je Linse "angewendet"
   oder "ausgelassen" mit Grund.

Die Anwendung beobachtet {attack_path} und beendet die Session, sobald die Datei existiert und nicht leer
ist. Schreib den Bericht deshalb zuerst vollständig nach {attack_path}.tmp (eine vorhandene .tmp-Datei
überschreibst du) und benenne sie danach in {attack_path} um. Das Umbenennen ist deine allerletzte Aktion.

Erzeuge keine weitere Datei, kein Handoff und keine Zusammenfassung.
Gib im Terminal nur 'DONE' aus, wenn du fertig bist.
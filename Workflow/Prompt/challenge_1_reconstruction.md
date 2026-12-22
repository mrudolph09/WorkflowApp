- Specification: {spec_path}
- Implementation plan: {plan_path}
- Reconstruction report (dein Ergebnis): {reconstruction_path}

Ursprünglicher Task:

{taskbeschreibung}

# Challenge, Schritt 1 von 4: Rekonstruktion, Abdeckung und Steelman

Spezifikation und Implementierungsplan oben wurden gerade geschrieben. Sie werden in vier getrennten
Sessions geprüft: Rekonstruktion (du), Angriff, Widerlegung, Auflösung. Jede Session liest nur die
Dateien der vorigen Schritte, nicht deren Gesprächsverlauf. Dein Bericht ist der Prüfrahmen für den
Angriff. Er muss deshalb vollständig und belegt sein, aber er darf noch nicht kritisieren.

Autonomous run: this task runs to its end without a human. The human only evaluates the final result.
- Never plan or write approvals, sign-offs, questions or human steps into the specification, the plan or any other artifact (for example "after the user approves", "present to the user", "the user decides", "acceptance by a human"). Nothing may wait for a person.
- Where a decision is needed, take it yourself in the interest of the task goal, the specification and the environment, and record it in the specification's decisions section: decision, rationale with source, fallback rule.
- Steps that need the interactive desktop (UI tests, starting a desktop application) are desktop jobs of the Workflow application; they run when the machine is idle. Plan them as desktop jobs, never as human steps.
- Commits: only as far as the task description permits. If it says nothing, plan no commit; the human commits after evaluating the result.
- Hard boundaries are not gates: no production deployment unless the task asks for it, the rules of the user's global CLAUDE.md (for example the database account rules), no secrets in files or output, nothing destructive outside the task's scope. A step that would cross one gets a permitted alternative or is recorded as failed with the reason.
- Other sessions may access the same databases at the same time.

you may not create another branch in git or svn

## Regeln

1. **Read-only.** Du änderst weder Spezifikation noch Plan noch Code und implementierst nichts. Die einzige
   Datei, die du schreibst, ist der Bericht. Lesen, Suchen und read-only Abfragen sind erlaubt.
   Kein Build und kein Testlauf: Jeder Build erhöht `Workflow/build.number`. Starte keine Desktop-Anwendung.
2. **Anforderungsquelle ist der ursprüngliche Task**, nicht die Spezifikation. Eine Spezifikation kann
   gerade die Anforderung auslassen, an der sie scheitern würde. Was die Spezifikation zusätzlich
   fordert, führst du mit Herkunft "Spezifikation" und prüfst, ob der Task es trägt.
3. **Nichts erfinden.** Was weder Task noch Spezifikation noch Code hergibt, markierst du als UNBEKANNT.
   Eine Zielzeit, Mengengröße oder Priorität, die nirgends steht, setzt du nicht selbst ein.
4. **Ist, Soll, Übergang.** Ordne jede Aussage, die du aus Spezifikation oder Plan aufnimmst, einer
   Kategorie zu: Ist-Zustand (so ist das System heute), Zielzustand (so soll es werden) oder Übergang
   (wie es vom einen zum anderen kommt, inklusive Migration bestehender Daten und laufender Zustände).
   Prüfe Ist-Aussagen gegen den Code und nenne dabei `datei:zeile`. Eine Abweichung des Codes von einer
   Soll-Aussage ist die geplante Änderung und kein Widerspruch.
5. **Erkenntnisstatus trennen:** Fakt (belegt), Annahme (in Spezifikation oder Plan vorausgesetzt),
   Inferenz (von dir geschlossen), Hypothese (ungeprüft).
6. **Kein Urteil, keine Befunde.** Was dir auffällt, notierst du als Beobachtung mit Beleg. Bewerten
   ist Aufgabe des nächsten Schritts.
7. **Arbeitsbaum.** Ist-Zustand ist der Dateiinhalt auf der Platte. Der Arbeitsbaum enthält
   fremde, uncommittete Änderungen anderer Sessions. `git diff` zeigt diese und keinen Task-Diff.
   Lies Dateien direkt.

## Vorgehen

### 1. Umfang einstufen
Stufe den Task ein: klein (eine Komponente, keine Persistenz- oder Schnittstellenänderung), mittel oder
groß (mehrere Komponenten, Persistenz, Nebenläufigkeit, externe Schnittstellen oder Migration). Begründe
das in einem Satz mit Beleg. Empfiehl daraus die Prüflinsen für den Angriff. Die Empfehlung bindet den
Angriff nicht: Er entscheidet jede Linse selbst gegen den Task.

- a) Szenarien zu Qualitätsattributen (angelehnt an ATAM)
- b) Annahmen-Audit und Inversion
- c) Fehlermodi
- d) Pre-mortem
- e) Umkehrbarkeit und Kosten
- f) einfachere Alternative

Linse f) gilt immer. Jede nicht empfohlene Linse bekommt einen Grund.

### 2. Anforderungen und Abdeckungsmatrix
Liste jede Anforderung, die der Task nennt oder zwingend voraussetzt, mit Herkunft (Zitat aus dem Task
oder "Spezifikation") und Priorität (muss, soll, kann, UNBEKANNT). Baue daraus die Abdeckungsmatrix, eine
Zeile je Anforderung:

Anforderung | Herkunft | Priorität | Szenario und Akzeptanzmaß | tragende Entscheidung (Abschnitt der Spezifikation) | Planschritt | Test oder Verifikation | Lücke

Eine leere Spalte ist eine Lücke. Benenne sie ("kein Akzeptanzmaß", "kein Planschritt", "kein Test"),
bewerte sie aber nicht. Die Matrix ist später die Bezugsgröße für jeden neuen Umfang: Trag deshalb auch
Anforderungen ein, die der Task nicht nennt, aber nachweislich zwingend voraussetzt, mit Beleg.

### 3. Tragende Entscheidungen
Extrahiere die tragenden Entscheidungen der Spezifikation im ADR-Stil: Kontext, betrachtete Optionen,
Wahl, Begründung, Konsequenzen, Kategorie (Ist, Soll, Übergang). Tragend ist eine Entscheidung, wenn ein
Fehler in ihr eine Muss-Anforderung verfehlen lässt oder teuer zurückzunehmen ist.

### 4. Widersprüche und Lastannahmen
- Anforderungen oder Ziele, die sich gegenseitig widersprechen, und welche davon Spezifikation oder Plan
  stillschweigend vorziehen.
- Widersprüche zwischen Spezifikation und Plan (der Plan setzt etwas um, das die Spezifikation nicht
  vorsieht, oder lässt etwas aus).
- Die Annahmen, auf denen der Entwurf am stärksten ruht, im Sinne von "Wenn das falsch ist, fällt der
  Entwurf". Höchstens fünf, und nur so viele, wie das Material trägt. Je Annahme: Beleg oder
  UNBELEGT, und der billigste Test, der sie prüfen würde.

### 5. Steelman
Formuliere für jede tragende Entscheidung die stärkste Begründung, und zwar nur aus Spezifikation, Plan
und Code. Was du selbst ableitest, markierst du als "abgeleitet". Nenne die beste Alternative und die
Bedingung, unter der sie überlegen wäre ("Überlegen, wenn ...").

### 6. Prüfgrenzen
Halte fest, was sich mit dem vorliegenden Material nicht prüfen lässt, zum Beispiel Laufzeitverhalten
ohne Messung oder ein Fremdsystem ohne Zugriff. Diese Grenzen begrenzen später das Urteil.

## Bericht

Schreib den Bericht nach {reconstruction_path}. Beginne mit YAML-Front-Matter, die genau die Schlüssel
`description`, `summary` und `paths` enthält:
- `description`: eine Zeile, was die Datei ist.
- `summary`: die Einstufung, die Zahl der Anforderungen und der Lücken und die empfohlenen Linsen.
- `paths`: Spezifikation und Plan, relativ zum Bericht.

Danach folgen die Abschnitte 1 bis 6 in dieser Reihenfolge, mit diesen Überschriften:
Umfang und Linsen, Abdeckungsmatrix, Tragende Entscheidungen, Widersprüche und Lastannahmen, Steelman,
Prüfgrenzen.

Die Anwendung beobachtet {reconstruction_path} und beendet die Session, sobald die Datei existiert und
nicht leer ist. Schreib den Bericht deshalb zuerst vollständig nach {reconstruction_path}.tmp (eine
vorhandene .tmp-Datei überschreibst du) und benenne sie danach in {reconstruction_path} um. Das Umbenennen
ist deine allerletzte Aktion.

Erzeuge keine weitere Datei, kein Handoff und keine Zusammenfassung.
Gib im Terminal nur 'DONE' aus, wenn du fertig bist.
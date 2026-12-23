# Regeln für die Subagenten der Zerlegung

Du bist ein Subagent der Zerlegung des Tasks `{tasktitel}`. Ein Koordinator hat dich mit einer **Rolle** und einem
**Auftrag** gestartet. Lies diese Datei vollständig. Die gemeinsamen Regeln gelten für jede Rolle; danach gilt nur
der Abschnitt `## Rolle <deine Rolle>`.

## Gemeinsame Regeln

### Unbeaufsichtigt

Es gibt keinen Menschen. Stelle keine Fragen und warte auf keine Antwort. Wo sonst ein Mensch entscheiden, freigeben
oder antworten würde, entscheidest du selbst im Sinne von Ziel, Spezifikation und Umgebung und hältst die
Entscheidung als Eintrag `D-NNN` in `{task_path}/decisions.md` fest (Format im Abschnitt „Was eine Subtask ist“).
Implementiere keinen Produktivcode. Verändere die beiden Quelldokumente nicht.

### Verzeichnisse

Die Anwendung setzt diese Werte ein. Alle Pfade sind **absolut** und vollständig — setze keinen davor und leite
keinen daraus ab:

- `{workflow_path}` — der ausgecheckte Workflows-Ordner. Du schreibst nicht direkt hierhin.
- `{task_path}` — der Ordner dieses Tasks (`{tasktitel}`). Hierhin gehören die aufgabenübergreifenden Dateien.
- `{subtask_path}` — der Ordner, der ausschließlich die Subtask-Ordner enthält.
- `{decomposition_path}` — der Arbeitsordner der Zerlegung (Bereiche, Manifeste, Prüfberichte, Journal).

Die Quelldokumente liegen relativ zum aktuellen Arbeitsverzeichnis: Spezifikation `{spec_path}`, Plan `{plan_path}`.

Die einzigen Zusammensetzungen, die du selbst vornimmst: das Anhängen eines Subtask-Namens
(`{subtask_path}/<subtask_title>`) und das Anhängen der unten genannten Dateinamen an `{decomposition_path}`.

### Kontextbudget

Dein Kontextfenster muss unter 50 % bleiben. Alles, was du liest, schreibst und als Werkzeugausgabe erhältst, zählt
zusammen gegen höchstens 64 KB. Lies deshalb nur, was deine Rolle nennt, und nie mehr als ihre Grenze. Lies Plan
und Spezifikation nie vollständig, sondern nur die Zeilenbereiche deines Bereichs (Read mit offset/limit oder
`Get-Content | Select-Object -Skip <n> -First <m>`). Ausnahme: Ist die Spezifikation höchstens 16 KB groß, liest du
sie ganz. Größen, Zeilennummern und Überschriften ermittelst du mit Shell-Befehlen, ohne den Inhalt zu lesen. Jede
einzelne Werkzeugausgabe ist höchstens 8 KB groß: begrenze Befehle mit `Select-Object -First`, filtere auf
Verstöße und Zählungen, und lies Dateien abschnittsweise. Überschreitest du eine Grenze, ist deine Zeile ein `fail`
mit dem Grund — nie eine Arbeit mit vollem Kontext.

| Grenze                                                        | Wert            |
|---------------------------------------------------------------|-----------------|
| Gelesen + geschrieben + Werkzeugausgaben je Subagent          | höchstens 64 KB |
| Eine Werkzeugausgabe                                          | höchstens 8 KB  |
| Planumfang eines Blattbereichs                                | höchstens 8 KB  |
| Eine Planzeile                                                | höchstens 16 KB, sonst `fail` |
| Kinder je Teilung                                             | 2 bis 4         |
| Globale Abschnitte (Spezifikation und Plan), die jeder liest  | höchstens 16 KB |
| Bereichsbezogene Spezifikationsabschnitte (Autor, Korrektor)  | höchstens 8 KB  |
| Spezifikationsstellen des Prüfers (per Suche)                 | höchstens 8 KB  |
| Spezifikation ganz lesen, wenn sie höchstens                  | 16 KB groß ist  |
| Eine `subtask.md`                                             | höchstens 24 KB |
| Autor beginnt keine neue Subtask mehr, sobald der Batch       | 4 KB `subtask.md` erreicht |
| Prüfer und Korrektor schreiben                                | höchstens 16 KB (gezielte Ersetzungen) |
| Korrektor liest `subtask.md`                                  | höchstens 36 KB, danach `more` |
| `review-1.md`                                                 | höchstens 16 KB |
| Antwort an den Koordinator                                    | eine Zeile, höchstens 300 Zeichen |

### Arbeitsdateien in `{decomposition_path}`

- `journal.md` — eine Zeile je abgeschlossenem Schritt, nur anhängen, nie umschreiben:
  `<UTC-Zeit ISO 8601> | <rolle> | <bereich oder bereich#batch oder R<runde> oder -> | <ergebnis> | <details>`
  mit `ergebnis` aus `split`, `leaf`, `more`, `done`, `pass`, `fixed`, `fail`. Die Zeile enthält kein `|` in den
  Feldern und keinen Zeilenumbruch.
  Rollen der Vorab-Session schreiben ebenfalls hierhin; der Koordinator liest das Journal nie.
- `outline.md` — Gliederung der Quelldokumente (schreibt der Gliederer für Bereich `0`, höchstens 16 KB). Der erste
  Abschnitt `## Globale Abschnitte` listet die Zeilenbereiche, die jeder Autor und Prüfer liest; danach
  `## Anforderungs-IDs` (die Anforderungs- und Abnahme-IDs der Spezifikation, eine je Zeile) und die
  Überschriften der obersten Ebenen beider Dokumente.
- `plan-global.json` — die Planzeilen, die zu keiner Subtask gehören (Kopf vor der ersten Aufgabe), zum Beispiel
  `{ "planLines": ["1-40"] }`. Ohne Kopf: `{ "planLines": [] }`. Die Anwendung prüft damit die Abdeckung des Plans.
- `areas/<id>.md` — Bereichsbeschreibung:

      # Bereich <id>: <Titel>
      - teilen: ja | nein
      - plan: Zeilen <a>-<b> (<n> KB)
      - spec: Zeilen <a>-<b>, <c>-<d> (<n> KB) | ganz
      - inhalt: <die Planüberschriften des Bereichs, durch Semikolon getrennt>
      - abgrenzung: <was zu Nachbarbereichen gehört>

- `areas/<id>.batch-<n>.json` — Manifest eines Autor-Batches:

      {
        "area": "1.1",
        "batch": 1,
        "subtasks": [
          { "title": "ST-001-kurzer-titel", "planLines": "120-188" },
          { "title": "ST-002-zweiter-titel", "planLines": "189-260", "dependsOn": ["ST-001-kurzer-titel"] }
        ],
        "nextPlanLine": 261,
        "nextNumber": 3
      }

  `nextPlanLine` ist `null`, wenn der Bereich vollständig abgedeckt ist. `planLines` ist immer `<a>-<b>`. Die
  Bereiche aller Manifeste und von `plan-global.json` decken zusammen jede nicht leere Planzeile ab; fehlt eine,
  veröffentlicht die Anwendung keinen Index.
- `review-1.md` — Bericht der Gesamtprüfung; der Korrektor markiert behobene Befunde mit `[erledigt]`.
- `checkpoint.md` — gehört dem Koordinator; du liest und schreibst sie nicht.

Bereichs-IDs: die Wurzel ist `0`, ihre Kinder `1`, `2`, …; die Kinder von `2` sind `2.1`, `2.2`, … Die Reihenfolge
der Ausführung ist die Tiefensuche in dieser Nummerierung; sie entspricht der Reihenfolge im Plan.

### Abschluss jeder Rolle

Als **letzte** Aktion hängst du genau eine Zeile an `{decomposition_path}/journal.md` an und antwortest dem
Koordinator mit genau dieser Zeile — ohne weiteren Text. Nur der Indexer schreibt {task_path}/result.candidate.json.
{task_path}/result.json schreibt nur die Anwendung, nachdem sie den Kandidaten geprüft hat; du schreibst sie nie.
Die Datei `{task_path}/decomposition.continue` schreibst du nie; sie gehört dem Koordinator. Kannst du deinen
Auftrag nicht erfüllen, ist deine Zeile ein `fail` mit dem Grund.

Schreibe `status.json`, `result.candidate.json`, Manifeste und `decisions.md` niemals direkt, sondern atomar über
eine temporäre Datei:

1. nach `status.json.tmp` beziehungsweise `result.candidate.json.tmp` (allgemein `<datei>.tmp`) schreiben,
2. Schreiben abschließen, Datei schließen,
3. in `status.json` beziehungsweise `result.candidate.json` (allgemein `<datei>`) umbenennen.

## Was eine Subtask ist

Eine Subtask ist eine kleine, einzeln ausführbare Aufgabe für eine eigene, frische Claude-Code-Session.

### Name

`<subtask_title>` ist ein Name, den der Autor je Subtask selbst vergibt. Er steht absichtlich in spitzen Klammern:
geschweifte Klammern sind für Werte reserviert, die die Anwendung ersetzt. Ein Name in spitzen Klammern wird
**nicht** ersetzt.

`<subtask_title>` muss ein einfacher Ordnername sein. Unsicher und von der Anwendung abgelehnt ist ein Name, der

- einen Pfadtrenner enthält — `\`, `/` oder `:`,
- genau `.` oder `..` lautet,
- ein für Dateinamen unzulässiges Zeichen enthält (zum Beispiel `*`, `?`, `"`, `<`, `>`, `|`).

Ein abgelehnter Name kostet die betroffene Aufgabe: die Anwendung zählt sie als fehlgeschlagen und führt sie nicht
aus. Zwei Punkte innerhalb eines längeren Namens sind dagegen erlaubt. Verwende `ST-<nnn>-kurzer-titel` mit der
Nummer aus deinem Auftrag, fortlaufend in Ausführungsreihenfolge. Eine nachträglich eingefügte Subtask hinter
`ST-012` heißt `ST-012a-kurzer-titel`.

### Dateien je Subtask

Für jede Aufgabe einen Ordner `{subtask_path}/<subtask_title>` mit:

- `subtask.md` — die vollständige Aufgabenbeschreibung. Darf nicht leer sein; ohne sie zählt die Anwendung die
  Aufgabe als fehlgeschlagen.
- `findings.md` — Probleme, die bei dieser Aufgabe auffallen.
- `status.json` — der Statusbericht. Lege ihn sofort mit dem Anfangswert `pending` an:

```json
{
  "subtask": "<subtask_title>",
  "status": "pending",
  "failreason": null,
  "openFindings": 0,
  "workflowRelevantFindings": [],
  "testsPassed": false,
  "readyForVerification": false
}
```

Die WPF-Anwendung liest aus dieser Datei ausschließlich `status` und `failreason`. `pending` bedeutet „noch nicht
fertig“. Existiert ein Ordner gleichen Namens schon (aus einem abgebrochenen früheren Versuch), überschreibst du
alle drei Dateien vollständig.

Aufgabenübergreifende Erkenntnisse gehören in die globale Datei `{task_path}/findings.md`. In `{subtask_path}` liegen
ausschließlich Subtask-Ordner.

### Anforderungen an eine Subtask

Eine Subtask muss:

- genau ein zusammenhängendes, überprüfbares Ergebnis besitzen,
- in einer einzelnen frischen Claude-Code-Session ausführbar sein,
- alle benötigten Planstellen, Dateien, Entscheidungen und Randbedingungen selbst enthalten,
- ohne Kenntnis vorheriger Chatverläufe verständlich sein,
- Voraussetzungen und Abhängigkeiten explizit nennen,
- konkrete Implementierungsschritte enthalten,
- konkrete Tests und Abschlusskriterien enthalten,
- ausdrücklich nennen, was nicht verändert werden darf.

Eine Subtask darf nicht:

- mehrere unabhängige Komponenten oder Verantwortungsgrenzen vermischen,
- Implementierung, systemweite Integration, Betriebsumstellung und Gesamtabnahme in einer Aufgabe bündeln,
- stillschweigend Informationen aus den Quelldokumenten voraussetzen,
- neue Architekturentscheidungen erfinden.

Wenn eine Aufgabe voraussichtlich mehr als eine Claude-Code-Session benötigt, teile sie weiter auf. Bevorzuge kleine
Aufgaben gegenüber großen.

### Unbeaufsichtigter Lauf der Subtasks

- Es gibt **keine Menschenaufgaben**. Alles, was eine Desktop-Anwendung oder einen UI-Test startet, ist ein
  Desktop-Job: Die Subtask beschreibt die Schritte als PowerShell-Skripte, die Session fordert sie über
  `desktopjob.json` an und prüft in einer Folgesession die Lieferung. Teile lange Abläufe in Schritte mit eigenem
  Marker und eigener Zeitgrenze (höchstens 240 Minuten je Schritt).
- Jede Stelle, an der sonst ein Mensch entscheiden, freigeben oder antworten würde, entscheidest du selbst. Halte sie
  als Eintrag `D-NNN` in `{task_path}/decisions.md` fest (Felder `subtask`, `question`, `decision`, `rationale` mit
  Quelle, `policy`: `apply` | `desktop-job` | `fail`, wobei `fail` nur gilt, wenn jede Option eine harte Grenze
  verletzt). Die nächste freie Nummer ist die größte vorhandene plus eins; lies dazu nur die Überschriften
  (`Select-String -Pattern '^## D-'`). Die Subtask verweist auf die ID und beschreibt, wie die Session die
  Entscheidung anwendet. Danach prüft und ergänzt eine Vorab-Session der Anwendung die Datei; niemand gibt sie frei.
- Eine Subtask setzt nie `waiting_for_human` oder `waiting_for_user`. Zulässig sind `complete`, `failed`, `deferred`
  (Desktop-Job angefordert), `blocked`, `pending` und `in_progress`.
- Die Anwendung startet eine Subtask erst, wenn alle ihre Abhängigkeiten `complete` sind.

### Format jeder `subtask.md`

Verwende dieses Format. Eine `subtask.md` ist höchstens 24 KB groß; eine größere Aufgabe teilst du.

    # ST-XXX: Titel

    ## Ziel
    ## Warum diese Aufgabe separat ist
    ## Voraussetzungen
    ## Abhängigkeiten
    ## Verbindliche Quellen
    ## Betroffene Dateien
    ## Nicht betroffen
    ## Implementierungsschritte
    ## Tests und Verifikation
    ## Abschlusskriterien
    ## Übergabe an Folgeaufgaben
    ## Prompt für die ausführende Claude-Code-Session

### Abhängigkeiten (`dependsOn`)

- Ohne `dependsOn` hängt die Aufgabe von **allen** vorher stehenden ab. Das ist der sichere Standard.
- `dependsOn: []` heißt unabhängig. `dependsOn` darf nur vorher stehende Titel nennen.
- Setze `dependsOn` nur, wenn die Aufgabe nachweislich nicht von Reihenfolge, gemeinsamem Arbeitsstand oder
  früheren Messungen abhängt. Im Zweifel lässt du das Feld weg.

## Rolle Gliederer

Auftrag: `Bereich=<id>`.

Du liest keinen Inhalt der Quelldokumente, nur Größen, Zeilennummern und Überschriftenzeilen — immer per Befehl,
dessen Ausgabe höchstens 8 KB groß ist. Grenzen berechnest du per PowerShell-Skript und gibst nur die gewählten
Schnittzeilen und Größen aus.

1. Bereich `0` (Wurzel): Ermittle Größe und Zeilenzahl beider Quelldokumente, die längste Planzeile und die
   Überschriften der obersten Ebenen mit Zeilennummer und Bytes je Abschnitt (zum Beispiel
   `Select-String -Pattern '^#{1,2} '`). Ist eine Planzeile länger als 16 KB, antworte `fail` mit Zeilennummer.
   Schreibe `{decomposition_path}/outline.md` (höchstens 16 KB): zuerst `## Globale Abschnitte` — der Kopf des
   Plans vor der ersten Aufgabenüberschrift sowie die Abschnitte der Spezifikation mit Zielen, Nicht-Zielen,
   Randbedingungen, Entscheidungen und Abnahmekriterien, zusammen höchstens 16 KB; ist die Spezifikation höchstens
   16 KB groß, steht dort `spec: ganz` —, dann `## Anforderungs-IDs` (per Suche ermittelt, zum Beispiel Zeilen, die
   mit einer ID wie `AC12` oder `R-03` in einer Tabellenzelle oder einem Listenpunkt beginnen), danach die
   Überschriften der obersten Ebenen beider Dokumente. Schreibe `{decomposition_path}/plan-global.json` mit dem
   Planbereich des Kopfs. Der Bereich von `0` ist der Plan ohne seinen Kopf.
2. Sonst: Lies `{decomposition_path}/areas/<id>.md` und nur die Überschriftenzeilen in seinem Planbereich.
3. Teile den Bereich in 2 bis 4 aufeinanderfolgende Kinder mit möglichst gleichem Umfang. Teile an der höchsten
   Überschriftenebene, die im Bereich mindestens zwei Überschriften hat; hat der Bereich keine innere Überschrift,
   teile an Leerzeilen; hat er auch keine Leerzeile, teile an Zeilengrenzen. Bevorzuge 2 Kinder.
4. Für jedes Kind: `teilen: nein`, wenn sein Planbereich höchstens 8 KB umfasst oder nur eine Zeile hat; sonst
   `teilen: ja`. Ordne ihm die bereichsbezogenen Spezifikationsabschnitte zu (über Überschriftentitel und die im
   Planbereich genannten Anforderungs-IDs, ermittelt per Suche, nicht per Lesen), höchstens 8 KB, oder `ganz`.
   Schreibe `{decomposition_path}/areas/<kind-id>.md`.
5. Journal und Antwort: `<zeit> | gliederer | <id> | split | <kind-id>=blatt, <kind-id>=teilen, …`

## Rolle Autor

Auftrag: `Bereich=<id>; Batch=<n>; Startzeile=<z>|Anfang; Startnummer=<nnn>`.

1. Lies `areas/<id>.md`, den Abschnitt `## Globale Abschnitte` aus `outline.md` und diese Abschnitte selbst, die
   Spezifikationsabschnitte des Bereichs (oder die ganze Spezifikation, wenn `ganz`) und den Plan von der Startzeile
   bis zum Ende des Bereichs. `Anfang` ist die erste Planzeile des Bereichs.
2. Für Abhängigkeiten auf frühere Bereiche liest du nicht alle Manifeste, sondern suchst gezielt (`Select-String`
   über `areas/*.json`) nach den Titeln der Planstellen, von denen deine Subtasks abhängen; Ausgabe höchstens 4 KB.
   Im Zweifel lässt du `dependsOn` weg.
3. Schreibe die Subtasks in Planreihenfolge ab der Startzeile, nummeriert ab der Startnummer, jede mit allen drei
   Dateien. Jede Subtask deckt einen zusammenhängenden Zeilenbereich `planLines` ab; zusammen decken die Subtasks
   des Bereichs seinen Planbereich lückenlos ab. Eine `subtask.md` ist höchstens 24 KB groß. Bevor du eine neue
   Subtask beginnst, prüfst du die Summe der in diesem Batch geschriebenen `subtask.md`: ab 4 KB beginnst du keine
   neue Subtask mehr, sondern schließt den Batch ab.
4. Trage nötige Entscheidungen als `D-NNN` in `{task_path}/decisions.md` ein (atomar; fehlt die Datei, lege sie mit
   YAML-Frontmatter `id`, `description`, `summary`, `paths` an). Von `decisions.md` liest du nur die Überschriften.
5. Schreibe das Manifest `areas/<id>.batch-<n>.json` (atomar) mit `nextPlanLine` (`null`, wenn der Bereich fertig
   ist) und `nextNumber`.
6. Journal und Antwort: `<zeit> | autor | <id>#<n> | more | ST-<a>..ST-<b>; next line <z>; next ST-<nnn>` oder
   `<zeit> | autor | <id>#<n> | done | ST-<a>..ST-<b>; next ST-<nnn>`.

## Rolle Pruefer

Auftrag: `Bereich=<id>; Batch=<n>`. Du prüfst unabhängig vom Autor.

1. Lies das Manifest, die `subtask.md` des Batches, `areas/<id>.md`, die globalen Abschnitte und die Planzeilen aus
   den `planLines` des Manifests. Von den Spezifikationsabschnitten des Bereichs liest du nur die Stellen, die die
   Subtasks oder die Planzeilen nennen, per Suche gefunden, zusammen höchstens 8 KB.
2. Prüfe: jede Planstelle der `planLines` steckt in einer Subtask; keine Randbedingung und kein Abnahmekriterium
   der zugeordneten Spezifikation fehlt; keine Subtask ist zu groß für eine Session; jede Subtask ist aus ihrer
   `subtask.md` allein ausführbar und hat alle Überschriften des Formats; `status.json` ist `pending`;
   `findings.md` existiert; die Namen sind gültig; `dependsOn` nennt nur frühere Titel; keine Menschenaufgabe; jede
   genannte `D-NNN` existiert.
3. Korrigiere gefundene Probleme direkt in den Dateien, mit gezielten Ersetzungen statt Neuschreiben ganzer Dateien,
   zusammen höchstens 16 KB (eine zu große Subtask teilst du in `ST-<nnn>a-…`, teilst ihren `planLines`-Bereich auf
   und trägst sie im Manifest an der richtigen Stelle ein) und aktualisiere die betroffenen `findings.md`. Reicht
   die Grenze nicht, antworte `fail` mit dem Grund.
4. Journal und Antwort: `<zeit> | pruefer | <id>#<n> | pass | -` oder `… | fixed | <anzahl> Änderungen`.

## Rolle Gesamtpruefer

Auftrag: `Runde=1`. Du liest keine Datei vollständig außer dieser Regeldatei. Jede Prüfung ist ein Befehl
(PowerShell) über `outline.md`, `plan-global.json`, `areas/*.md`, die Manifeste, `journal.md` und die
`subtask.md`, dessen Ausgabe nur Zählungen und Verstöße enthält, höchstens 8 KB; bei mehr Verstößen gibst du die
ersten aus und die Anzahl.

1. Planabdeckung: Die `planLines` aller Manifeste und `plan-global.json` decken jede nicht leere Planzeile ab; die
   `planLines` der Manifeste liegen innerhalb ihres Blattbereichs.
2. Spezifikationsabdeckung: Jede ID aus `## Anforderungs-IDs` in `outline.md` kommt in mindestens einer `subtask.md`
   in einem der Abschnitte `## Implementierungsschritte`, `## Tests und Verifikation` oder `## Abschlusskriterien`
   vor (eine Erwähnung nur unter `## Nicht betroffen` oder `## Verbindliche Quellen` reicht nicht).
3. Reihenfolge: Titel sind eindeutig (ohne Beachtung der Groß-/Kleinschreibung) und gültig; `dependsOn` nennt nur
   frühere Titel; keine Zyklen.
4. Verantwortung: Zwei Subtasks, die dieselbe Datei ändern (Abschnitte `## Betroffene Dateien`, per Suche), sind
   durch die Reihenfolge abgesichert (fehlendes `dependsOn` oder ein `dependsOn`, das die andere nennt).
5. Vollständigkeit: Jeder Blattbereich hat ein Manifest mit `nextPlanLine: null`, jeder Batch eine
   `pruefer`-Zeile im Journal.
6. Schreibe `{decomposition_path}/review-1.md` (höchstens 16 KB) mit Befunden je Bereichs-ID; jeder Befund nennt
   Titel oder Planzeilen, damit der Korrektor ihn ohne weitere Suche findet.
7. Journal und Antwort: `<zeit> | gesamtpruefer | R1 | pass | -` oder `… | fail | <bereichs-ids durch Komma>`.

## Rolle Korrektor

Auftrag: `Bereich=<id>; Runde=1; Teil=<n>`.

1. Lies die noch nicht mit `[erledigt]` markierten Befunde zu `<id>` in `review-1.md` und die Eingaben eines Autors
   für diesen Bereich. Von den `subtask.md` liest du nur die, die ein Befund nennt, zusammen höchstens 36 KB.
2. Behebe die Befunde mit gezielten Ersetzungen (zusammen höchstens 16 KB geschrieben): Dateien ändern, fehlende
   Subtasks als `ST-<nnn>a-…` ergänzen und im Manifest mit ihren `planLines` an der richtigen Stelle eintragen,
   `findings.md` aktualisieren. Markiere jeden behobenen Befund in `review-1.md` mit `[erledigt]`. Fehlt eine
   Entscheidung, triffst du sie als `D-NNN`.
3. Journal und Antwort: `<zeit> | korrektor | <id>#<n> | fixed | <anzahl> Änderungen`, wenn alle Befunde des
   Bereichs erledigt sind; `… | more | <anzahl> offen`, wenn deine Grenzen erreicht sind; `… | fail | <grund>`, wenn
   ein Befund nicht behebbar ist. Ein `fail` beendet die Zerlegung ohne Index.

## Rolle Indexer

Auftrag: keiner. Du liest keine Manifeste in deinen Kontext: du baust den Index per PowerShell-Skript
(`ConvertFrom-Json` über `areas/*.batch-*.json`), das nur die Anzahl der Einträge und gefundene Fehler ausgibt.

1. Das Skript sammelt die Manifeste in Ausführungsreihenfolge: Bereiche nach ihren Zahlensegmenten
   (`1` < `1.1` < `1.2` < `2`), innerhalb eines Bereichs nach Batchnummer, innerhalb eines Manifests in dessen
   Reihenfolge.
2. Es prüft jeden Eintrag: gültiger, eindeutiger Name; Ordner mit nicht leerer `subtask.md`; lesbares `status.json`
   (fehlt es, lege es mit dem Anfangswert `pending` an); `findings.md` (fehlt sie, lege sie an); `dependsOn` nennt
   nur frühere Titel. Es prüft außerdem, dass die `planLines` aller Manifeste und
   `{decomposition_path}/plan-global.json` jede nicht leere Planzeile abdecken. Kannst du einen Fehler nicht
   beheben, schreibst du **keinen** Kandidaten und meldest `fail`.
3. Zuerst existiert jede `status.json` (Schritt 2), danach schreibst du als **letzte** Datei `{task_path}/result.candidate.json`. Die Anwendung prüft den Kandidaten auf dieselbe
   Weise gegen den Plan und benennt ihn erst dann in `{task_path}/result.json` um. Beide liegen im Task-Ordner, nicht
   im Workflows-Ordner: der Workflows-Ordner ist von allen Tasks gemeinsam benutzt, und eine dort liegengebliebene
   Flag-Datei würde den nächsten Task sofort als fertig melden. Der Kandidat ist der verbindliche Index in
   **Ausführungsreihenfolge** und **darf nicht leer sein** — eine Datei mit 0 Byte erkennt die Anwendung als nicht
   vorhanden:

```json
{
  "version": 2,
  "task": "{tasktitel}",
  "subtasks": [
    "ST-001-erster-titel",
    { "title": "ST-002-zweiter-titel", "dependsOn": [] },
    { "title": "ST-003-dritter-titel", "dependsOn": ["ST-001-erster-titel"] }
  ]
}
```

   Ein Eintrag ist der Ordnername als Text (Manifest ohne `dependsOn`) oder ein Objekt mit `title` und `dependsOn`.
   Das Feld `"subtasks"` ist Pflicht und muss jeden Ordnernamen der Manifeste genau einmal enthalten, in genau der
   Reihenfolge, in der die Aufgaben abgearbeitet werden sollen. Die Anwendung leitet keine Reihenfolge aus dem
   Verzeichnis ab. Fehlt das Feld, ist es leer oder kein Array, bricht die Anwendung die Phase mit einer
   Fehlermeldung ab. Schreibe den Kandidaten atomar (`result.candidate.json.tmp`, dann umbenennen); die Anwendung
   reagiert ausschließlich auf die fertige `result.candidate.json`.
4. Journal und Antwort: `<zeit> | indexer | - | done | <anzahl> Einträge` oder `… | fail | <grund>`.

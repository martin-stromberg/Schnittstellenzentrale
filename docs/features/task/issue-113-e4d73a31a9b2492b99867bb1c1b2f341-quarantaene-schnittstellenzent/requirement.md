# Übersetzte Anforderung – Quarantäne `ODataImportTests.ImportOData_RecognizesODataType_AndImportsEndpoints` (Issue #113)

## Fachliche Zusammenfassung

Der Flake-Analyzer (`scripts/Analyze-FlakyTestResults.ps1`) hat den Playwright-Test `Schnittstellenzentrale.Tests.Playwright.ODataImportTests.ImportOData_RecognizesODataType_AndImportsEndpoints` über die Fehlraten-Regel als Quarantäne-Kandidaten eingestuft (1 Fehlschlag in 5 Ausführungen = 20 %, exakt am Schwellwert; der Test ist nicht `[Flaky]`-markiert, daher lief kein automatischer Retry). Ursache des Fehlschlags (Run 45334831871, Job `os-interface tests`, 2026-11-24) ist ein deterministischer Selektor-Fehler mit Daten-/Timing-Abhängigkeit — kein Umgebungs-Flake: `Page.GetByText("OData")` ist ein unscharfer Substring-Selektor über die ganze Seite und resolvte zur Laufzeit zwei Elemente (den Baum-Eintrag `OData-CRUD-Anwendung` aus Testdaten des Schwestertests `ImportOData_CrudOperation_PersistsChange` sowie den eigentlichen Form-Hinweis `<span>OData</span>` im `ApplicationEditor`), was den Playwright-Strict-Mode brach. Gefordert ist die vollständige Härtung der verbleibenden unscharfen Selektoren und Klick-Lücken in `ODataImportTests` sowie die Dokumentation des Fehlerbilds unter „Bekannte Fehlerbilder" in `docs/help/stabilitaet/os-interface-tests.md`.

## Fachlicher Scope

- **Verarbeitungseinheit:** Eine Fact-Ausführung der Testklasse `ODataImportTests` (Facts `ImportOData_RecognizesODataType_AndImportsEndpoints` und `ImportOData_CrudOperation_PersistsChange`) innerhalb der xUnit-Collection `"Playwright"` gegen den gemeinsamen `PlaywrightServer` (echte Kestrel-Bindung, Port 5099, benannte Shared-Cache-In-Memory-SQLite pro Server-Fixture). Fachlich prüft der Ablauf: Anwendung mit OData-Schnittstellen-URL anlegen → Typ-Erkennungshinweis (`.sz-form-hint` „OData") im `ApplicationEditor` → OData-Import-Dialog mit Vorschau → Übernehmen → importierte Entity-Set-Endpunkte (`GET Applications`) im Anwendungsbaum.
- **Auslösende Ereignisse:** Automatisierte Ausführung im CI-Job `os-interface tests` (best-effort-Lane in `pr-staging-ci.yml`/`staging-ci.yml`) sowie lokale Läufe via `dotnet test -- --filter "Category=OsInterface"`.
- **Erwartete Wirkung:** (1) Der Test läuft deterministisch grün — alle Locators resolven eindeutig unabhängig von Render-Timing und Datenbestand, kein Strict-Mode-Verstoß durch seitenweite Substring-Selektoren; (2) der Analyzer-Befund fällt nach dem Merge unter die Quarantäne-Schwelle (mindestens ein sauberer `os-interface tests`-Lauf); (3) das Fehlerbild ist mit Issue-Verweis in `docs/help/stabilitaet/os-interface-tests.md` dokumentiert; (4) Issue #113 wird geschlossen.
- **Umgang mit fehlenden Objekten:**
  - Testdaten (Anwendungen `OData-Test-Anwendung` / `OData-CRUD-Anwendung`): pro Fact **erzeugen**; die Namen sind bereits methodeneindeutig.
  - Datenbestand der Shared-Cache-DB: wird seit Issue #118 pro Fact in `PlaywrightTestBase.InitializeAsync` über `TestDatabaseSeeder.ResetAsync` deterministisch **verworfen** (`DELETE FROM` über alle Modelltabellen) — eine weitergehende Isolation ist nur zu erwägen, falls Restkopplung beobachtet wird.
  - Helfer `PlaywrightExpand.ExpandWithRetryAsync` (unter `Playwright/Infrastructure/`): vorhanden, **wiederverwenden** — nicht neu implementieren.
- **Scope-Ausschlüsse:**
  - Keine `[Flaky]`-Markierung: Die Vergaberegeln verlangen einen dokumentierten Umgebungs-Flake; hier lag ein Testfehler (Selektor-Defekt) vor, den ein Retry kaschieren statt beheben würde — ausdrücklich nicht vorgesehen.
  - Keine Produktcode-Änderung (keine Änderungen an `ApplicationEditor`, Baum-Komponenten oder Import-Logik).
  - Keine Änderung an Analyzer, Retry-Mechanismus oder CI-Workflows (`Analyze-FlakyTestResults.ps1`, `Retry-FlakyTests.ps1`, `pr-staging-ci.yml`, `staging-ci.yml` bleiben unverändert).
  - Keine flächendeckende Selektor-Härtung aller Playwright-Testklassen — begrenzt auf `ODataImportTests` (Schwestertest `ImportOData_CrudOperation_PersistsChange` wird wegen identischer Muster mitgehärtet, analog zur Konvention aus Issue #112).

## Betroffene Klassen und Komponenten

Reine Test- und Dokumentationsänderung — keine Datenmodell-, Service- oder UI-Änderungen:

- **`src/Schnittstellenzentrale.Tests/Playwright/ODataImportTests.cs`** (Hauptartefakt):
  - Zeile 31: `Page.Locator(".sz-form-hint", new() { HasText = "OData" })` — primärer Fix bereits umgesetzt (Commit `9ae3a54`, Vorfahre des aktuellen Branch; Stand nur absichern, nicht erneut ändern).
  - Zeile 43: `Page.GetByText("OData-Import-Vorschau")` — seitenweiter Substring-Selektor, zu kontextbinden (z. B. auf den Vorschau-/Dialog-Container).
  - Zeile 45: `Page.GetByText("GET Applications")` — seitenweiter Substring-Selektor in der Import-Vorschau, zu kontextbinden.
  - Zeilen 52–53 und 86–87: doppelter Blindklick `appChevron.ClickAsync()` — durch `PlaywrightExpand.ExpandWithRetryAsync(waitTarget, clickTarget)` ersetzen (verifizierter Expand statt Toggle-Blindklick).
  - Zeilen 58, 92 und 107–112: `groupChevron`-/`restoredGroupChevron`-Blindklicks — gleiches Muster anwenden, sofern die Expand-Verifikation ein geeignetes `waitTarget` hat.
  - Zeilen 37, 79, 96: `.First`-Zugriffe auf `.sz-tree-item-btn`-Locators — fachlich prüfen, ob Mehrfachtreffer möglich sind; ggf. durch Filter auf die eigene `.sz-tree-row` eindeutig machen.
- **`src/Schnittstellenzentrale.Tests/Playwright/Infrastructure/PlaywrightExpand.cs`**: vorhandener Retry-Helfer `ExpandWithRetryAsync` (bis zu 3 Klickversuche, 5-s-Warte pro Versuch, finales `WaitForAsync` mit Default-Timeout) — Referenzmuster, siehe Einsatz in `ODataEndpointExecutionTests` (Zeilen 65, 85, 104) und `TreeCollapseTests`.
- **`docs/help/stabilitaet/os-interface-tests.md`**: Abschnitt „Bekannte Fehlerbilder" um das Fehlerbild „seitenweiter Substring-Selektor kollidiert mit Baum-Testdaten → Strict-Mode-Verstoß" ergänzen (inkl. Verweis auf Issue #113 und Run 45334831871).
- **Tests:** Keine neuen Tests. Nachweis über die gehärteten Facts selbst in der OS-Lane; die Meta-Tests `FlakyConventionTests` und `TraitParityTests` (reguläre Lane) müssen unverändert grün bleiben (keine Attributänderungen).

## Implementierungsansatz

1. **Bestand verifizieren:** Der im Issue-Abschnitt „Behebungsstand" genannte Selektor-Fix ist bereits im Code — Commit `9ae3a54` („fix: Flaky GetByText-Selektor in ODataImportTests gehaertet") ist Vorfahre des aktuellen Branch und von `staging`; Zeile 31 verwendet den klassengebundenen `.sz-form-hint`-Locator. Der im Issue genannte Remote-Branch `task/issue-113-d5936f01...` existiert nicht, der Commit wurde aber über eine andere Linie gemergt — der primäre Fix ist also bereits ausgeliefert, verbleibender Scope sind die Sekundär-Selektoren, die Dokumentation und die CI-Beobachtung.
2. **Verbleibende Selektoren härten:** `GetByText("OData-Import-Vorschau")` und `GetByText("GET Applications")` durch kontextgebundene Locators ersetzen (eindeutige `.sz-*`-Klasse bzw. `.Filter(new() { Has = ... })` auf der eigenen `.sz-tree-row`); `.First`-Zugriffe nur dort belassen, wo Mehrfachtreffer fachlich ausgeschlossen sind.
3. **Blindklicks ersetzen:** Die doppelten `appChevron.ClickAsync()`-Aufrufe (früherer Workaround für verlorene Klicks/Reload-Nachladebedarf) durch `PlaywrightExpand.ExpandWithRetryAsync(appExpanded, appChevron)` ersetzen — der Helfer prüft die Sichtbarkeit des Expand-Ergebnisses vor jedem Klick (Toggle-Semantik-sicher) und deckt das „Zuklappen + Aufklappen löst `ReloadApplicationDataAsync` aus"-Szenario explizit ab (siehe Kommentar in `PlaywrightExpand.cs`).
4. **Fehlerbild dokumentieren:** Neuer Eintrag unter „Bekannte Fehlerbilder" in `docs/help/stabilitaet/os-interface-tests.md` — Symptom (`strict mode violation`: `GetByText("OData")` resolvte zu 2 Elementen, Sofort-Fehlschlag), Ursache (seitenweiter Substring-Selektor + methodenübergreifend sichtbarer Baum-Eintrag `OData-CRUD-Anwendung`; zum Fehlerzeitpunkt akkumulierten Testdaten noch über Facts — inzwischen `TestDatabaseSeeder.ResetAsync` pro Fact, Issue #118), Fix (`.sz-form-hint`-Locator), Verweis auf Issue #113 und Run 45334831871.
5. **Lokale Verifikation:** `dotnet test -- --filter "FullyQualifiedName~ODataImportTests"` (gezielt), danach komplette OS-Lane `dotnet test -- --filter "Category=OsInterface"` mit `CI=true` sowie die reguläre Lane `dotnet test -- --filter "Category!=OsInterface"` (inkl. `FlakyConventionTests`/`TraitParityTests`).
6. **Abnahme:** PR gegen `staging` mit Closing-Keyword `Closes #113` in der Commit-Message (Staging-Workflow: Issue schließt erst bei Promotion nach main); PR-Checks fail-fast überwachen; danach mindestens einen `os-interface tests`-Lauf ohne Fehlschlag dieses Tests abwarten bzw. Analyzer-Befund unterhalb der Quarantäne-Schwelle verifizieren.

## Konfiguration

Keine Konfiguration erforderlich — reine Test- und Dokumentationsänderung; weder anwendungsseitige Einstellungen noch CI-/Skript-Parameter werden angepasst.

## Offene Fragen

1. **Restscope trotz bereits gemergtem Primär-Fix:** `9ae3a54` ist bereits Vorfahre von `staging`, obwohl der im Issue genannte Fix-Branch remote fehlt. Annahme: Der verbleibende Auftrag umfasst die Sekundär-Selektoren (Offene Punkte des Issues), die Dokumentation des Fehlerbilds und die CI-Beobachtung — nicht die Wiederholung des bereits ausgelieferten Fixes.
2. **Testdaten-Isolation (optionaler Punkt des Issues):** Das Issue schlägt „eindeutige Namen pro Methode oder DB-Reset" vor. Der DB-Reset existiert seit Issue #118 (`TestDatabaseSeeder.ResetAsync` pro Fact in `PlaywrightTestBase.InitializeAsync`); die Testnamen sind bereits methodeneindeutig. Annahme: Keine weitere Isolation erforderlich — nur falls die gehärteten Selektoren weiterhin Fremddaten matchen würden, wäre nachzuschärfen.
3. **Schwestertest ohne eigenen Befund:** `ImportOData_CrudOperation_PersistsChange` hat keinen Analyzer-Befund, teilt aber die identischen Selektor-/Klick-Muster. Annahme: Mit härtung analog zur Konvention aus Issue #112 (Geschwistertests ohne eigenen Befund werden gehärtet, aber nicht `[Flaky]`-markiert).

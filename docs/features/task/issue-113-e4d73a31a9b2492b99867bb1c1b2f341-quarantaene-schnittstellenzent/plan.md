# Umsetzungsplan: Quarantäne-Härtung `ODataImportTests` (Issue #113)

## Übersicht

Restarbeiten zu GitHub-Issue #113: Die verbleibenden unscharfen Selektoren und Blindklicks in `src/Schnittstellenzentrale.Tests/Playwright/ODataImportTests.cs` werden gehärtet (seitenweite `GetByText`-Selektoren kontextbinden, doppelte `appChevron.ClickAsync()`- und `groupChevron`-/`restored*`-Blindklicks durch `PlaywrightExpand.ExpandWithRetryAsync` ersetzen, `.First`-Zugriffe entfernen bzw. scopen). Der Primär-Fix (`.sz-form-hint`-Locator, Commit `9ae3a54`) ist bereits auf dem Branch — er wird nicht angefasst. Zusätzlich wird das Fehlerbild unter „Bekannte Fehlerbilder" in `docs/help/stabilitaet/os-interface-tests.md` dokumentiert und der PR gegen `staging` mit `Closes #113` gestellt.

## Scope-Klärung

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Eine Fact-Ausführung der Testklasse `ODataImportTests` (Facts `ImportOData_RecognizesODataType_AndImportsEndpoints` und `ImportOData_CrudOperation_PersistsChange`) in der xUnit-Collection `"Playwright"` gegen den gemeinsamen `PlaywrightServer` (Port 5099, Shared-Cache-In-Memory-SQLite) |
| Auslösende Ereignisse | CI-Job `os-interface tests` (best-effort) sowie lokale Läufe via `dotnet test -- --filter "Category=OsInterface"` |
| Erwartete Wirkung | (1) Beide Facts laufen deterministisch grün — jeder Locator resolved eindeutig, kein Strict-Mode-Verstoß durch seitenweite Substring-Selektoren; (2) Analyzer-Befund fällt nach dem Merge unter die Quarantäne-Schwelle; (3) Fehlerbild ist mit Issue-/Run-Verweis dokumentiert; (4) Issue #113 wird geschlossen |
| Umgang mit fehlenden Objekten | Testdaten (`OData-Test-Anwendung`, `OData-CRUD-Anwendung`): pro Fact **erzeugen** (Namen bereits methodeneindeutig). Datenbestand der Shared-Cache-DB: pro Fact deterministisch **verwerfen** (bereits vorhanden: `TestDatabaseSeeder.ResetAsync` in `PlaywrightTestBase.InitializeAsync`, Issue #118). Helfer `PlaywrightExpand.ExpandWithRetryAsync`: **wiederverwenden** (vorhanden unter `Playwright/Infrastructure/`, Referenzmuster in `ODataEndpointExecutionTests`/`TreeCollapseTests`) — nicht neu implementieren |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Keine `[Flaky]`-Markierung für `ODataImportTests` | Die Vergaberegeln verlangen einen dokumentierten Umgebungs-Flake; hier lag ein Testfehler (Selektor-Defekt) vor, den ein Retry kaschieren statt beheben würde — im Auftrag explizit nicht vorgesehen | bestätigt (2026-11-29, Quelle: Issue #113-Beschreibung) |
| 2 | Keine Produktcode-Änderung (`ApplicationEditor`, Baum-Komponenten, Import-Logik bleiben unverändert) | Reine Test-/Dokumentationshärtung laut Anforderung | bestätigt (2026-11-29, Quelle: Issue #113-Beschreibung) |
| 3 | Keine Änderung an Analyzer/Retry/CI (`Analyze-FlakyTestResults.ps1`, `Retry-FlakyTests.ps1`, `pr-staging-ci.yml`, `staging-ci.yml`) | Außerhalb des Issue-Scopes | bestätigt (2026-11-29, Quelle: Issue #113-Beschreibung) |
| 4 | Keine flächendeckende Selektor-Härtung anderer Playwright-Testklassen — `ODataEndpointExecutionTests` enthält identische Muster (`GetByText("OData-Import-Vorschau")` Z. 52/144, `.First`-Zugriffe), bleibt aber unverändert | Issue-Scope begrenzt auf `ODataImportTests`; Schwestertest `ImportOData_CrudOperation_PersistsChange` wird wegen identischer Muster mitgehärtet (Konvention aus Issue #112) | bestätigt (2026-11-29, Quelle: Issue #113-Beschreibung) |
| 5 | Keine zusätzliche Testdaten-Isolation (z. B. Fact-eigene DBs, Collection-Split) | DB-Reset pro Fact existiert seit Issue #118 und macht die ursprüngliche Alt-Daten-Akkumulation unmöglich; nur nachschärfen, falls Restkopplung beobachtet wird | bestätigt (2026-11-29, Quelle: Issue #113-Beschreibung) |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Dialog-Titel-Assertion (Z. 43) | `Page.Locator(".sz-dialog__title", new() { HasText = "OData-Import-Vorschau" })` statt `GetByText` | `.sz-dialog__title` ist die eindeutige Sz-Klasse des Dialog-Titels in `SzDialog.razor` (Z. 6); der Titel kommt aus `ImportDialog` und ist nicht OData-spezifisch im DOM — Kontextbindung über die Klasse statt über den Text |
| Vorschau-Eintrag-Assertion (Z. 45) | `Page.Locator(".sz-dialog .import-section__item", new() { HasText = "GET Applications" })` | Scoping auf den offenen Import-Dialog plus die stabile Item-Klasse verhindert Kollisionen mit Baum-Einträgen gleichen Namens; `HasText` matched den gerenderten Text „GET /Applications — GET Applications" |
| Scoping-Container für den App-Subbaum | `appRow.Locator("xpath=..")` auf die per `.Filter(Has = .sz-tree-item-btn <AppName>)` gefundene `.sz-tree-row` | Der Wrapper-`<div @key="app.Id">` in `ApplicationGroupTree.RenderApplication` enthält Zeile und `.sz-tree-children` — alle Kind-Lookups (Gruppenzeile, Endpunkt-Buttons) laufen darunter und können keine Fremd-Apps treffen |
| `waitTarget` für den App-Expand (Z. 52–53, 86–87) | Der importierte Endpunkt (`appScope.Locator(".sz-tree-item-btn", HasText "GET Applications")`), nicht das Chevron-Icon | Die App ist nach dem Klick auf den Namen bereits expandiert — `ExpandWithRetryAsync` mit dem noch fehlenden Kindelement erzwingt genau das Zuklappen+Aufklappen, das `ReloadApplicationDataAsync` auslöst ( dokumentierte Semantik in `PlaywrightExpand.cs`, Referenz `ODataEndpointExecutionTests` Z. 55–67). Chevron-Down als `waitTarget` wäre sofort sichtbar und würde den Nachlade-Zyklus auslassen |
| `waitTarget` für die Gruppen-Expands (`groupChevron`, `restoredChevron`, `restoredGroupChevron`) | `.sz-icon-chevron-down` innerhalb der `.sz-tree-chevron-btn` der jeweiligen Zeile | Für noch nicht expandierte Knoten ist das Chevron-Down-Icon das etablierte Expand-Indikator-Muster (`appExpanded` in `ODataEndpointExecutionTests`, `ExpandSystemGroupAsync`/`ExpandSystemApplicationAsync` in `TreeCollapseTests`) |
| `.First`-Zugriffe (Z. 37, 79, 96) | Entfernen bzw. durch Scoping ersetzen — kein `.First` mehr | Nach dem DB-Reset pro Fact sind die Treffer eindeutig; die Strict-Mode-Prüfung bleibt als Guard bestehen und meldet künftige Mehrfachtreffer sofort statt sie zu kaschieren. Z. 96 wird zusätzlich auf `appScope` eingeschränkt |

## Programmabläufe

### Fact `ImportOData_RecognizesODataType_AndImportsEndpoints` (gehärtet)

1. `Page.GotoAsync(BaseUrl)`, `WaitForLoadStateAsync(NetworkIdle)`, Tab „Workspaces" klicken — unverändert.
2. „+ Neue Anwendung"-Dialog öffnen, `Name`/`Basis-URL`/`Schnittstellen-URL` füllen — unverändert.
3. Assertion `.sz-form-hint` (HasText „OData") sichtbar — unverändert (bereits gehärtet, Commit `9ae3a54`).
4. „Speichern" → Assertion `.sz-tree-item-btn` (HasText „OData-Test-Anwendung") sichtbar — unverändert.
5. App-Button klicken — Locator ohne `.First` (Strict-Mode-Guard).
6. „OData-Import"-Button sichtbar + klicken — unverändert.
7. Assertion `.sz-dialog__title` (HasText „OData-Import-Vorschau") sichtbar — neu kontextgebunden.
8. Assertion `.sz-dialog .import-section__item` (HasText „GET Applications") sichtbar — neu kontextgebunden.
9. „Übernehmen" klicken — unverändert.
10. `appRow` per `.Filter(Has = .sz-tree-item-btn "OData-Test-Anwendung")` bestimmen; `appScope = appRow.Locator("xpath=..")`; `appChevron = appRow.Locator(".sz-tree-chevron-btn")`.
11. `PlaywrightExpand.ExpandWithRetryAsync(appScope.Locator(".sz-tree-item-btn", HasText "GET Applications"), appChevron)` — ersetzt den Doppelklick; löst ggf. Zuklappen+Aufklappen und damit `ReloadApplicationDataAsync` aus.
12. `groupRow = appScope.Locator(".sz-tree-row").Filter(Has = .sz-tree-item-label "Applications")`; `groupChevron = groupRow.Locator(".sz-tree-chevron-btn")`; `groupExpanded = groupRow.Locator(".sz-tree-chevron-btn .sz-icon-chevron-down")`.
13. `PlaywrightExpand.ExpandWithRetryAsync(groupExpanded, groupChevron)` — ersetzt den Blindklick.
14. Assertion `appScope.Locator(".sz-tree-item-btn", HasText "GET Applications")` sichtbar — unveränderte Ziel-Assertion, nun gescoped.

Beteiligte Klassen/Komponenten: `ODataImportTests`, `PlaywrightExpand`, `SzDialog` (`.sz-dialog__title`), `ImportDialog` (`.import-section__item`), `ApplicationGroupTree` (`.sz-tree-row`/`.sz-tree-chevron-btn`/`.sz-icon-chevron-down`/`.sz-tree-item-label`/`.sz-tree-item-btn`).

### Fact `ImportOData_CrudOperation_PersistsChange` (gehärtet)

1. Analog Fact 1: App `OData-CRUD-Anwendung` anlegen und speichern (ohne Hint-Assertion — unverändert).
2. App-Button klicken ohne `.First`; „OData-Import" → „Übernehmen" — unverändert (kein Dialog-Titel-Assert nötig, bleibt unverändert).
3. `appScope`-Aufbau wie Fact 1; `ExpandWithRetryAsync` mit `waitTarget` = importiertes Kindelement „GET Applications" ersetzt den Doppelklick (Z. 86–87).
4. `groupRow`/`groupChevron` unter `appScope` gescoped; `ExpandWithRetryAsync(groupExpanded, groupChevron)` ersetzt den Blindklick (Z. 92).
5. Assertion `.sz-tree-item-btn` „GET Applications" sichtbar (gescoped auf `appScope`).
6. Endpunkt auswählen: `appScope.Locator(".sz-tree-item-btn", HasText "GET Applications").ClickAsync()` ohne `.First` (Z. 96).
7. `Page.GotoAsync(BaseUrl)` + NetworkIdle + Tab „Workspaces" — unverändert.
8. `restoredRow`/`restoredChevron` unter `appScope`-Muster (App ist nach Reload collapsed): `ExpandWithRetryAsync(restoredRow.Locator(".sz-tree-chevron-btn .sz-icon-chevron-down"), restoredChevron)` ersetzt den Blindklick (Z. 107).
9. `restoredGroupRow` analog; `ExpandWithRetryAsync(restoredGroupExpanded, restoredGroupChevron)` ersetzt den Blindklick (Z. 112).
10. Abschluss-Assertion `.sz-tree-item-btn` „GET Applications" sichtbar (gescoped).

Beteiligte Klassen/Komponenten: `ODataImportTests`, `PlaywrightExpand`, `ApplicationGroupTree`.

### Dokumentation und Abnahme

1. Neuen Eintrag unter „Bekannte Fehlerbilder" in `docs/help/stabilitaet/os-interface-tests.md` ergänzen: Symptom (`strict mode violation`: `Page.GetByText("OData")` resolvte zu 2 Elementen — Baum-Eintrag `OData-CRUD-Anwendung` + verschachtelter `<span>OData</span>` in `.sz-form-hint` — Sofort-Fehlschlag), Ursache (seitenweiter Substring-Selektor + zum Fehlerzeitpunkt akkumulierende Testdaten über Facts — inzwischen `TestDatabaseSeeder.ResetAsync` pro Fact, Issue #118), Fix (`.sz-form-hint`-Locator + Kontextbindung der Sekundär-Selektoren), Verweis auf Issue #113 und Run 45334831871.
2. Commit mit `Closes #113`, PR gegen `staging`, PR-Checks fail-fast überwachen, `os-interface tests`-Lauf ohne Fehlschlag dieses Tests abwarten.

## Neue Klassen

Keine — `PlaywrightExpand` ist vorhanden und wird wiederverwendet.

## Änderungen an bestehenden Klassen

### `ODataImportTests` (Testklasse)

- **Geänderte Methoden:**
  - `ImportOData_RecognizesODataType_AndImportsEndpoints` — `GetByText`-Selektoren (Z. 43, 45) durch klassengebundene Locators ersetzen; `.First` am App-Button-Klick (Z. 37) entfernen; Doppelklick `appChevron` (Z. 52–53) und Blindklick `groupChevron` (Z. 58) durch `PlaywrightExpand.ExpandWithRetryAsync` ersetzen; Gruppen-Lookup unter den App-Subbaum scopen.
  - `ImportOData_CrudOperation_PersistsChange` — gleiches Muster: `.First` (Z. 79, 96) entfernen/scopen; Doppelklick (Z. 86–87) und Blindklicks `groupChevron`/`restoredChevron`/`restoredGroupChevron` (Z. 92, 107, 112) durch `ExpandWithRetryAsync` ersetzen.
- **Neue Methoden:** optional private Hilfsmethode zum Aufbau des `appScope`-Locator-Paars (`appRow`/`appScope`/`appChevron`), wenn die dreifache Wiederholung die Lesbarkeit leidet — sonst inline wie im Referenzmuster.
- **Keine** Attributänderungen (`[Collection]`, `[OsInterface]`, `[Fact]` bleiben; kein `[Flaky]`).

### `docs/help/stabilitaet/os-interface-tests.md` (Dokument)

- **Neuer Eintrag** im Abschnitt „Bekannte Fehlerbilder" (nach dem Issue-#118-Eintrag): „Seitenweiter Substring-Selektor kollidiert mit Baum-Testdaten → Strict-Mode-Verstoß" mit Symptom/Ursache/Fix und Verweisen auf Issue #113 und Run 45334831871.

## Datenbankmigrationen

Keine.

## Validierungsregeln

Keine.

## Konfigurationsänderungen

Keine.

## Seiteneffekte und Risiken

- **`ODataEndpointExecutionTests`:** Enthält identische unscharfe Muster und bleibt unverändert (bewusster Scope-Ausschluss) — ein analoger Strict-Mode-Fehlschlag ist dort weiterhin möglich; akzeptiertes Restrisiko, ggf. Folge-Issue.
- **`ExpandWithRetryAsync`-Semantik beim App-Expand:** Ist der Import fehlgeschlagen, läuft die Klick-Sequenz dreimal (Zuklappen/Aufklappen) und schlägt erst am finalen `WaitForAsync` fehl — verlängert die Fehlerlaufzeit um bis zu ~10 s pro Expand, ohne Produktiv-Wirkung.
- **DOM-Abhängigkeit `xpath=..`:** Der `appScope` setzt voraus, dass App-Zeile und `.sz-tree-children` unter demselben Wrapper-`<div>` liegen (`ApplicationGroupTree.RenderApplication`, Z. 498–537). Bei Markup-Umbau müsste der Locator angepasst werden — gleiches Risiko wie bei allen `.sz-*`-Selektoren, keine zusätzliche Fragilität.
- **Trace-Artefakte:** Lokale Läufe schreiben Trace-ZIPs unter `playwright-traces/` (gitignored) und `SiteScreenshotTests` regeneriert `site/screenshots/*.png` — nach dem OS-Lane-Lauf per `git checkout` zurücksetzen, damit der Arbeitsstand sauber bleibt.

## Umsetzungsreihenfolge

1. **Fact `ImportOData_RecognizesODataType_AndImportsEndpoints` härten**
   - Voraussetzungen: `PlaywrightExpand.ExpandWithRetryAsync` vorhanden (`src/Schnittstellenzentrale.Tests/Playwright/Infrastructure/PlaywrightExpand.cs`); DOM-Klassen `.sz-dialog__title`, `.import-section__item`, `.sz-tree-row`/`.sz-tree-chevron-btn`/`.sz-icon-chevron-down`/`.sz-tree-item-label` vorhanden (`SzDialog.razor`, `ImportDialog.razor`, `ApplicationGroupTree.razor`).
   - Beschreibung: Z. 43/45 kontextbinden, `.First` Z. 37 entfernen, `appScope`/`appRow`/`appChevron`/`groupRow` aufbauen, Doppelklick und Gruppen-Blindklick durch `ExpandWithRetryAsync` ersetzen.

2. **Fact `ImportOData_CrudOperation_PersistsChange` härten**
   - Voraussetzungen: wie Schritt 1.
   - Beschreibung: Gleiches Muster auf Z. 79, 86–92, 96, 104–114 anwenden (inkl. `restoredChevron`/`restoredGroupChevron` nach `Page.GotoAsync`).

3. **Fehlerbild dokumentieren**
   - Voraussetzungen: keine.
   - Beschreibung: Neuen Eintrag unter „Bekannte Fehlerbilder" in `docs/help/stabilitaet/os-interface-tests.md` (Symptom, Ursache, Fix, Verweise Issue #113 / Run 45334831871 / Issue #118).

4. **Lokale Verifikation**
   - Voraussetzungen: Schritte 1–3 umgesetzt; Chromium via `InstallPlaywright`-Target installiert.
   - Beschreibung: `dotnet test --project src/Schnittstellenzentrale.Tests/Schnittstellenzentrale.Tests.csproj -- --filter "FullyQualifiedName~ODataImportTests"`, danach komplette OS-Lane mit `CI=true` (`--filter "Category=OsInterface"`) und reguläre Lane (`--filter "Category!=OsInterface"`); `site/screenshots/*.png`-Nebeneffekte zurücksetzen.

5. **Abnahme**
   - Voraussetzungen: Schritt 4 grün.
   - Beschreibung: Commit mit `Closes #113` pushen, PR gegen `staging` erstellen, PR-Checks per `gh pr checks --watch --fail-fast` überwachen; mindestens einen sauberen `os-interface tests`-Lauf ohne Fehlschlag dieses Tests abwarten bzw. Analyzer-Befund unterhalb der Quarantäne-Schwelle verifizieren.

## Tests

### Neue Tests

Keine neuen Testmethoden — der Nachweis erfolgt über die gehärteten Facts selbst in der OS-Lane.

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `ODataImportTests.ImportOData_RecognizesODataType_AndImportsEndpoints` | Härtung der Selektoren und Klicks (Hauptartefakt) |
| `ODataImportTests.ImportOData_CrudOperation_PersistsChange` | Mithärtung analog Issue-#112-Konvention (identische Muster) |

### E2E-Tests (primärer Funktionsnachweis)

Keine neuen E2E-Szenarien erforderlich: Die Anforderung ändert keinen Benutzerfluss und keinen Produktcode — sie härtet die vorhandenen Playwright-Facts, die selbst die E2E-Abdeckung des OData-Import-Flusses darstellen. Der Happy Path „Anwendung mit OData-URL anlegen → Import-Dialog → Übernehmen → importierte Endpunkte im Baum" bleibt durch `ImportOData_RecognizesODataType_AndImportsEndpoints` abgedeckt; `ImportOData_CrudOperation_PersistsChange` deckt Auswahl- und Reload-Persistenz. Zusätzliche geometrische Assertions (BoundingBox) sind nicht gefordert, da kein neuer Dialog entsteht — der bestehende `SzDialog` bleibt unverändert.

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `ODataImportTests` (beide Facts) | Selektor- und Klick-Härtung wie oben beschrieben |

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path: gehärtete Facts lokal grün | `dotnet test -- --filter "FullyQualifiedName~ODataImportTests"` | Repo auf Task-Branch; DB wird pro Fact über `TestDatabaseSeeder.ResetAsync` gewiped (keine Alt-Daten); `PlaywrightExpand` vorhanden | Beide Facts ausführen: App anlegen → `.sz-form-hint`/Dialog-Assertions über gebundene Locators → verifizierte Expands via `ExpandWithRetryAsync` → Endpunkt-Assertions | Beide Facts `Passed`, kein Strict-Mode-Verstoß, keine `.First`-Kaschierung | Gezielter Testlauf (TRX) |
| 2 | CI-Lane ohne Fehlschlag | PR gegen `staging` triggert `os-interface tests`-Job | Frischer CI-Runner; TRX-Historie enthält den alten Befund aus Run 45334831871 | PR-Checks per `--watch --fail-fast` überwachen; `os-interface tests`-Job-Ergebnis und Analyzer-Report prüfen | Test fehlt nicht in den Quarantäne-/Beobachtungs-Listen des aktuellen Laufs; Job best-effort grün | `gh pr checks`, Analyzer-Output im Job-Log |
| 3 | Strict-Mode-Guard statt `.First`-Kaschierung | Künftiger Mehrfachtreffer (z. B. Fremd-Endpunkt gleichen Namens in expandierter App) | — | Test führt Locator ohne `.First` aus | Sofort-Fehlschlag mit `strict mode violation` statt stillem Klick aufs falsche Element — der Fehler wird sichtbar statt maskiert | Code-Review der gehärteten Locators (kein `.First` mehr in `ODataImportTests`) |

## Offene Punkte

Keine.

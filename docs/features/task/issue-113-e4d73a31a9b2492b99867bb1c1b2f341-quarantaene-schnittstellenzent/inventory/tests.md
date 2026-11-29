# Tests — Bestandsaufnahme (Issue #113)

## Test-Ausgangszustand vor der Umsetzung

- Zeitpunkt (mit Zeitzone): 2026-11-29 18:43–18:46 +0100 (CET)
- Branch und Commit-ID: `task/issue-113-e4d73a31a9b2492b99867bb1c1b2f341-quarantaene-schnittstellenzent` @ `2a1c8c26c659b04ab019caa3e1375431070a1106` („Backmerge from main to staging (#121)")
- Uncommittete Änderungen im getesteten Stand: nur das untracked Feature-Verzeichnis `docs/features/task/issue-113-*/` (requirement.md, todo.md). Während des OS-Lane-Laufs regenerierte `SiteScreenshotTests` die Binärdateien unter `site/screenshots/*.png` (Test-Nebeneffekt, kein Code-Eingriff); die vier Dateien wurden nach dem Lauf per `git checkout` auf HEAD zurückgesetzt, um den Arbeitsstand sauber zu halten. `playwright-traces/` (Trace-ZIPs pro Test) ist gitignored.
- Testumgebung und Runtime-/SDK-Versionen: Windows (Git Bash), .NET SDK 11.0.100 (`global.json`: `test.runner = Microsoft.Testing.Platform`), Runtimes 8.0.34/9.0.23/10.0.15/11.0.0; Ziel `net11.0`; Playwright-Chromium via `InstallPlaywright`-MSBuild-Target, `CI=true` gesetzt → `TestPaths.IsHeadless() == true` (headless).
- Ermittelte Testsuiten und Quellen der Testbefehle: `CLAUDE.md` und `docs/help/stabilitaet/os-interface-tests.md` definieren zwei Lanes — reguläre blockierende Lane `--filter "Category!=OsInterface"` und best-effort-OS-Lane `--filter "Category=OsInterface"` (xunit.v3/MTP: Optionen hinter `--`). Zusätzlich gezielter Lauf `FullyQualifiedName~ODataImportTests` für die betroffene Klasse.

### Testläufe

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|--------------------|-----------|-------------|----------------|--------------|----------|
| Reguläre Lane (Baseline) | `dotnet test --project src/Schnittstellenzentrale.Tests/Schnittstellenzentrale.Tests.csproj --results-directory <inv>/test-results -- --filter "Category!=OsInterface" --report-trx --report-trx-filename regular-lane-baseline.trx` | Repo-Root | 0 | 641 | 0 | 0 | [Log](test-results/regular-lane-baseline.log) · [TRX](test-results/regular-lane-baseline.trx) |
| OS-Lane gezielt (`ODataImportTests`) | `CI=true dotnet test --project src/Schnittstellenzentrale.Tests/Schnittstellenzentrale.Tests.csproj --results-directory <inv>/test-results -- --filter "FullyQualifiedName~ODataImportTests" --report-trx --report-trx-filename os-lane-odataimport-baseline.trx` | Repo-Root | 0 | 2 | 0 | 0 | [Log](test-results/os-lane-odataimport-baseline.log) · [TRX](test-results/os-lane-odataimport-baseline.trx) |
| OS-Lane komplett | `CI=true dotnet test --project src/Schnittstellenzentrale.Tests/Schnittstellenzentrale.Tests.csproj --results-directory <inv>/test-results -- --filter "Category=OsInterface" --report-trx --report-trx-filename os-lane-full-baseline.trx` | Repo-Root | 0 | 94 | 0 | 0 | [Log](test-results/os-lane-full-baseline.log) · [TRX](test-results/os-lane-full-baseline.trx) |

`<inv>` = `docs/features/task/issue-113-e4d73a31a9b2492b99867bb1c1b2f341-quarantaene-schnittstellenzent/inventory`.

Beide Facts von `ODataImportTests` sind im Voll-Lauf enthalten und grün (TRX: `ImportOData_RecognizesODataType_AndImportsEndpoints` Passed, 1,5 s; `ImportOData_CrudOperation_PersistsChange` Passed, 2,3 s).

### Nachgewiesene bestehende Testfehler

Keine. Alle drei Baseline-Läufe endeten mit Exit-Code 0 und null Fehlschlägen; die TRX-`<Counters>` zeigen `total=641 executed=641 passed=641 failed=0` bzw. `total=94 executed=94 passed=94 failed=0`. Der ursprüngliche Strict-Mode-Fehlschlag (CI-Run 45334831871) trat lokal nicht auf — er ist ein dokumentierter CI-Befund mit Daten-/Timing-Abhängigkeit, kein aktuell reproduzierbarer Fehler.

### Testlücken und Ausführungsprobleme

- Keine übersprungenen, abgebrochenen oder nicht ausführbaren Tests in den Baseline-Läufen (Übersprungen: 0 in allen TRX).
- Nebenbefund ohne Fehlschlag: `TempDirectoryCleanupTests` loggte erwartete Lock-Fehlermeldungen auf `Console.Error` (best-effort-Löschung mit Retry/Backoff — beabsichtigtes Verhalten, Tests grün).
- Nebenbefund ohne Fehlschlag: `SiteScreenshotTests` schreibt `site/screenshots/*.png` neu (siehe „Uncommittete Änderungen" oben).

## Testklassen

### `ODataImportTests`
Datei: `src/Schnittstellenzentrale.Tests/Playwright/ODataImportTests.cs` — `[Collection("Playwright")]`, `[OsInterface]`, Basisklasse `PlaywrightTestBase`. **Hauptartefakt der Anforderung.**

- `ImportOData_RecognizesODataType_AndImportsEndpoints` (Z. 19) — Quarantäne-Kandidat aus Issue #113 (Analyzer-Befund: 1 Fehlschlag in 5 Ausführungen = 20 %, Run 45334831871). Ablauf: Anwendung „OData-Test-Anwendung" mit OData-Schnittstellen-URL (`{BaseUrl}/odatav4/$metadata`) anlegen → `.sz-form-hint` „OData" sichtbar (Z. 31, bereits gehärtet) → Speichern → Anwendung im Baum → `.First`-Klick auf `.sz-tree-item-btn` (Z. 37) → Button „OData-Import" → Assertion `GetByText("OData-Import-Vorschau")` (Z. 43, unscharf) → Assertion `GetByText("GET Applications")` (Z. 45, unscharf) → „Übernehmen" → doppelter `appChevron.ClickAsync()`-Blindklick (Z. 52–53) → `groupChevron`-Blindklick (Z. 58) → Assertion `.sz-tree-item-btn` „GET Applications" sichtbar (Z. 60).
- `ImportOData_CrudOperation_PersistsChange` (Z. 65) — Schwestertest ohne eigenen Analyzer-Befund, identische Muster: `.First`-Klicks (Z. 79, 96), doppelter `appChevron`-Blindklick (Z. 86–87), `groupChevron`-Blindklick (Z. 92), nach `Page.GotoAsync` erneute Blindklicks `restoredChevron` (Z. 107) und `restoredGroupChevron` (Z. 112). Laut Anforderung analog zu Issue #112 mitzuhärten (kein `[Flaky]`).

### `ODataEndpointExecutionTests` (Referenzmuster)
Datei: `src/Schnittstellenzentrale.Tests/Playwright/ODataEndpointExecutionTests.cs` — `[Collection("PlaywrightODataEndpoint")]`, `[OsInterface]`, Server `PlaywrightODataEndpointServer` (Port 5103, `ICredentialService`-Mock). Verwendet `PlaywrightExpand.ExpandWithRetryAsync` bereits an Z. 65, 85, 104, 161, 172 — inkl. Kommentar (Z. 55–60), warum `waitTarget` das importierte Kindelement bzw. der Chevron-Down-Indikator ist (Zuklappen+Aufklappen löst `ReloadApplicationDataAsync` aus; `ISignalRNotificationService` ist im Testserver ein No-Op-Proxy). Enthält selbst noch `GetByText("OData-Import-Vorschau")` (Z. 52, 144) und `.First`-Zugriffe — außerhalb des Scope dieser Anforderung.

### `TreeCollapseTests` (Referenzmuster)
Datei: `src/Schnittstellenzentrale.Tests/Playwright/TreeCollapseTests.cs` — `[Collection("Playwright")]`, `[OsInterface]`. Private Helfer `ExpandSystemGroupAsync` (Z. 116) und `ExpandSystemApplicationAsync` (Z. 128) kapseln `PlaywrightExpand.ExpandWithRetryAsync`; `EndpointGroupInitiallyCollapsed` (Z. 198) ist der einzige `[Flaky]`-markierte Test der Assembly (Issue #112). Geschwistertests wurden ohne Befund mitgehärtet — die Konvention, der Issue #113 folgt.

### Meta-Tests (reguläre Lane)
- `FlakyConventionTests` (`src/Schnittstellenzentrale.Tests/Infrastructure/Testing/FlakyConventionTests.cs`) — erzwingt `Flaky` nur mit `OsInterface`; Assembly-Scan, im Baseline-Lauf grün.
- `TraitParityTests` (`src/Schnittstellenzentrale.Tests/Infrastructure/Testing/TraitParityTests.cs`) — jede Klasse mit `Playwright` im `FullName` muss `Category=OsInterface` tragen; im Baseline-Lauf grün.

## Hilfsmethoden und Test-Infrastruktur

### `PlaywrightExpand`
Datei: `src/Schnittstellenzentrale.Tests/Playwright/Infrastructure/PlaywrightExpand.cs`
- `ExpandWithRetryAsync(ILocator waitTarget, ILocator clickTarget)` — bis zu 3 Klickversuche; vor jedem Klick `waitTarget.WaitForAsync` mit 5-s-Timeout (Toggle-Semantik-sicher), danach finales `WaitForAsync` mit Default-Timeout. Ersetzt die früheren blinden Chevron-Doppelklicks; deckt SignalR-Reconnect-Klickverlust und das „Zuklappen+Aufklappen löst `ReloadApplicationDataAsync` aus"-Nachlade-Szenario ab (Kommentar Z. 14–28). **Wiederverwendung gefordert** — nicht neu implementieren.

### `PlaywrightTestBase`
Datei: `src/Schnittstellenzentrale.Tests/Playwright/Infrastructure/PlaywrightTestBase.cs`
- `InitializeAsync` — ruft zuerst `TestDatabaseSeeder.ResetAsync` (DB-Reset pro Fact, Issue #118), dann Playwright/Chromium, Browser-Kontext (`de-DE`), Tracing, `Page`.
- `ApplyDefaultTimeouts` — `SetDefaultTimeout(30 s)`, `SetDefaultNavigationTimeout(60 s)`.
- `DisposeAsync`/`StopTraceWithBudgetAsync` — best-effort-Dispose, Trace-Stop mit 30-s-Budget, Trace-ZIPs unter `playwright-traces/` im Repo-Root (UTC-Zeitstempel-Suffix).
- `CreateAdditionalContextAsync`, `StopTraceBestEffortAsync` — für Mehr-Kontext-Tests (z. B. SignalRSyncTests).

### `TestDatabaseSeeder`
Datei: `src/Schnittstellenzentrale.Tests/Playwright/Infrastructure/TestDatabaseSeeder.cs`
- `ResetAsync` — `EnsureCreatedAsync` + `ClearAllDataAsync` + `SystemEntryInitializer.InitializeAsync` + `SeedSystemEndpointsAsync` (legt `POST /authenticate` unter der Systemanwendung an).
- `ClearAllDataAsync` — deterministischer `DELETE FROM`-Wipe über alle EF-Modell-Tabellen (`db.Model.GetEntityTypes()`), `PRAGMA foreign_keys` auf explizit geöffneter, transaktionsloser Verbindung um 0/1 geschaltet. Behebt die Issue-#118-Root-Cause (`EnsureDeletedAsync` No-op auf `Mode=Memory;Cache=Shared`).
- `SeedShowcaseDataAsync` — Demo-Daten nur für `SiteScreenshotTests`.

### `PlaywrightServer` / Collections
Datei: `src/Schnittstellenzentrale.Tests/Playwright/Infrastructure/PlaywrightServer.cs`
- `InitializeAsync` — Phasen Anchor-DB (benannte `Mode=Memory;Cache=Shared`-SQLite mit offener Anchor-Connection), `BuildWebApplicationAsync` (Environment `Playwright`, `TestAuthHandler`, `IHostedService` entfernt, `ISignalRNotificationService` → `SignalRNotificationProxy`, `ICurrentUserService`-Mock `TEST\testuser`, `ISwaggerImportService`-Mock, HttpClient-Factory → In-Process-Handler der `PlaywrightApiFactory`), `StartAsync` auf fester `BindUrl`, `WaitForServerReadyAsync` (500-ms-Poll, 60-s-Deadline, jede HTTP-Antwort = ready), `OnAfterStartAsync`, Swagger-Warmup.
- `BindUrl` — `http://127.0.0.1:5099`; Unterklassen staffeln die Ports (u. a. `PlaywrightODataEndpointServer` 5103, `PlaywrightImpressumServer`/`PlaywrightImpressumLanguageServer`/`PlaywrightSignalRServer`/`PlaywrightImpressumFallbackServer` 5100–5104).
- `PlaywrightCollection` — `ICollectionFixture<PlaywrightServer>` für `[Collection("Playwright")]`; serialisiert die Klassen der Collection. Weitere Collections: `PlaywrightODataEndpoint`, `PlaywrightImpressum`, `PlaywrightImpressumLanguage`, `PlaywrightImpressumFallback`, `PlaywrightSignalR`.

### Trait-Attribute
- `OsInterfaceAttribute` / `OsInterfaceFactAttribute` / `OsInterfaceTheoryAttribute` (`src/Schnittstellenzentrale.Tests/Infrastructure/Testing/`) — liefern `("Category", "OsInterface")` über `ITraitAttribute.GetTraits()` (xunit.v3).
- `FlakyAttribute` — liefert `("Category", "Flaky")`; nur mit `OsInterface` erlaubt.
- `TestCategories` — Konstanten `OsInterface`, `Flaky`.
- `TestPaths` — `IsHeadless()` (nur bei `CI=true` headless), `FindRepoRoot()` (ankert `playwright-traces/` am Repo-Root via `Schnittstellenzentrale.slnx`).

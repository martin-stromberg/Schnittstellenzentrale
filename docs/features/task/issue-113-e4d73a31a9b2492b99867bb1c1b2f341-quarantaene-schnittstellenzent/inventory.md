# Bestandsaufnahme: Quarantäne-Härtung `ODataImportTests` (Issue #113)

Analysiert wurden die Playwright-Testklasse `ODataImportTests`, ihre Test-Infrastruktur (`PlaywrightTestBase`, `PlaywrightServer`, `TestDatabaseSeeder`, `PlaywrightExpand`) sowie die vom Test berührten UI-Komponenten (`ApplicationEditor`, `ApplicationContentView`, `ODataImportDialog`/`ImportDialog`/`SzDialog`, `ApplicationGroupTree`/`CollapsibleSection`) — bezogen auf die Anforderung, die restlichen unscharfen Selektoren und Klick-Lücken zu härten und das Fehlerbild in `docs/help/stabilitaet/os-interface-tests.md` zu dokumentieren.

## Zusammenfassung

- **Primär-Fix bereits ausgeliefert:** Zeile 31 von `ODataImportTests.cs` verwendet den klassengebundenen `Locator(".sz-form-hint", HasText "OData")`. Commit `9ae3a54` ist verifiziert Vorfahre des Branch sowie von `staging` und `main` (`git branch --contains`); der im Issue genannte Remote-Fix-Branch existiert nicht, die Änderung kam über eine andere Linie herein.
- **Restscope bestätigt — noch unscharf:** `GetByText("OData-Import-Vorschau")` (Z. 43) und `GetByText("GET Applications")` (Z. 45) sind seitenweite Substring-Selektoren; die Doppelklicks `appChevron.ClickAsync()` (Z. 52–53, 86–87) und die Blindklicks `groupChevron`/`restoredChevron`/`restoredGroupChevron` (Z. 58, 92, 107, 112) klicken ohne Ergebnisverifikation; `.First`-Zugriffe (Z. 37, 79, 96) kaschieren mögliche Mehrfachtreffer.
- **Referenzmuster vorhanden:** `PlaywrightExpand.ExpandWithRetryAsync(waitTarget, clickTarget)` (`Playwright/Infrastructure/PlaywrightExpand.cs`) ist etabliert und wird in `ODataEndpointExecutionTests` (5×) und `TreeCollapseTests` (über `ExpandSystemGroupAsync`/`ExpandSystemApplicationAsync`) verwendet. Als `waitTarget` stehen `.sz-icon-chevron-down` im Chevron bzw. importierte Kindelemente im eigenen `.sz-tree-row`-Subbaum bereit; für den Dialog-Titel existiert `.sz-dialog__title`, für die Vorschau `.import-section`/`.import-section__item`.
- **DB-Isolation gelöst:** `TestDatabaseSeeder.ResetAsync` (deterministischer `DELETE FROM`-Wipe, Issue #118) läuft pro Fact in `PlaywrightTestBase.InitializeAsync` — die ursprüngliche Alt-Daten-Akkumulation ist beseitigt; verbleibende Mehrfachtreffer-Gefahr besteht nur noch innerhalb einer Seite (Fremd-Endpunkte gleichen Namens in anderen expandierten Apps).
- **Dokumentationslücke bestätigt:** `docs/help/stabilitaet/os-interface-tests.md` hat einen Abschnitt „Bekannte Fehlerbilder" mit dem Issue-#118-Eintrag; das Issue-#113-Fehlerbild (seitenweiter Substring-Selektor → Strict-Mode-Verstoß) fehlt noch.
- **Kein `[Flaky]` nötig:** `FlakyConventionTests`/`TraitParityTests` laufen in der regulären Lane grün; `TreeCollapseTests.EndpointGroupInitiallyCollapsed` ist der einzige `Flaky`-markierte Test.

Test-Ausgangszustand: **Alle Suiten grün** — reguläre Lane 641/641, OS-Lane komplett 94/94, gezielter Lauf `ODataImportTests` 2/2 (inkl. des Quarantäne-Kandidaten). Keine bekannten Fehlschläge, keine Testlücken. Nachweis und Details: [inventory/tests.md](inventory/tests.md).

## Details

- [Selektoren und DOM-Struktur](inventory/selectors.md) — Locator-Inventar von `ODataImportTests` mit Härtungsstatus je Zeile plus DOM-Struktur der beteiligten Komponenten (`.sz-dialog__title`, `.import-section`, `.sz-tree-row`/`.sz-tree-chevron-btn`/`.sz-tree-item-btn`/`.sz-tree-item-label`, `.sz-form-hint`-Verschachtelung).
- [Tests](inventory/tests.md) — Test-Ausgangszustand (3 Läufe, TRX-Nachweise), Testklassen-Übersicht, Hilfsmethoden und Test-Infrastruktur.
- [Datenmodell](inventory/models.md) — `Application` (inkl. `DetectInterfaceType`), `ImportDiff`, `Endpoint`-Referenz.
- [Enums](inventory/enums.md) — `InterfaceType`, Trait-Kategorien.

# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan vollständig

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| (1) Test läuft deterministisch grün — alle Locators resolven eindeutig, kein Strict-Mode-Verstoß durch seitenweite Substring-Selektoren | Umsetzungsreihenfolge Schritte 1–2: `GetByText("OData-Import-Vorschau")` → `.sz-dialog__title` (HasText), `GetByText("GET Applications")` → `.sz-dialog .import-section__item` (HasText); `.First`-Zugriffe (Z. 37, 79, 96) entfernt/gescoped; alle Blindklicks (Z. 52–53, 58, 86–87, 92, 107, 112) durch `PlaywrightExpand.ExpandWithRetryAsync` ersetzt; Gruppen-/Endpunkt-Lookups auf `appScope` (`.sz-tree-row`-Wrapper via `xpath=..`) eingeschränkt — konkret in `Designentscheidungen` und `Programmabläufe` beschrieben | Akzeptanzszenario 1 (gezielter Lauf `FullyQualifiedName~ODataImportTests`, TRX-Nachweis) + Umsetzungsreihenfolge Schritt 4 (komplette OS-Lane mit `CI=true`) | Abgedeckt |
| (2) Analyzer-Befund fällt nach dem Merge unter die Quarantäne-Schwelle (mindestens ein sauberer `os-interface tests`-Lauf) | Umsetzungsreihenfolge Schritt 5 (`gh pr checks --watch --fail-fast`, `os-interface tests`-Lauf ohne Fehlschlag abwarten, Analyzer-Befund verifizieren) | Akzeptanzszenario 2 (`gh pr checks`, Analyzer-Output im Job-Log) | Abgedeckt |
| (3) Fehlerbild mit Issue-Verweis in `docs/help/stabilitaet/os-interface-tests.md` dokumentiert | Umsetzungsreihenfolge Schritt 3 + Abschnitt „Änderungen an bestehenden Klassen": neuer Eintrag unter „Bekannte Fehlerbilder" mit Symptom (Strict-Mode-Verstoß, `GetByText("OData")` → 2 Elemente), Ursache (seitenweiter Substring-Selektor + damals akkumulierende Testdaten), Fix (`.sz-form-hint`-Locator + Kontextbindung), Verweise auf Issue #113, Run 45334831871 und Issue #118 | Doku-Änderung wird in Schritt 4 (beide Lanes) mit verifiziert; Inhalt konkret spezifiziert | Abgedeckt |
| (4) Issue #113 wird geschlossen | Umsetzungsreihenfolge Schritt 5: Commit mit `Closes #113`, PR gegen `staging` (Staging-Workflow: Schließung erst bei Promotion nach main — im Plan korrekt so adressiert) | Akzeptanzszenario 2 (PR-Checks) | Abgedeckt |
| Primär-Fix (`.sz-form-hint`, Z. 31, Commit `9ae3a54`) nur absichern, nicht erneut ändern | Übersicht + Programmablauf Fact 1 Schritt 3 („unverändert — bereits gehärtet") | Akzeptanzszenario 1 (`.sz-form-hint`-Assertion bleibt Teil des Happy Path) | Abgedeckt |
| Schwestertest `ImportOData_CrudOperation_PersistsChange` mithärten (Issue-#112-Konvention, kein `[Flaky]`) | Umsetzungsreihenfolge Schritt 2, eigener Programmablauf-Abschnitt, Scope-Ausschluss 4 | Akzeptanzszenario 1 (beide Facts) + OS-Lane | Abgedeckt |
| `PlaywrightExpand.ExpandWithRetryAsync` wiederverwenden, nicht neu implementieren | „Neue Klassen: Keine", Scope-Klärung „Umgang mit fehlenden Objekten", Designentscheidungen | — (Voraussetzung in Schritten 1–2 benannt) | Abgedeckt |
| Keine Produktcode-Änderung, keine `[Flaky]`-Markierung, keine Analyzer-/CI-Änderung, keine flächendeckende Härtung anderer Testklassen, keine zusätzliche Testdaten-Isolation | Scope-Ausschlüsse 1–5 — jeweils mit Begründung und Status `bestätigt` | Reguläre Lane (Schritt 4) hält `FlakyConventionTests`/`TraitParityTests` grün | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

— (Status `Plan vollständig`)

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| OData-Import-Fluss: Anwendung mit OData-URL anlegen → `.sz-form-hint`-Assertion → Import-Dialog mit Vorschau → Übernehmen → importierte Endpunkte im Anwendungsbaum | `ODataImportTests.ImportOData_RecognizesODataType_AndImportsEndpoints` (gehärteter Playwright-Fact gegen echte Kestrel-Bindung, Port 5099) | Abgedeckt — die Anforderung ändert keinen Benutzerfluss; der Fact selbst ist die E2E-Abdeckung (im Plan begründet) |
| CRUD-/Reload-Persistenz: Endpunkt auswählen, `Page.GotoAsync`, Expand-Zustände nach Reload wiederherstellen | `ODataImportTests.ImportOData_CrudOperation_PersistsChange` (gehärteter Fact) | Abgedeckt |
| Geometrische Assertions (BoundingBox) für Dialoge | — | Nicht erforderlich mit Begründung: kein neuer Dialog, `SzDialog` bleibt unverändert (im Abschnitt „E2E-Tests" begründet) |

## Fehlende oder unvollständige Planbestandteile

— (Status `Plan vollständig`)

## Hinweise

- `FlakyConventionTests` und `TraitParityTests` sind im Plan nicht namentlich genannt, aber über den regulären-Lane-Lauf in Umsetzungsreihenfolge Schritt 4 implizit abgedeckt (da keine Attributänderungen geplant sind, bleiben sie unverändert grün). Bei der Umsetzung kann der Schritt ohne Planänderung so ausgeführt werden.
- `ODataEndpointExecutionTests` enthält identische unscharfe Muster (`GetByText("OData-Import-Vorschau")`, `.First`-Zugriffe) und bleibt bewusst unverändert (Scope-Ausschluss 4, bestätigt). Das Restrisiko ist im Plan unter „Seiteneffekte und Risiken" benannt; bei einem CI-Befund wäre ein Folge-Issue sinnvoll.
- Akzeptanzszenario 3 („Strict-Mode-Guard statt `.First`-Kaschierung") hat als Nachweis „Code-Review" — angemessen, da das Szenario künftiges Fehlverhalten beschreibt und keinen jetzt ausführbaren Test erfordert.

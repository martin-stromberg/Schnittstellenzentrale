# Selektoren und DOM-Struktur — Bestandsaufnahme (Issue #113)

Inventar der in `ODataImportTests` verwendeten Locators, der dahinterliegenden DOM-Struktur und des Härtungsstands. Statuswerte: **gehärtet** (eindeutig/kontextgebunden), **unscharf** (seitenweiter Substring-Selektor oder Blindklick — Restscope des Issues).

## Selektor-Inventar in `ODataImportTests.cs`

### Fact `ImportOData_RecognizesODataType_AndImportsEndpoints` (Z. 19–61)

| Zeile | Locator | Zweck | Status |
|-------|---------|-------|--------|
| 23 | `.sz-topbar-tab` (HasText „Workspaces") | Tab-Navigation | kontextgebunden (eigene Klasse) |
| 25 | `GetByRole(Button, Name "+ Neue Anwendung")` | Anlage-Dialog öffnen | rollengebunden |
| 27–29 | `GetByLabel("Name" / "Basis-URL" / "Schnittstellen-URL")` | Formularfelder | labelgebunden |
| 31 | `Locator(".sz-form-hint", HasText "OData")` | Typ-Erkennungshinweis | **gehärtet** — Primär-Fix aus Commit `9ae3a54` (war zuvor `GetByText("OData")`, Strict-Mode-Verstoß in Run 45334831871) |
| 35 | `.sz-tree-item-btn` (HasText „OData-Test-Anwendung") | Assertion: App im Baum | klassengebunden, HasText filtert — Mehrfachtreffer nur bei identischen App-Namen möglich |
| 37 | `.sz-tree-item-btn` (HasText „OData-Test-Anwendung") `.First` | Klick: App selektieren+expandieren | **unscharf** — `.First` kaschiert evtl. Mehrfachtreffer; DB-Reset pro Fact (Issue #118) macht Duplikate unwahrscheinlich |
| 39/41 | `GetByRole(Button, Name "OData-Import")` | Import-Dialog öffnen | rollengebunden |
| 43 | `GetByText("OData-Import-Vorschau")` | Assertion: Dialogtitel | **unscharf** — seitenweiter Substring-Selektor; Ziel ist `.sz-dialog__title` im `SzDialog` |
| 45 | `GetByText("GET Applications")` | Assertion: Vorschau-Eintrag | **unscharf** — seitenweiter Substring-Selektor; trifft `.import-section__item span` im `ImportDialog`, könnte aber auch Baum-Einträge o. ä. treffen |
| 49–51 | `.sz-tree-row` gefiltert über `.sz-tree-item-btn` „OData-Test-Anwendung" → `.sz-tree-chevron-btn` | App-Chevron | kontextgebunden |
| 52–53 | `appChevron.ClickAsync()` **zweimal** | Zuklappen+Aufklappen → `ReloadApplicationDataAsync` (Nachladen der importierten Endpunkte) | **unscharf** — Blindklick-Doppelpack; Referenz: `PlaywrightExpand.ExpandWithRetryAsync(waitTarget, appChevron)` (Referenzmuster in `ODataEndpointExecutionTests` Z. 65) |
| 55–58 | `.sz-tree-row` gefiltert über `.sz-tree-item-label` „Applications" → `.sz-tree-chevron-btn`; ein `ClickAsync()` | Endpunktgruppe „Applications" aufklappen | **unscharf** — Blindklick ohne Ergebnisverifikation; `.sz-tree-item-label` „Applications" kann bei mehreren expandierten Apps mehrfach matchen |
| 60 | `.sz-tree-item-btn` (HasText „GET Applications") | Assertion: Endpunkt im Baum | klassengebunden |

### Fact `ImportOData_CrudOperation_PersistsChange` (Z. 65–115)

| Zeile | Locator | Zweck | Status |
|-------|---------|-------|--------|
| 79 | `.sz-tree-item-btn` „OData-CRUD-Anwendung" `.First` | Klick: App selektieren+expandieren | **unscharf** (`.First`) |
| 83–87 | `appChevron` (row-gefiltert) + Doppelklick | Reload-Workaround | **unscharf** — gleiches Muster wie Z. 52–53 |
| 89–92 | `groupChevron` (`.sz-tree-item-label` „Applications") + Klick | Gruppe aufklappen | **unscharf** |
| 94 | `.sz-tree-item-btn` „GET Applications" | Assertion | klassengebunden |
| 96 | `.sz-tree-item-btn` „GET Applications" `.First` | Endpunkt auswählen | **unscharf** (`.First`) — Seitenweit; Fremd-„GET Applications" anderer expandierter Apps würde matchen |
| 104–107 | `restoredChevron` + Klick (nach `Page.GotoAsync` Z. 100) | App nach Reload erneut aufklappen | **unscharf** — Blindklick |
| 109–112 | `restoredGroupChevron` + Klick | Gruppe erneut aufklappen | **unscharf** — Blindklick |
| 114 | `.sz-tree-item-btn` „GET Applications" | Abschluss-Assertion | klassengebunden |

Hinweis: Zeile 37/79/96 nutzen `.First` auf Locators, die über `HasText` auf den methodeneindeutigen Anwendungsnamen bzw. den Endpunktnamen filtern — Mehrfachtreffer sind nach dem DB-Reset pro Fact nur noch durch Fremd-Endpunkte gleichen Namens (z. B. „GET Applications" in anderen expandierten Apps) denkbar.

## DOM-Struktur der beteiligten Komponenten

### `SzDialog` — `src/Schnittstellenzentrale/Components/Shared/SzDialog.razor`
- `.sz-overlay` > `.sz-dialog` (`--sm`-Variante möglich) > `.sz-dialog__header` > `.sz-dialog__title` (Z. 6 — hier steht der Titel „OData-Import-Vorschau"), `.sz-dialog__body`, `.sz-dialog__footer`.
- Schließen-Button: `.sz-btn-icon` (Z. 9).

### `ImportDialog` — `src/Schnittstellenzentrale/Components/Shared/ImportDialog.razor`
- Wird von `ODataImportDialog` (Titel `L["ODataImportDialog_Title"]`, DE: „OData-Import-Vorschau", `SharedResources.de.resx` Z. 846) und `SwaggerImportDialog` wiederverwendet — **der Titel ist nicht OData-spezifisch im DOM**, Kontextbindung muss über `.sz-dialog`/`.sz-dialog__title` oder den Vorschau-Container erfolgen.
- Pro Diff-Sektion: `.import-section` > `.import-section__title` (`--new`/`--changed`/`--removed`) + `.import-section__item` (`<label>` mit Checkbox und `<span>@ep.Method @ep.RelativePath — @ep.Name</span>`, Z. 16–21). Ein Vorschau-Eintrag rendert also z. B. „GET /Applications — GET Applications".
- Footer-Buttons: `.sz-btn sz-btn-primary` „Übernehmen" (`ImportDialog_ApplyButton`), `.sz-btn sz-btn-outline` Abbrechen.
- Achtung: Die `import-*`-Klassen sind ältere Nicht-`sz-*`-Klassen — sie existieren aber stabil im Markup und sind für kontextgebundene Locators (`.import-section`, `.import-section__item`) nutzbar.

### `ApplicationEditor` — `src/Schnittstellenzentrale/Components/Shared/ApplicationEditor.razor`
- `.sz-form-hint` (Z. 54) erscheint nur bei nicht-leerer `InterfaceUrl` und enthält einen **verschachtelten** `<span>` mit dem lokalisierten Hint — für OData `L["ApplicationEditor_Hint_OData"]` = „OData" (de.resx Z. 164). Die Verschachtelung (äußerer `.sz-form-hint`-Span + innerer Text-Span) war laut Commit-Message von `9ae3a54` Mitursache des Strict-Mode-Verstoßes von `GetByText("OData")`.
- `OnInterfaceUrlChanged` (Z. 128) setzt `InterfaceType` via `Application.DetectInterfaceType` bei jeder Eingabe.

### `ApplicationGroupTree` / `CollapsibleSection` — Baum-Markup
- `ApplicationGroupTree.razor`: `.application-group-tree` > `.sz-tree-body`; Sammlungen und „Nicht zugeordnet" als `CollapsibleSection`.
- `CollapsibleSection.razor`: `.collapsible-section` > `.sz-tree-row` mit `.sz-tree-chevron-btn` (Icon `.sz-icon-chevron-down` = expanded / `.sz-icon-chevron-right` = collapsed, Z. 8) und `.sz-tree-node-text` (Titel-Span, Z. 14); Kinder unter `.sz-tree-children`.
- Anwendungs-Zeile (`RenderApplication`, Z. 496–511): `.sz-tree-row` mit `.sz-tree-chevron-btn` (`ToggleApplicationExpanded`) + `.sz-tree-item-btn` mit `title="@app.Name"` (`SelectAndExpandApplication` = Toggle + Selektion) + `ApplicationContextMenu`; Kinderblock `.sz-tree-children` nur bei expandierter App.
- Endpunktgruppen-Zeile (`RenderEndpointGroup`, Z. 460–471): `.sz-tree-row` mit `.sz-tree-chevron-btn` (`ToggleEndpointGroupExpanded`) + `.sz-tree-item-label`-Span (`title="@group.Name"`, `RequestSelectEndpointGroup` = Toggle + Selektion) + `EndpointGroupContextMenu`.
- Endpunkt-Zeile (Z. 477–482, 528–533): `.sz-tree-row` mit `.sz-tree-indent`, `.sz-icon-lightning` und `.sz-tree-item-btn` `title="@endpoint.Name"`.
- Expand-Zustände: `_expandedGroupIds`/`_expandedApplicationIds`/`_expandedEndpointGroupIds` (HashSets); `ToggleApplicationExpanded` löst bei Expand `ReloadApplicationDataAsync` + SignalR-`SubscribeToApplication` aus (Z. 263–278). SignalR-`TreeChanged` → `LoadDataAsync` (Z. 135–139).
- Chevron-Expand-Indikator für `ExpandWithRetryAsync`: `.sz-icon-chevron-down` innerhalb `.sz-tree-chevron-btn` (Referenz `ODataEndpointExecutionTests` Z. 64: `appRow.Locator(".sz-tree-chevron-btn .sz-icon-chevron-down")`).

### `ApplicationContentView` — `src/Schnittstellenzentrale/Components/Shared/ApplicationContentView.razor`
- „OData-Import"-Button (Z. 34): nur bei `InterfaceType == OData && InterfaceUrl != null`; `OpenODataImportAsync` (Z. 149) ruft `ApplicationApiClient.ImportMetadataAsync` und rendert `ODataImportDialog` bei `_showODataImport && _odataDiff != null` (Z. 49–51).

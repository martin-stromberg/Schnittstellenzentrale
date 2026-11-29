# Datenmodell — Bestandsaufnahme (Issue #113)

Reine Test-/Dokumentationsanforderung — keine Modelländerung geplant. Die Modelle werden vom getesteten UI-Fluss (Anwendung anlegen, OData-Import) indirekt berührt.

## `Application`
Datei: `src/Schnittstellenzentrale.Core/Models/Application.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Id` | `int` | Eindeutiger Bezeichner |
| `Name` | `string` | Anwendungsname (im Test „OData-Test-Anwendung" / „OData-CRUD-Anwendung") |
| `IsSystem` | `bool` | Systemeintrag-Flag (Systemanwendung „Schnittstellenzentrale" wird pro Fact neu geseedet) |
| `Description` | `string` | Beschreibung |
| `BaseUrl` | `string` | Basis-URL (im Test `{BaseUrl}/odatav4`) |
| `InterfaceUrl` | `string?` | Schnittstellen-URL (im Test `{BaseUrl}/odatav4/$metadata`) |
| `InterfaceType` | `InterfaceType` | Erkannter Schnittstellentyp — steuert Hint und OData-Import-Button |
| `Owner` | `string?` | Eigentümer (Test-Mock: `TEST\testuser`) |
| `ApplicationGroupId` / `ApplicationGroup` | `int?` / `ApplicationGroup?` | Sammlungs-Zuordnung |
| `Subtitle` | `string?` | Untertitel |
| `IconData` | `byte[]?` | Icon-Daten |
| `RowVersion` | `byte[]` | Optimistic Concurrency |
| `Endpoints` / `Links` / `EndpointGroups` | `ICollection<…>` | Navigationen |

Methoden: `DetectInterfaceType(string? url)` (statisch, Z. 59) — `$metadata` → `OData`, `swagger`/`openapi` → `Rest`, sonst `Unknown`; wird von `ApplicationEditor.OnInterfaceUrlChanged` aufgerufen. `Clone()` (Z. 70) — flache Kopie.

## `ImportDiff`
Datei: `src/Schnittstellenzentrale.Core/Models/ImportDiff.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `NewEndpoints` | `IList<Endpoint>` | Neu erkannte Endpunkte (Sektion `.import-section__title--new` im `ImportDialog`) |
| `ChangedEndpoints` | `IList<Endpoint>` | Geänderte Endpunkte |
| `RemovedEndpoints` | `IList<Endpoint>` | Entfernte Endpunkte |
| `ErrorMessage` | `string?` | Import-Fehlermeldung (verhindert Dialog-Anzeige) |
| `BearerTokens` | `IDictionary<string,string>` | Bearer-Tokens pro Anwendungsname |

Methoden: `WithBearerTokens(...)` — Kopie mit neuen Tokens. Wird von `ApplicationContentView.OpenODataImportAsync` über `ApplicationApiClient.ImportMetadataAsync` befüllt und an `ODataImportDialog`/`ImportDialog` übergeben; `ApplyAsync` sendet die selektierte Teilmenge via `ApiClient.ApplyODataDiffAsync` (`ODataImportDialog.razor` Z. 13).

## `Endpoint` (soweit relevant)
Datei: `src/Schnittstellenzentrale.Core/Models/Endpoint.cs` — Felder `Name` (Baum-/Vorschau-Text, z. B. „GET Applications"), `Method`, `RelativePath`, `ApplicationId`, `EndpointGroupId`; die Vorschau rendert `@ep.Method @ep.RelativePath — @ep.Name` (`ImportDialog.razor` Z. 19).

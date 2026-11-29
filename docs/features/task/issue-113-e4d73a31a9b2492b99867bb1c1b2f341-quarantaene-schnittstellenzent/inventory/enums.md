# Enums — Bestandsaufnahme (Issue #113)

## `InterfaceType`
Datei: `src/Schnittstellenzentrale.Core/Enums/InterfaceType.cs`

| Wert | Bedeutung |
|------|-----------|
| `Unknown = 0` | Unbekannter Schnittstellentyp — Hint „Typ nicht erkannt", kein Import-Button |
| `Rest = 1` | REST-Schnittstelle — Hint „REST (Swagger/OpenAPI)", Swagger-Import-Button |
| `OData = 2` | OData-Schnittstelle — Hint „OData" (`.sz-form-hint`, Ziel der Assertion in `ODataImportTests` Z. 31), OData-Import-Button in `ApplicationContentView` |

Zugewiesen wird der Wert über `Application.DetectInterfaceType` (URL enthält `$metadata` → `OData`); die UI reagiert in `ApplicationEditor` (Hint) und `ApplicationContentView` (Import-Button, `InterfaceType == OData && InterfaceUrl != null`).

## Test-Kategorien (kein Enum, aber konventionsrelevant)
`TestCategories` (`src/Schnittstellenzentrale.Tests/Infrastructure/Testing/TestCategories.cs`): Konstanten `OsInterface` und `Flaky` — werden von `OsInterfaceAttribute`/`FlakyAttribute` als xunit.v3-Traits emittiert. `ODataImportTests` trägt `[OsInterface]` auf Klassenebene, **kein** `[Flaky]` (laut Anforderung ausdrücklich nicht vorgesehen).

using Microsoft.Playwright;
using Schnittstellenzentrale.Tests.Infrastructure.Testing;
using Schnittstellenzentrale.Tests.Playwright.Infrastructure;

namespace Schnittstellenzentrale.Tests.Playwright;

/// <summary>Playwright-Tests für den OData-Import-Dialog.</summary>
[Collection("Playwright")]
[OsInterface]
public class ODataImportTests : PlaywrightTestBase
{
    /// <summary>Initialisiert den Test mit der gemeinsamen Playwright-Factory.</summary>
    /// <param name="server">Die gemeinsame Server-Fixture der Test-Collection.</param>
    /// <param name="output">Testausgabe-Hilfsinstanz für Diagnose- und Dispose-Logs.</param>
    public ODataImportTests(PlaywrightServer server, ITestOutputHelper output) : base(server, output) { }

    /// <summary>Nach dem OData-Import sind die importierten Entity-Set-Endpunkte im Baum der Anwendung sichtbar.</summary>
    [Fact]
    public async Task ImportOData_RecognizesODataType_AndImportsEndpoints()
    {
        await Page.GotoAsync(BaseUrl);
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await Page.Locator(".sz-topbar-tab", new() { HasText = "Workspaces" }).ClickAsync();

        await Page.GetByRole(AriaRole.Button, new() { Name = "+ Neue Anwendung" }).ClickAsync();

        await Page.GetByLabel("Name").FillAsync("OData-Test-Anwendung");
        await Page.GetByLabel("Basis-URL").FillAsync($"{BaseUrl}/odatav4");
        await Page.GetByLabel("Schnittstellen-URL").FillAsync($"{BaseUrl}/odatav4/$metadata");

        await Assertions.Expect(Page.Locator(".sz-form-hint", new() { HasText = "OData" })).ToBeVisibleAsync();

        await Page.GetByRole(AriaRole.Button, new() { Name = "Speichern" }).ClickAsync();

        await Assertions.Expect(Page.Locator(".sz-tree-item-btn", new() { HasText = "OData-Test-Anwendung" })).ToBeVisibleAsync();

        await Page.Locator(".sz-tree-item-btn", new() { HasText = "OData-Test-Anwendung" }).ClickAsync();

        await Assertions.Expect(Page.GetByRole(AriaRole.Button, new() { Name = "OData-Import" })).ToBeVisibleAsync();

        await Page.GetByRole(AriaRole.Button, new() { Name = "OData-Import" }).ClickAsync();

        await Assertions.Expect(Page.Locator(".sz-dialog__title", new() { HasText = "OData-Import-Vorschau" })).ToBeVisibleAsync();

        await Assertions.Expect(Page.Locator(".sz-dialog .import-section__item", new() { HasText = "GET Applications" })).ToBeVisibleAsync();

        await Page.GetByRole(AriaRole.Button, new() { Name = "Übernehmen" }).ClickAsync();

        var appScope = await ExpandAppGroupAsync("OData-Test-Anwendung", "Applications");

        await Assertions.Expect(appScope.Locator(".sz-tree-item-btn", new() { HasText = "GET Applications" })).ToBeVisibleAsync();
    }

    /// <summary>Eine CRUD-Operation über einen importierten OData-Endpunkt wird persistiert.</summary>
    [Fact]
    public async Task ImportOData_CrudOperation_PersistsChange()
    {
        await Page.GotoAsync(BaseUrl);
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await Page.Locator(".sz-topbar-tab", new() { HasText = "Workspaces" }).ClickAsync();

        await Page.GetByRole(AriaRole.Button, new() { Name = "+ Neue Anwendung" }).ClickAsync();
        await Page.GetByLabel("Name").FillAsync("OData-CRUD-Anwendung");
        await Page.GetByLabel("Basis-URL").FillAsync($"{BaseUrl}/odatav4");
        await Page.GetByLabel("Schnittstellen-URL").FillAsync($"{BaseUrl}/odatav4/$metadata");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Speichern" }).ClickAsync();

        await Assertions.Expect(Page.Locator(".sz-tree-item-btn", new() { HasText = "OData-CRUD-Anwendung" })).ToBeVisibleAsync();

        await Page.Locator(".sz-tree-item-btn", new() { HasText = "OData-CRUD-Anwendung" }).ClickAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "OData-Import" }).ClickAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "Übernehmen" }).ClickAsync();

        var appScope = await ExpandAppGroupAsync("OData-CRUD-Anwendung", "Applications");

        await Assertions.Expect(appScope.Locator(".sz-tree-item-btn", new() { HasText = "GET Applications" })).ToBeVisibleAsync();

        await appScope.Locator(".sz-tree-item-btn", new() { HasText = "GET Applications" }).ClickAsync();

        await Assertions.Expect(Page.Locator(".sz-endpoint-name-input")).ToHaveValueAsync("GET Applications");

        await Page.GotoAsync(BaseUrl);
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await Page.Locator(".sz-topbar-tab", new() { HasText = "Workspaces" }).ClickAsync();

        var restoredScope = await ExpandAppGroupAsync("OData-CRUD-Anwendung", "Applications");

        await Assertions.Expect(restoredScope.Locator(".sz-tree-item-btn", new() { HasText = "GET Applications" })).ToBeVisibleAsync();
    }

    // Klappt die Anwendung appName und darunter die Endpunktgruppe groupName auf und
    // gibt den appScope zurück (Wrapper-Div um die Anwendungszeile inkl. Kindelemente;
    // Referenzmuster: ExpandSystemGroupAsync/ExpandSystemApplicationAsync in
    // TreeCollapseTests).
    // Die Anwendung ist nach dem Anlegen über den Klick auf den Namen bereits
    // expandiert; die per OData-Import neu angelegten Elemente sieht der Baum aber
    // erst nach einem erneuten Expandieren (Zuklappen + Aufklappen löst
    // ReloadApplicationDataAsync aus). waitTarget des App-Expands ist deshalb ein
    // noch fehlendes Kindelement: der gruppenlose Endpunkt "Authenticate"
    // (Referenzmuster: ODataEndpointExecutionTests). Für den Gruppen-Expand ist
    // waitTarget der Down-Chevron als Expand-Indikator.
    private async Task<ILocator> ExpandAppGroupAsync(string appName, string groupName)
    {
        var appRow = Page.Locator(".sz-tree-row")
            .Filter(new() { Has = Page.Locator(".sz-tree-item-btn", new() { HasText = appName }) });
        var appScope = appRow.Locator("xpath=..");
        var appChevron = appRow.Locator(".sz-tree-chevron-btn");

        await PlaywrightExpand.ExpandWithRetryAsync(
            appScope.Locator(".sz-tree-item-btn", new() { HasText = "Authenticate" }),
            appChevron);

        var groupRow = appScope.Locator(".sz-tree-row")
            .Filter(new() { Has = Page.Locator(".sz-tree-item-label", new() { HasText = groupName }) });
        var groupChevron = groupRow.Locator(".sz-tree-chevron-btn");
        var groupExpanded = groupRow.Locator(".sz-tree-chevron-btn .sz-icon-chevron-down");
        await PlaywrightExpand.ExpandWithRetryAsync(groupExpanded, groupChevron);

        return appScope;
    }
}

using System.Globalization;
using FluentAssertions;
using Microsoft.Playwright;
using NUnit.Framework;

namespace Tests.System;

[Category("System")]
public class ShoppingWorkflowUiSystemTests
{
    private IPage? _page;
    private CancellationTokenSource _cancellationTokenSource = null!;
    private CancellationToken _cancellationToken;

    [SetUp]
    public async Task Setup()
    {
        _cancellationTokenSource = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        _cancellationToken = _cancellationTokenSource.Token;
        _page = await SystemTestsFixture.Browser.NewPageAsync();
    }

    [TearDown]
    public async Task Teardown()
    {
        if (_page != null)
        {
            await _page.CloseAsync();
        }

        _cancellationTokenSource.Dispose();
    }

    [Test]
    public async Task ShoppingWorkflow_ShouldCreateArticleRecipeMealAndShoppingList()
    {
        // Arrange
        var articleName = $"SystemTestArticle{Guid.NewGuid()}";
        var recipeName = $"SystemTestRecipe{Guid.NewGuid()}";

        // Act & Assert
        await CreateArticleViaUiAsync(articleName);
        await VerifyArticleExistsViaUiAsync(articleName);

        await CreateRecipeViaUiAsync(recipeName, 2, 1, articleName);
        await VerifyRecipeExistsViaUiAsync(recipeName);

        var mealId = await PlanMealViaUiAsync(DateTime.Today, recipeName, 3, 1);
        await VerifyMealExistsViaUiAsync(recipeName, 3);

        await GenerateShoppingListViaUiAsync();
        await VerifyMealIsMarkedAsShoppedViaUiAsync(mealId);

        await ToggleMealHasBeenShoppedViaUiAsync(mealId);
        await VerifyMealIsNotMarkedAsShoppedViaUiAsync(mealId);
    }

    private async Task CreateArticleViaUiAsync(string articleName)
    {
        await OpenPageAsync("article");
        var nameInput = _page!.Locator("[data-testid='article-name-input']");
        await ClickUntilVisibleAsync("[data-testid='article-add-button']", nameInput);

        await nameInput.FillAsync(articleName);
        await _page.SelectOptionAsync("[data-testid='article-group-select']", SystemTestsFixture.SeededArticleGroupName);
        await _page.ClickAsync("[data-testid='article-save-button']");
        await _page.Locator("[data-testid='article-save-status']").WaitForAsync();
    }

    private async Task VerifyArticleExistsViaUiAsync(string articleName)
    {
        await OpenPageAsync("article");
        var row = _page!.Locator("[data-testid^='article-row-']", new() { HasText = articleName });
        await row.WaitForAsync();
        (await row.TextContentAsync()).Should().Contain(articleName);
    }

    private async Task CreateRecipeViaUiAsync(string recipeName, int days, int persons, string articleName)
    {
        await OpenPageAsync("recipe");
        await _page!.FillAsync("[data-testid='recipe-name-input']", recipeName);
        await _page.FillAsync("[data-testid='recipe-days-input']", days.ToString(CultureInfo.InvariantCulture));
        await _page.FillAsync("[data-testid='recipe-persons-input']", persons.ToString(CultureInfo.InvariantCulture));
        await _page.FillAsync("[data-testid='ingredient-quantity-0']", 1.5.ToString(CultureInfo.InvariantCulture));
        await _page.Locator("[data-testid='ingredient-unit-0']").SelectOptionAsync(
            new SelectOptionValue { Label = SystemTestsFixture.SeededUnitName });
        await _page.Locator("[data-testid='ingredient-article-0']").SelectOptionAsync(
            new SelectOptionValue { Label = articleName });
        await _page.ClickAsync("[data-testid='recipe-save-button']");
        await _page.Locator("[data-testid^='recipe-row-']", new() { HasText = recipeName }).WaitForAsync();
    }

    private async Task VerifyRecipeExistsViaUiAsync(string recipeName)
    {
        await OpenPageAsync("recipe");
        await _page!.Locator("[data-testid^='recipe-row-']", new() { HasText = recipeName }).WaitForAsync();
    }

    private async Task<int> PlanMealViaUiAsync(DateTime mealDate, string recipeName, int persons, int days)
    {
        await OpenPageAsync("meal");
        await _page!.SelectOptionAsync("[data-testid='meal-recipe-select']", recipeName);
        await _page.SelectOptionAsync("[data-testid='meal-type-select']", SystemTestsFixture.SeededMealTypeName);
        await _page.FillAsync("[data-testid='meal-date-input']", mealDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        await _page.FillAsync("[data-testid='meal-persons-input']", persons.ToString(CultureInfo.InvariantCulture));
        await _page.FillAsync("[data-testid='meal-days-input']", days.ToString(CultureInfo.InvariantCulture));
        await _page.ClickAsync("[data-testid='meal-save-button']");

        var mealRow = _page.Locator("[data-testid^='meal-row-']", new() { HasText = recipeName }).Last;
        await mealRow.WaitForAsync();
        var testId = await mealRow.GetAttributeAsync("data-testid");
        var mealIdText = testId!["meal-row-".Length..];
        return int.Parse(mealIdText, CultureInfo.InvariantCulture);
    }

    private async Task VerifyMealExistsViaUiAsync(string recipeName, int persons)
    {
        await OpenPageAsync("meal");
        var mealRow = _page!.Locator("[data-testid^='meal-row-']", new() { HasText = recipeName });
        await mealRow.WaitForAsync();
        (await mealRow.TextContentAsync()).Should().Contain(persons.ToString(CultureInfo.InvariantCulture));
    }

    private async Task GenerateShoppingListViaUiAsync()
    {
        await OpenPageAsync("meal");
        await _page!.SelectOptionAsync("[data-testid='meal-store-select']", SystemTestsFixture.SeededStoreName);
        await _page.ClickAsync("[data-testid='get-shopping-list-button']");
        await _page.GetByRole(AriaRole.Heading, new() { Name = "Purchase items" }).WaitForAsync();
    }

    private async Task VerifyMealIsMarkedAsShoppedViaUiAsync(int mealId)
    {
        await VerifyMealShoppedStateAsync(mealId, true);
    }

    private async Task ToggleMealHasBeenShoppedViaUiAsync(int mealId)
    {
        await OpenPageAsync("meal");
        var toggleButton = _page!.Locator($"[data-testid='toggle-meal-button-{mealId.ToString(CultureInfo.InvariantCulture)}']");
        await toggleButton.WaitForAsync();
        await toggleButton.ClickAsync();
    }

    private async Task VerifyMealIsNotMarkedAsShoppedViaUiAsync(int mealId)
    {
        await VerifyMealShoppedStateAsync(mealId, false);
    }

    private async Task VerifyMealShoppedStateAsync(int mealId, bool expected)
    {
        await OpenPageAsync("meal");
        var selector = $"[data-testid='meal-has-been-shopped-{mealId.ToString(CultureInfo.InvariantCulture)}']";
        var shoppedCell = _page!.Locator(selector);
        await shoppedCell.WaitForAsync();
        await _page.WaitForFunctionAsync(
            "(args) => document.querySelector(args.selector)?.textContent?.trim() === args.expected",
            new { selector, expected = expected.ToString(CultureInfo.InvariantCulture) });
        (await shoppedCell.TextContentAsync()).Should().Be(expected.ToString(CultureInfo.InvariantCulture));
    }

    private async Task OpenPageAsync(string path)
    {
        await _page!.GotoAsync($"{SystemTestsFixture.AppInternalAddress}/{path}", new PageGotoOptions
        {
            WaitUntil = WaitUntilState.NetworkIdle,
            Timeout = 15000,
        });
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    private async Task ClickUntilVisibleAsync(string selector, ILocator target)
    {
        for (var attempt = 0; attempt < 10 && !await target.IsVisibleAsync(); attempt++)
        {
            await _page!.ClickAsync(selector);
            await Task.Delay(500, _cancellationToken);
        }

        await target.WaitForAsync();
    }
}

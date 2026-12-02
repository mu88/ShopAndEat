using Bunit;
using DTO.Article;
using DTO.ArticleGroup;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NUnit.Framework;
using ServiceLayer;
using ShopAndEat.Pages;

namespace Tests.Unit.ShopAndEat.Pages;

[TestFixture]
[Category("Unit")]
public class ArticleTests : BunitContext
{
    private IArticleService _articleService = null!;
    private IArticleGroupService _articleGroupService = null!;

    [SetUp]
    public void SetUp()
    {
        _articleService = Substitute.For<IArticleService>();
        _articleGroupService = Substitute.For<IArticleGroupService>();
        JSInterop.Mode = JSRuntimeMode.Loose;

        Services.AddScoped(_ => _articleService);
        Services.AddScoped(_ => _articleGroupService);

        _articleService.CreateArticleAsync(Arg.Any<NewArticleDto>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ExistingArticleDto(new global::DataLayer.EfClasses.ArticleId(1), string.Empty, new ExistingArticleGroupDto(new global::DataLayer.EfClasses.ArticleGroupId(1), string.Empty), false)));
        _articleService.DeleteArticleAsync(Arg.Any<DeleteArticleDto>(), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        _articleService.UpdateArticleAsync(Arg.Any<ExistingArticleDto>(), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
    }

    private static Task<IReadOnlyList<T>> GetResult<T>(IReadOnlyList<T> items) => Task.FromResult(items);

    private static void OpenNewArticleEditor(IRenderedComponent<Article> cut) => cut.Find("[data-testid='article-add-button']").Click();

    private void ArrangeSingleArticle()
    {
        var articleGroup = new ExistingArticleGroupDto(new global::DataLayer.EfClasses.ArticleGroupId(1), "Vegetables");
        _articleService.GetAllArticlesAsync().Returns(GetResult(new[] { new ExistingArticleDto(new global::DataLayer.EfClasses.ArticleId(1), "Tomato", articleGroup, false) }));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(new[] { articleGroup }));
    }

    [Test]
    public void Render_WithoutInteraction_ShouldNotFocusAnyElement()
    {
        // Arrange
        ArrangeSingleArticle();

        // Act
        Render<Article>();

        // Assert
        JSInterop.Invocations.Should().BeEmpty();
    }

    [Test]
    public void AddButton_ShouldFocusTheEditor()
    {
        // Arrange
        ArrangeSingleArticle();
        var cut = Render<Article>();

        // Act
        OpenNewArticleEditor(cut);

        // Assert
        var invocation = JSInterop.VerifyFocusAsyncInvoke();
        invocation.Arguments[0].ShouldBeElementReferenceTo(cut.Find("[data-testid='article-name-input']"));
    }

    [Test]
    public async Task EditButton_ShouldFocusTheEditor()
    {
        // Arrange
        ArrangeSingleArticle();
        var cut = Render<Article>();

        // Act
        await cut.Find("[data-testid='edit-article-button-1']").ClickAsync();

        // Assert
        var invocation = JSInterop.VerifyFocusAsyncInvoke();
        invocation.Arguments[0].ShouldBeElementReferenceTo(cut.Find("[data-testid='article-name-input']"));
    }

    [Test]
    public async Task Escape_ShouldCloseTheEditorWithoutSaving()
    {
        // Arrange
        ArrangeSingleArticle();
        var cut = Render<Article>();
        await cut.Find("[data-testid='edit-article-button-1']").ClickAsync();

        // Act
        await cut.Find(".article-form").KeyDownAsync(Key.Escape);

        // Assert
        cut.FindAll("form").Should().BeEmpty();
        await _articleService.DidNotReceive().UpdateArticleAsync(Arg.Any<ExistingArticleDto>());
    }

    [Test]
    public async Task OtherKeys_ShouldKeepTheEditorOpen()
    {
        // Arrange
        ArrangeSingleArticle();
        var cut = Render<Article>();
        await cut.Find("[data-testid='edit-article-button-1']").ClickAsync();

        // Act
        await cut.Find(".article-form").KeyDownAsync(Key.Tab);

        // Assert
        cut.FindAll("form").Should().ContainSingle();
    }

    [Test]
    public async Task SavingNewArticle_ShouldFocusHighlightAndConfirmTheCreatedArticle()
    {
        // Arrange
        var articleGroup = new ExistingArticleGroupDto(new global::DataLayer.EfClasses.ArticleGroupId(1), "Vegetables");
        var createdArticle = new ExistingArticleDto(new global::DataLayer.EfClasses.ArticleId(1), "Cucumber", articleGroup, false);
        _articleService.GetAllArticlesAsync().Returns(GetResult(Array.Empty<ExistingArticleDto>()), GetResult([createdArticle]));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult([articleGroup]));
        _articleService.CreateArticleAsync(Arg.Any<NewArticleDto>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult(createdArticle));
        var cut = Render<Article>();
        OpenNewArticleEditor(cut);
        await cut.Find("[data-testid='article-name-input']").ChangeAsync("Cucumber");
        await cut.Find("[data-testid='article-group-select']").ChangeAsync("Vegetables");

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        var row = cut.Find("[data-testid='article-row-1']");
        JSInterop.VerifyFocusAsyncInvoke(2);
        var invocation = JSInterop.Invocations.Last();
        invocation.Arguments[0].ShouldBeElementReferenceTo(row);
        row.ClassList.Should().Contain("article-item-highlight");
        cut.Find("[data-testid='article-save-status']").TextContent.Should().Be("Saved!");
    }

    [Test]
    public async Task SavingEditedArticle_ShouldFocusHighlightAndConfirmTheUpdatedArticle()
    {
        // Arrange
        ArrangeSingleArticle();
        var cut = Render<Article>();
        await cut.Find("[data-testid='edit-article-button-1']").ClickAsync();

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        var row = cut.Find("[data-testid='article-row-1']");
        JSInterop.VerifyFocusAsyncInvoke(2);
        var invocation = JSInterop.Invocations.Last();
        invocation.Arguments[0].ShouldBeElementReferenceTo(row);
        row.ClassList.Should().Contain("article-item-highlight");
        cut.Find("[data-testid='article-save-status']").TextContent.Should().Be("Saved!");
    }

    [Test]
    public async Task CancelEdit_ShouldNotRevealAnyArticle()
    {
        // Arrange
        ArrangeSingleArticle();
        var cut = Render<Article>();
        await cut.Find("[data-testid='edit-article-button-1']").ClickAsync();

        // Act
        await cut.Find("[data-testid='article-cancel-button']").ClickAsync();

        // Assert
        JSInterop.VerifyFocusAsyncInvoke();
        cut.FindAll("[data-testid='article-save-status']").Should().BeEmpty();
    }

    [Test]
    public async Task List_ShouldBeMarkedBusyOnlyWhileAnEditorIsOpen()
    {
        // Arrange
        var articleGroup = new ExistingArticleGroupDto(new global::DataLayer.EfClasses.ArticleGroupId(1), "Vegetables");
        _articleService.GetAllArticlesAsync().Returns(GetResult(new[] { new ExistingArticleDto(new global::DataLayer.EfClasses.ArticleId(1), "Tomato", articleGroup, false) }));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(new[] { articleGroup }));

        // Act & Assert
        var cut = Render<Article>();
        cut.Find("[data-testid='article-list']").ClassList.Should().NotContain("article-grid-busy");

        await cut.Find("[data-testid='edit-article-button-1']").ClickAsync();
        cut.Find("[data-testid='article-list']").ClassList.Should().Contain("article-grid-busy");

        await cut.Find("[data-testid='article-cancel-button']").ClickAsync();
        cut.Find("[data-testid='article-list']").ClassList.Should().NotContain("article-grid-busy");
    }

    [Test]
    public void Render_ShouldDisplayAddButtonAndNoFormInitially()
    {
        // Arrange
        _articleService.GetAllArticlesAsync().Returns(GetResult(Array.Empty<ExistingArticleDto>()));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(Array.Empty<ExistingArticleGroupDto>()));

        // Act
        var cut = Render<Article>();

        // Assert
        var addButton = cut.Find("[data-testid='article-add-button']");
        addButton.GetAttribute("aria-label").Should().Be("New article");
        addButton.QuerySelector(".icon-plus").Should().NotBeNull();
        cut.FindAll("form").Should().BeEmpty();
    }

    [Test]
    public void AddButton_ShouldOpenEditorAsFirstListItem()
    {
        // Arrange
        var articleGroup = new ExistingArticleGroupDto(new global::DataLayer.EfClasses.ArticleGroupId(1), "Vegetables");
        _articleService.GetAllArticlesAsync().Returns(GetResult(new[] { new ExistingArticleDto(new global::DataLayer.EfClasses.ArticleId(1), "Tomato", articleGroup, false) }));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(new[] { articleGroup }));
        var cut = Render<Article>();

        // Act
        OpenNewArticleEditor(cut);

        // Assert
        cut.FindAll("[data-testid='article-add-button']").Should().BeEmpty();
        cut.FindAll("form").Should().ContainSingle();
        cut.Find("[data-testid='article-list'] > [role='listitem']").GetAttribute("data-testid").Should().Be("article-row-new");
        cut.Find("[data-testid='article-row-new'] [data-testid='article-cancel-button']").Should().NotBeNull();
    }

    [Test]
    public void CancelNewArticle_ShouldCloseEditorAndShowAddButtonAgain()
    {
        // Arrange
        _articleService.GetAllArticlesAsync().Returns(GetResult(Array.Empty<ExistingArticleDto>()));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(Array.Empty<ExistingArticleGroupDto>()));
        var cut = Render<Article>();
        OpenNewArticleEditor(cut);

        // Act
        cut.Find("[data-testid='article-cancel-button']").Click();

        // Assert
        cut.FindAll("form").Should().BeEmpty();
        cut.Find("[data-testid='article-add-button']").Should().NotBeNull();
        _articleService.DidNotReceive().CreateArticleAsync(Arg.Any<NewArticleDto>());
    }

    [Test]
    public async Task EditExistingArticle_WhileCreating_ShouldKeepTheNewArticleDraft()
    {
        // Arrange
        var articleGroup = new ExistingArticleGroupDto(new global::DataLayer.EfClasses.ArticleGroupId(1), "Vegetables");
        _articleService.GetAllArticlesAsync().Returns(GetResult(new[] { new ExistingArticleDto(new global::DataLayer.EfClasses.ArticleId(1), "Tomato", articleGroup, false) }));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(new[] { articleGroup }));
        var cut = Render<Article>();
        OpenNewArticleEditor(cut);

        var editButton = cut.Find("[data-testid='edit-article-button-1']");

        // Act
        await editButton.ClickAsync();

        // Assert
        editButton.HasAttribute("disabled").Should().BeTrue();
        cut.FindAll("form").Should().ContainSingle();
        cut.FindAll("[data-testid='article-row-new']").Should().ContainSingle();
        cut.Find("[data-testid='article-row-new'] [data-testid='article-name-input']").GetAttribute("value").Should().BeNullOrEmpty();
        await _articleService.DidNotReceive().UpdateArticleAsync(Arg.Any<ExistingArticleDto>());
    }

    [Test]
    public void AddButton_WhileEditingExistingArticle_ShouldKeepTheExistingArticleDraft()
    {
        // Arrange
        var articleGroup = new ExistingArticleGroupDto(new global::DataLayer.EfClasses.ArticleGroupId(1), "Vegetables");
        _articleService.GetAllArticlesAsync().Returns(GetResult(new[] { new ExistingArticleDto(new global::DataLayer.EfClasses.ArticleId(1), "Tomato", articleGroup, false) }));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(new[] { articleGroup }));
        var cut = Render<Article>();
        cut.Find("[data-testid='edit-article-button-1']").Click();

        // Act
        cut.Find("[data-testid='article-add-button']").Click();

        // Assert
        cut.FindAll("form").Should().ContainSingle();
        cut.FindAll("[data-testid='article-row-new']").Should().BeEmpty();
        cut.Find("[data-testid='article-row-1'] [data-testid='article-name-input']").GetAttribute("value").Should().Be("Tomato");
        cut.Find("[data-testid='article-add-button']").HasAttribute("disabled").Should().BeTrue();
    }

    [Test]
    public async Task SavingEditedArticle_ShouldKeepTheDraftLockedUntilPersistenceCompletes()
    {
        // Arrange
        var articleGroup = new ExistingArticleGroupDto(new global::DataLayer.EfClasses.ArticleGroupId(1), "Vegetables");
        var articles = new[]
        {
            new ExistingArticleDto(new global::DataLayer.EfClasses.ArticleId(1), "Tomato", articleGroup, false),
            new ExistingArticleDto(new global::DataLayer.EfClasses.ArticleId(2), "Cucumber", articleGroup, false),
        };
        var saveCompletion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _articleService.GetAllArticlesAsync().Returns(GetResult(articles));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult([articleGroup]));
        _articleService.UpdateArticleAsync(Arg.Any<ExistingArticleDto>(), Arg.Any<CancellationToken>())
            .Returns(saveCompletion.Task);
        var cut = Render<Article>();
        await cut.Find("[data-testid='edit-article-button-1']").ClickAsync();
        await cut.Find("[data-testid='article-name-input']").ChangeAsync("Cherry tomato");

        // Act
        var saveTask = cut.Find("form").SubmitAsync();

        await cut.WaitForAssertionAsync(() =>
        {
            cut.Find("[data-testid='article-name-input']").HasAttribute("disabled").Should().BeTrue();
            cut.Find("[data-testid='article-cancel-button']").HasAttribute("disabled").Should().BeTrue();
            cut.Find("[data-testid='article-save-button']").HasAttribute("disabled").Should().BeTrue();
            cut.Find("[data-testid='article-add-button']").HasAttribute("disabled").Should().BeTrue();
            cut.Find("[data-testid='edit-article-button-2']").HasAttribute("disabled").Should().BeTrue();
            cut.Find("[data-testid='delete-article-button-2']").HasAttribute("disabled").Should().BeTrue();
        });

        await cut.Find("[data-testid='article-cancel-button']").ClickAsync();
        await cut.Find(".article-form").KeyDownAsync(Key.Escape);
        await cut.Find("[data-testid='edit-article-button-2']").ClickAsync();
        await cut.Find("form").SubmitAsync();

        // Assert
        cut.Find("[data-testid='article-row-1'] [data-testid='article-name-input']").GetAttribute("value").Should().Be("Cherry tomato");
        await _articleService.Received(1).UpdateArticleAsync(
            Arg.Is<ExistingArticleDto>(article => article.Name == "Cherry tomato"));

        saveCompletion.SetResult();
        await saveTask;
        cut.FindAll("form").Should().BeEmpty();
    }

    [Test]
    public void Render_ShouldDisplayArticleNameInputField()
    {
        // Arrange
        _articleService.GetAllArticlesAsync().Returns(GetResult(Array.Empty<ExistingArticleDto>()));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(Array.Empty<ExistingArticleGroupDto>()));

        // Act
        var cut = Render<Article>();
        OpenNewArticleEditor(cut);

        // Assert
        var inputs = cut.FindAll("input");
        inputs.Should().NotBeEmpty();
    }

    [Test]
    public void Render_ShouldDisplayListForArticles()
    {
        // Arrange
        _articleService.GetAllArticlesAsync().Returns(GetResult(Array.Empty<ExistingArticleDto>()));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(Array.Empty<ExistingArticleGroupDto>()));

        // Act
        var cut = Render<Article>();

        // Assert
        cut.Find("[data-testid='article-list']").Should().NotBeNull();
    }

    [Test]
    public void Render_WithArticle_ShouldDisplayNameGroupAndInventoryIcon()
    {
        // Arrange
        var articleGroup = new ExistingArticleGroupDto(new global::DataLayer.EfClasses.ArticleGroupId(1), "Vegetables");
        var articles = new[] { new ExistingArticleDto(new global::DataLayer.EfClasses.ArticleId(2), "Lettuce", articleGroup, true) };
        _articleService.GetAllArticlesAsync().Returns(GetResult(articles));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(new[] { articleGroup }));

        // Act
        var cut = Render<Article>();

        // Assert
        var row = cut.Find("[data-testid='article-row-2']");
        row.TextContent.Should().Contain("Lettuce").And.Contain("Vegetables");
        row.QuerySelector(".icon-shelving-unit").Should().NotBeNull();
    }

    [Test]
    public void Render_ShouldDisplaySubmitButton()
    {
        // Arrange
        _articleService.GetAllArticlesAsync().Returns(GetResult(Array.Empty<ExistingArticleDto>()));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(Array.Empty<ExistingArticleGroupDto>()));

        // Act
        var cut = Render<Article>();
        OpenNewArticleEditor(cut);

        // Assert
        var submitButton = cut.Find("button[type='submit']");
        submitButton.Should().NotBeNull();
    }

    [Test]
    public void Render_WithArticles_ShouldDisplayArticlesInTable()
    {
        // Arrange
        var articleGroup = new ExistingArticleGroupDto(new global::DataLayer.EfClasses.ArticleGroupId(1), "Vegetables");
        var articles = new[]
        {
            new ExistingArticleDto(new global::DataLayer.EfClasses.ArticleId(1), "Tomato", articleGroup, false),
            new ExistingArticleDto(new global::DataLayer.EfClasses.ArticleId(2), "Lettuce", articleGroup, true),
        };

        _articleService.GetAllArticlesAsync().Returns(GetResult(articles));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(new[] { articleGroup }));

        // Act
        var cut = Render<Article>();

        // Assert
        var tableRows = cut.FindAll("[data-testid^='article-row-']");
        tableRows.Should().HaveCount(2);
    }

    [Test]
    public void Render_WithEmptyArticles_ShouldDisplayEmptyTable()
    {
        // Arrange
        _articleService.GetAllArticlesAsync().Returns(GetResult(Array.Empty<ExistingArticleDto>()));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(Array.Empty<ExistingArticleGroupDto>()));

        // Act
        var cut = Render<Article>();

        // Assert
        var tableRows = cut.FindAll("[data-testid^='article-row-']");
        tableRows.Should().BeEmpty();
    }

    [Test]
    public void Render_WithArticleGroups_ShouldDisplayInSelect()
    {
        // Arrange
        var articleGroups = new[]
        {
            new ExistingArticleGroupDto(new global::DataLayer.EfClasses.ArticleGroupId(1), "Vegetables"),
            new ExistingArticleGroupDto(new global::DataLayer.EfClasses.ArticleGroupId(2), "Fruits"),
        };

        _articleService.GetAllArticlesAsync().Returns(GetResult(Array.Empty<ExistingArticleDto>()));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(articleGroups));

        // Act
        var cut = Render<Article>();
        OpenNewArticleEditor(cut);

        // Assert
        var selects = cut.FindAll("select");
        selects.Should().NotBeEmpty();
        var selectOptions = cut.FindAll("select option");
        var optionTexts = selectOptions.Select(o => o.TextContent).ToList();
        optionTexts.Should().Contain("Vegetables");
        optionTexts.Should().Contain("Fruits");
    }

    [Test]
    public void Render_ShouldDisplayDeleteButtons()
    {
        // Arrange
        var articleGroup = new ExistingArticleGroupDto(new global::DataLayer.EfClasses.ArticleGroupId(1), "Vegetables");
        var articles = new[] { new ExistingArticleDto(new global::DataLayer.EfClasses.ArticleId(1), "Tomato", articleGroup, false) };

        _articleService.GetAllArticlesAsync().Returns(GetResult(articles));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(new[] { articleGroup }));

        // Act
        var cut = Render<Article>();

        // Assert
        var buttons = cut.FindAll("button.btn");
        buttons.Should().NotBeEmpty();
        var deleteButton = buttons.FirstOrDefault(button => button.QuerySelector(".icon-trash") is not null);
        deleteButton.Should().NotBeNull();
    }

    [Test]
    public void Render_ShouldDisplayEditButtons()
    {
        // Arrange
        var articleGroup = new ExistingArticleGroupDto(new global::DataLayer.EfClasses.ArticleGroupId(1), "Vegetables");
        var articles = new[] { new ExistingArticleDto(new global::DataLayer.EfClasses.ArticleId(1), "Tomato", articleGroup, false) };

        _articleService.GetAllArticlesAsync().Returns(GetResult(articles));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(new[] { articleGroup }));

        // Act
        var cut = Render<Article>();

        // Assert
        var buttons = cut.FindAll("button.btn");
        var editButton = buttons.FirstOrDefault(button => button.QuerySelector(".icon-pencil") is not null);
        editButton.Should().NotBeNull();
    }

    [Test]
    public void Render_ShouldHaveFormWithValidation()
    {
        // Arrange
        _articleService.GetAllArticlesAsync().Returns(GetResult(Array.Empty<ExistingArticleDto>()));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(Array.Empty<ExistingArticleGroupDto>()));

        // Act
        var cut = Render<Article>();
        OpenNewArticleEditor(cut);

        // Assert
        cut.Find("form button[type='submit'][data-testid='article-save-button']").Should().NotBeNull();
    }

    [Test]
    public void Render_ShouldHaveSubmitButton()
    {
        // Arrange
        _articleService.GetAllArticlesAsync().Returns(GetResult(Array.Empty<ExistingArticleDto>()));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(Array.Empty<ExistingArticleGroupDto>()));

        // Act
        var cut = Render<Article>();
        OpenNewArticleEditor(cut);

        // Assert
        var saveButton = cut.Find("button[type='submit'][data-testid='article-save-button']");
        saveButton.GetAttribute("aria-label").Should().Be("Save");
        saveButton.QuerySelector(".icon-check").Should().NotBeNull();
    }

    [Test]
    public async Task Render_ShouldLoadArticleGroupsOnInitialization()
    {
        // Arrange
        _articleService.GetAllArticlesAsync().Returns(GetResult(Array.Empty<ExistingArticleDto>()));
        var articleGroups = new[] { new ExistingArticleGroupDto(new global::DataLayer.EfClasses.ArticleGroupId(1), "Vegetables") };
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(articleGroups));

        // Act
        var cut = Render<Article>();

        // Assert
        await _articleGroupService.Received().GetAllArticleGroupsAsync();
    }

    [Test]
    public async Task Render_ShouldLoadArticlesOnInitialization()
    {
        // Arrange
        var articles = Array.Empty<ExistingArticleDto>();
        _articleService.GetAllArticlesAsync().Returns(GetResult(articles));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(Array.Empty<ExistingArticleGroupDto>()));

        // Act
        var cut = Render<Article>();

        // Assert
        await _articleService.Received().GetAllArticlesAsync();
    }

    [Test]
    public void Render_WithArticles_ShouldDisplayArticleNames()
    {
        // Arrange
        var articleGroup = new ExistingArticleGroupDto(new global::DataLayer.EfClasses.ArticleGroupId(1), "Vegetables");
        var articles = new[]
        {
            new ExistingArticleDto(new global::DataLayer.EfClasses.ArticleId(1), "Tomato", articleGroup, false),
            new ExistingArticleDto(new global::DataLayer.EfClasses.ArticleId(2), "Lettuce", articleGroup, true),
        };

        _articleService.GetAllArticlesAsync().Returns(GetResult(articles));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(new[] { articleGroup }));

        // Act
        var cut = Render<Article>();

        // Assert
        var markup = cut.Markup;
        markup.Should().Contain("Tomato");
        markup.Should().Contain("Lettuce");
    }

    [Test]
    public void Render_ShouldHaveEditFormWithModelAttribute()
    {
        // Arrange
        _articleService.GetAllArticlesAsync().Returns(GetResult(Array.Empty<ExistingArticleDto>()));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(Array.Empty<ExistingArticleGroupDto>()));

        // Act
        var cut = Render<Article>();
        OpenNewArticleEditor(cut);

        // Assert
        var markup = cut.Markup;
        markup.Should().Contain("<form");
        markup.Should().Contain("blazor:onsubmit");
    }

    [Test]
    public void Render_ShouldDisplayCheckboxForIsInventory()
    {
        // Arrange
        _articleService.GetAllArticlesAsync().Returns(GetResult(Array.Empty<ExistingArticleDto>()));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(Array.Empty<ExistingArticleGroupDto>()));

        // Act
        var cut = Render<Article>();
        OpenNewArticleEditor(cut);

        // Assert
        cut.Find("input[type='checkbox'][data-testid='article-is-inventory-checkbox']").Should().NotBeNull();
    }

    [Test]
    public void Article_ShouldHaveCorrectNamespace()
    {
        // Arrange
        var componentType = typeof(Article);

        // Act
        var ns = componentType.Namespace;

        // Assert
        ns.Should().Be("ShopAndEat.Pages");
    }

    [Test]
    public void Article_ShouldHaveCorrectComponentName()
    {
        // Arrange
        var componentType = typeof(Article);

        // Act
        var name = componentType.Name;

        // Assert
        name.Should().Be("Article");
    }

    [Test]
    public async Task DeleteArticle_ShouldCallArticleServiceDelete()
    {
        // Arrange
        var articleGroup = new ExistingArticleGroupDto(new global::DataLayer.EfClasses.ArticleGroupId(1), "Vegetables");
        var articles = new[] { new ExistingArticleDto(new global::DataLayer.EfClasses.ArticleId(1), "Tomato", articleGroup, false) };

        _articleService.GetAllArticlesAsync().Returns(GetResult(articles));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(new[] { articleGroup }));

        var cut = Render<Article>();

        // Act
        var deleteButton = cut.FindAll("button.btn").FirstOrDefault(button => button.QuerySelector(".icon-trash") is not null);
        if (deleteButton is not null)
        {
            await deleteButton.ClickAsync();
        }

        // Assert
        await _articleService.Received(1).DeleteArticleAsync(Arg.Any<DeleteArticleDto>());
    }

    [Test]
    public async Task EditArticle_ShouldPopulateFormFieldsInsideTheArticleRow()
    {
        // Arrange
        var articleGroup = new ExistingArticleGroupDto(new global::DataLayer.EfClasses.ArticleGroupId(1), "Vegetables");
        var articles = new[] { new ExistingArticleDto(new global::DataLayer.EfClasses.ArticleId(1), "Tomato", articleGroup, true) };

        _articleService.GetAllArticlesAsync().Returns(GetResult(articles));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(new[] { articleGroup }));

        var cut = Render<Article>();

        // Act
        await cut.Find("[data-testid='edit-article-button-1']").ClickAsync();

        // Assert
        var row = cut.Find("[data-testid='article-row-1']");
        row.QuerySelector("[data-testid='article-name-input']")!.GetAttribute("value").Should().Be("Tomato");
        row.QuerySelector("[data-testid='article-is-inventory-checkbox']")!.HasAttribute("checked").Should().BeTrue();
        cut.FindAll("[data-testid='article-name-input']").Should().ContainSingle();
    }

    [Test]
    public async Task CancelEdit_ShouldRestoreArticleRowAndNotUpdate()
    {
        // Arrange
        var articleGroup = new ExistingArticleGroupDto(new global::DataLayer.EfClasses.ArticleGroupId(1), "Vegetables");
        _articleService.GetAllArticlesAsync().Returns(GetResult(new[] { new ExistingArticleDto(new global::DataLayer.EfClasses.ArticleId(1), "Tomato", articleGroup, false) }));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(new[] { articleGroup }));
        var cut = Render<Article>();
        await cut.Find("[data-testid='edit-article-button-1']").ClickAsync();

        // Act
        await cut.Find("[data-testid='article-cancel-button']").ClickAsync();

        // Assert
        cut.FindAll("[data-testid='article-cancel-button']").Should().BeEmpty();
        cut.FindAll("form").Should().BeEmpty();
        cut.Find("[data-testid='edit-article-button-1']").Should().NotBeNull();
        await _articleService.DidNotReceive().UpdateArticleAsync(Arg.Any<ExistingArticleDto>());
    }

    [Test]
    public void Render_WithoutEditing_ShouldNotShowCancelButton()
    {
        // Arrange
        _articleService.GetAllArticlesAsync().Returns(GetResult(Array.Empty<ExistingArticleDto>()));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(Array.Empty<ExistingArticleGroupDto>()));

        // Act
        var cut = Render<Article>();

        // Assert
        cut.FindAll("[data-testid='article-cancel-button']").Should().BeEmpty();
    }

    [Test]
    public async Task HandleSubmitAsync_WithNewArticle_CreatesArticleAndShowsConfirmation()
    {
        // Arrange
        var articleGroup = new ExistingArticleGroupDto(new global::DataLayer.EfClasses.ArticleGroupId(1), "Vegetables");
        _articleService.GetAllArticlesAsync().Returns(GetResult(Array.Empty<ExistingArticleDto>()));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(new[] { articleGroup }));

        var cut = Render<Article>();
        OpenNewArticleEditor(cut);
        await cut.Find("[data-testid='article-name-input']").ChangeAsync("Cucumber");
        await cut.Find("[data-testid='article-group-select']").ChangeAsync("Vegetables");

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        await _articleService.Received(1).CreateArticleAsync(Arg.Is<NewArticleDto>(dto => dto.Name == "Cucumber" && dto.ArticleGroup == articleGroup));
        JSInterop.VerifyFocusAsyncInvoke();
        cut.Find("[data-testid='article-save-status']").TextContent.Should().Be("Saved!");
        cut.FindAll("form").Should().BeEmpty();
        cut.Find("[data-testid='article-add-button']").Should().NotBeNull();
    }

    [Test]
    public async Task HandleSubmitAsync_AfterEditingExistingArticle_UpdatesArticleAndResetsArticleId()
    {
        // Arrange
        var articleGroup = new ExistingArticleGroupDto(new global::DataLayer.EfClasses.ArticleGroupId(1), "Vegetables");
        var articles = new[] { new ExistingArticleDto(new global::DataLayer.EfClasses.ArticleId(1), "Tomato", articleGroup, false) };
        _articleService.GetAllArticlesAsync().Returns(GetResult(articles));
        _articleGroupService.GetAllArticleGroupsAsync().Returns(GetResult(new[] { articleGroup }));

        var cut = Render<Article>();
        var editButton = cut.FindAll("button.btn").First(button => button.QuerySelector(".icon-pencil") is not null);
        await editButton.ClickAsync();
        cut.Render();

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        await _articleService.Received(1).UpdateArticleAsync(Arg.Is<ExistingArticleDto>(dto => dto.ArticleId.Value == 1 && dto.Name == "Tomato"));
        cut.FindAll(".article-item-editing").Should().BeEmpty();
        cut.Find("[data-testid='article-add-button']").Should().NotBeNull();
    }
}

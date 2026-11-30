using Bunit;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using NSubstitute;
using NUnit.Framework;
using ShopAndEat.Shared;

namespace Tests.Unit.ShopAndEat.Components;

[TestFixture]
[Category("Unit")]
public class NavMenuTests : BunitContext
{
    [SetUp]
    public void SetUp()
    {
        var localizer = Substitute.For<IStringLocalizer<NavMenu>>();
        localizer["ShoppingAssistant"].Returns(new LocalizedString("ShoppingAssistant", "Shopping Assistant"));
        Services.Add(new ServiceDescriptor(typeof(IStringLocalizer<NavMenu>), localizer));
    }

    [Test]
    public void Render_ShouldDisplayNavigation()
    {
        // Arrange
        var cut = Render<NavMenu>();

        // Act
        var navigation = cut.Find("ul.nav");

        // Assert
        navigation.Should().NotBeNull();
    }

    [Test]
    public void Render_ShouldDisplayFourNavigationItems()
    {
        // Arrange
        var cut = Render<NavMenu>();

        // Act
        var items = cut.FindAll("li.nav-item");

        // Assert
        items.Should().HaveCount(4);
    }

    [Test]
    public void Render_ShouldDisplayNavigationWithoutToggler()
    {
        // Arrange
        var cut = Render<NavMenu>();

        // Act
        var togglers = cut.FindAll(".navbar-toggler");

        // Assert
        togglers.Should().BeEmpty();
    }

    [Test]
    public void Render_ShouldDisplayMealNavLink()
    {
        // Arrange
        var cut = Render<NavMenu>();

        // Act
        var navLinks = cut.FindAll("a.nav-link");
        var mealLink = navLinks.FirstOrDefault(link => string.Equals(link.GetAttribute("href"), "meal", StringComparison.Ordinal));

        // Assert
        mealLink.Should().NotBeNull();
        mealLink!.TextContent.Should().Contain("Meal");
        mealLink.GetAttribute("data-enhance-nav").Should().Be("false");
    }

    [Test]
    public void Render_ShouldDisplayRecipeNavLink()
    {
        // Arrange
        var cut = Render<NavMenu>();

        // Act
        var navLinks = cut.FindAll("a.nav-link");
        var recipeLink = navLinks.FirstOrDefault(link => string.Equals(link.GetAttribute("href"), "recipe", StringComparison.Ordinal));

        // Assert
        recipeLink.Should().NotBeNull();
        recipeLink!.TextContent.Should().Contain("Recipe");
        recipeLink.GetAttribute("data-enhance-nav").Should().Be("false");
    }

    [Test]
    public void Render_ShouldDisplayArticleNavLink()
    {
        // Arrange
        var cut = Render<NavMenu>();

        // Act
        var navLinks = cut.FindAll("a.nav-link");
        var articleLink = navLinks.FirstOrDefault(link => string.Equals(link.GetAttribute("href"), "article", StringComparison.Ordinal));

        // Assert
        articleLink.Should().NotBeNull();
        articleLink!.TextContent.Should().Contain("Article");
        articleLink.GetAttribute("data-enhance-nav").Should().Be("false");
    }

    [Test]
    public void Render_ShouldDisplayShoppingAssistantNavLink()
    {
        // Arrange
        var cut = Render<NavMenu>();

        // Act
        var navLinks = cut.FindAll("a.nav-link");
        var shoppingLink = navLinks.FirstOrDefault(link => string.Equals(link.GetAttribute("href"), "shopping", StringComparison.Ordinal));

        // Assert
        shoppingLink.Should().NotBeNull();
        shoppingLink!.TextContent.Should().Contain("Shopping Assistant");
        shoppingLink.GetAttribute("data-enhance-nav").Should().Be("false");
    }

    [Test]
    public void Render_ShouldDisplayNavigationWithoutCollapse()
    {
        // Arrange
        var cut = Render<NavMenu>();

        // Act
        var markup = cut.Markup;

        // Assert
        markup.Should().NotContain(@"class=""collapse");
        cut.FindAll("li.nav-item").Should().HaveCount(4);
    }

    [Test]
    public void Render_ShouldKeepAllLinksAvailableWithoutInteraction()
    {
        // Arrange
        var cut = Render<NavMenu>();
        var links = cut.FindAll("a.nav-link");

        // Assert
        links.Should().HaveCount(4);
        links.Should().OnlyContain(link => !string.IsNullOrWhiteSpace(link.GetAttribute("href")));
    }

    [Test]
    public void Render_ShouldHaveFourNavLinks()
    {
        // Arrange
        var cut = Render<NavMenu>();

        // Act
        var navLinks = cut.FindAll("a.nav-link");

        // Assert
        navLinks.Should().HaveCount(4);
    }

    [Test]
    public void Render_NavLinksContainIcons()
    {
        // Arrange
        var cut = Render<NavMenu>();

        // Act
        var spans = cut.FindAll(".icon");

        // Assert
        spans.Should().NotBeEmpty();
        spans.Should().HaveCountGreaterThanOrEqualTo(3);
    }

    [Test]
    public void Render_NavLinksShouldUseSemanticIcons()
    {
        // Arrange
        var cut = Render<NavMenu>();

        // Assert
        cut.Find("a[href='meal'] .icon").ClassName.Should().Contain("icon-utensils");
        cut.Find("a[href='recipe'] .icon").ClassName.Should().Contain("icon-cooking-pot");
        cut.Find("a[href='article'] .icon").ClassName.Should().Contain("icon-can");
        cut.Find("a[href='shopping'] .icon").ClassName.Should().Contain("icon-shopping-cart");
    }

    [Test]
    public void Render_ShoppingLinkShouldHaveCartIcon()
    {
        // Arrange
        var cut = Render<NavMenu>();

        // Act
        var markup = cut.Markup;

        // Assert
        markup.Should().Contain("icon-shopping-cart");
    }

    [Test]
    public void Render_NavigationLinksUseNavLinkClass()
    {
        // Arrange
        var cut = Render<NavMenu>();

        // Act
        var links = cut.FindAll("a.nav-link");

        // Assert
        links.Should().NotBeEmpty();
        links.Should().OnlyContain(link => link.ClassList.Contains("nav-link"));
    }
}

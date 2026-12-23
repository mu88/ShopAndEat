using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using NUnit.Framework;
using ShoppingAgent.Services;

namespace Tests.Integration.Build;

[TestFixture]
[Category("Integration")]
public partial class FrontendAssetContractTests
{
    [Test]
    public void LibManManifest_ShouldPinTheBootstrapAndLucideAssetsUsedByTheUi()
    {
        // Arrange
        var repositoryRoot = FindRepositoryRoot();
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(repositoryRoot, "libman.json")));
        var libraries = document.RootElement.GetProperty("libraries").EnumerateArray().ToList();

        // Act & Assert
        var bootstrapLibraries = libraries.Where(library =>
            library.GetProperty("library").GetString()!.StartsWith("bootstrap@", StringComparison.Ordinal));
        var lucideLibraries = libraries.Where(library =>
            library.GetProperty("library").GetString()!.StartsWith("lucide-static@", StringComparison.Ordinal));
        bootstrapLibraries.Should().ContainSingle();
        lucideLibraries.Should().ContainSingle();
        var bootstrapLibrary = bootstrapLibraries.Single();
        var lucideLibrary = lucideLibraries.Single();
        bootstrapLibrary.GetProperty("library").GetString().Should().MatchRegex(@"^bootstrap@\S+$");
        lucideLibrary.GetProperty("library").GetString().Should().MatchRegex(@"^lucide-static@\S+$");

        var manifest = document.RootElement.GetRawText();
        manifest.Should().Contain("bootstrap.bundle.min.js");
        manifest.Should().Contain("shopping-cart.svg");
        manifest.Should().Contain("hard-drive.svg");
        manifest.Should().Contain("circle-help.svg");
    }

    [Test]
    public void LucideCss_ShouldReferenceAFileForEveryIconAndEveryToolGroup()
    {
        // Arrange
        var repositoryRoot = FindRepositoryRoot();
        var lucideDirectory = Path.Combine(repositoryRoot, "ShopAndEat", "wwwroot", "css", "lucide");
        var css = File.ReadAllText(Path.Combine(repositoryRoot, "ShopAndEat", "wwwroot", "css", "lucide.css"));
        var referencedFiles = LucideFileRegex.Matches(css)
            .Select(match => match.Groups["file"].Value)
            .ToList();
        var toolNames = new[]
        {
            "search_products",
            "get_product_details",
            "add_to_cart",
            "remove_from_cart",
            "get_cart_contents",
            "navigate_to_cart",
            "save_preference",
            "delete_preference",
            "get_preferences",
            "verify_shopping_list",
            "request_clarification",
            "confirm_cart",
            "proceed_to_cart",
            "unknown_tool",
        };

        // Act & Assert
        referencedFiles.Should().NotBeEmpty();
        foreach (var file in referencedFiles)
        {
            File.Exists(Path.Combine(lucideDirectory, file)).Should().BeTrue(
                $"lucide.css references {file}");
        }

        var toolGroupIcons = toolNames
            .Select(toolName => IToolCallDispatcher.GetToolGroup(toolName).Icon)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        foreach (var icon in toolGroupIcons)
        {
            css.Should().Contain($".icon-{icon} ", $"the {icon} tool-group icon must have a CSS mapping");
            referencedFiles.Should().Contain($"{icon}.svg");
        }
    }

    [Test]
    public void SiteCss_ShouldThemeTableSuccessForLightAndDarkModes()
    {
        // Arrange
        var css = ReadSiteCss();

        // Act & Assert
        css.Should().Contain("--app-success-bg: #d4edda;");
        css.Should().Contain("--app-success-bg: #183b2b;");
        css.Should().Contain("--bs-table-bg: var(--app-success-bg);");
        css.Should().Contain("--bs-table-color: var(--app-success-text);");
        css.Should().Contain("table.table tr.table-success > td");
    }

    [Test]
    public void SiteCss_ShouldUseSafeAreaAsBottomNavigationPadding()
    {
        // Arrange
        var css = ReadSiteCss();
        var sidebarRule = SidebarRuleRegex.Match(css).Groups["body"].Value;

        // Act & Assert
        css.Should().Contain("--nav-offset-bottom: calc(var(--nav-bar-h) + var(--safe-bottom));");
        sidebarRule.Should().Contain("bottom: 0;");
        sidebarRule.Should().Contain("padding: 0 var(--safe-right) var(--safe-bottom) var(--safe-left);");
        sidebarRule.Should().NotContain("bottom: var(--safe-bottom);");
        sidebarRule.Should().NotContain("height: var(--nav-offset-bottom);");
    }

    private static string ReadSiteCss()
    {
        var repositoryRoot = FindRepositoryRoot();
        return File.ReadAllText(Path.Combine(repositoryRoot, "ShopAndEat", "wwwroot", "css", "site.css"));
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "ShopAndEat.slnx")))
        {
            directory = directory.Parent;
        }

        directory.Should().NotBeNull("the repository root containing ShopAndEat.slnx should be discoverable by walking up from the test output directory");
        return directory!.FullName;
    }

    [GeneratedRegex(@"url\('lucide/(?<file>[^']+)'\)", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex LucideFileRegex { get; }

    [GeneratedRegex(@"(?ms)^\.sidebar \{\r?\n(?<body>.*?^\})", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex SidebarRuleRegex { get; }
}

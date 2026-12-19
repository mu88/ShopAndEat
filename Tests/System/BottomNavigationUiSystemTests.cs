using System.Globalization;
using FluentAssertions;
using Microsoft.Playwright;
using NUnit.Framework;

namespace Tests.System;

[Category("System")]
public class BottomNavigationUiSystemTests
{
    private IPage? _page;

    [SetUp]
    public async Task Setup()
    {
        _page = await SystemTestsFixture.Browser.NewPageAsync(new()
        {
            ViewportSize = new ViewportSize
            {
                Width = 390,
                Height = 844,
            },
        });
    }

    [TearDown]
    public async Task Teardown()
    {
        if (_page != null)
        {
            await _page.CloseAsync();
        }
    }

    [TestCase(0)]
    [TestCase(48)]
    public async Task BottomNavigation_ShouldKeepControlsClearOfSafeArea(double safeBottom)
    {
        // Arrange
        await _page!.GotoAsync(SystemTestsFixture.AppInternalAddress.ToString());
        await _page.AddStyleTagAsync(new()
        {
            Content = $":root {{ --safe-bottom: {safeBottom.ToString(CultureInfo.InvariantCulture)}px !important; }}",
        });

        // Act
        var geometry = await _page.EvaluateAsync<double[]>(
            """
            () => {
                const sidebar = document.querySelector('.sidebar').getBoundingClientRect();
                const firstLink = document.querySelector('.sidebar .nav-item a').getBoundingClientRect();
                return [
                    sidebar.height,
                    window.innerHeight - sidebar.bottom,
                    firstLink.height,
                    parseFloat(getComputedStyle(document.querySelector('.sidebar')).paddingBottom)
                ];
            }
            """);

        // Assert
        geometry[0].Should().BeApproximately(geometry[2] + safeBottom, 0.1, "the total bar includes one control row and its safe area");
        geometry[1].Should().BeApproximately(0, 0.1, "the navigation background reaches the physical viewport edge");
        geometry[2].Should().BeGreaterThan(0, "the controls remain visible");
        geometry[3].Should().BeApproximately(safeBottom, 0.1, "safe-area space is applied below the controls");
    }

    [TestCase(768, 844, 60, 4)]
    [TestCase(992, 844, 250, 3)]
    [TestCase(844, 500, 60, 4)]
    public async Task Navigation_ShouldKeepResponsiveRailAndSidebarGeometry(
        int viewportWidth,
        int viewportHeight,
        double expectedNavigationWidth,
        double expectedLinkHeightRem)
    {
        // Arrange
        await _page!.SetViewportSizeAsync(viewportWidth, viewportHeight);
        await _page.GotoAsync(SystemTestsFixture.AppInternalAddress.ToString());
        await _page.AddStyleTagAsync(new()
        {
            Content = ":root { --safe-bottom: 48px !important; --safe-left: 0px !important; }",
        });

        // Act
        var geometry = await _page.EvaluateAsync<double[]>(
            """
            () => {
                const sidebar = document.querySelector('.sidebar').getBoundingClientRect();
                const main = document.querySelector('.main');
                const firstLink = document.querySelector('.sidebar .nav-item a').getBoundingClientRect();
                return [
                    sidebar.width,
                    sidebar.height,
                    parseFloat(getComputedStyle(main).marginLeft),
                    firstLink.height,
                    parseFloat(getComputedStyle(document.documentElement).fontSize)
                ];
            }
            """);

        // Assert
        geometry[0].Should().BeApproximately(expectedNavigationWidth, 0.1);
        geometry[1].Should().BeApproximately(viewportHeight, 0.1);
        geometry[2].Should().BeApproximately(expectedNavigationWidth, 0.1);
        geometry[3].Should().BeApproximately(expectedLinkHeightRem * geometry[4], 0.1);
    }
}

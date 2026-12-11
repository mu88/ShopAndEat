using System.Diagnostics.CodeAnalysis;
using System.Net;
using Microsoft.Extensions.Localization;
using ShoppingAgent.Resources;
using ShoppingAgent.Services;

namespace ShoppingAgent.Services.Concrete;

public class HtmlToolResultRenderer(IStringLocalizer<Messages> localizer) : IToolResultRenderer
{
    private const int MaxResultLength = 200;

    [SuppressMessage(
        "Style",
        "IDE0028:Use collection initializers",
        Justification = "Avoid C# 15 collection arguments until Stryker's Roslyn 5.12 release is validated: https://github.com/stryker-mutator/stryker-net/pull/4012")]
    private static readonly HashSet<string> _signalToolNames = new(StringComparer.Ordinal)
    {
        SignalToolNames.ConfirmCart,
        SignalToolNames.ProceedToCart,
    };

    // groupIcon/groupLabel originate from IToolCallDispatcher.GetToolGroup's fixed, developer-authored
    // switch expression (never from the LLM or scraped content).
    public string RenderToolGroupStart(string groupIcon, string groupLabel)
        => $"{Environment.NewLine}<details class=\"tool-group\"><summary><span class=\"icon icon-{groupIcon}\" aria-hidden=\"true\"></span> {WebUtility.HtmlEncode(groupLabel)}</summary>{Environment.NewLine}";

    public string RenderToolCallStart(string toolName, string formattedArgs)
    {
        if (_signalToolNames.Contains(toolName))
        {
            return string.Empty;
        }

        return $"<details class=\"tool-call\"><summary><span class=\"icon icon-wrench\" aria-hidden=\"true\"></span> {WebUtility.HtmlEncode(toolName)}({WebUtility.HtmlEncode(formattedArgs)})</summary>{Environment.NewLine}";
    }

    public string RenderToolResult(string toolName, string toolResult)
    {
        // Must mirror RenderToolCallStart's gating: signal tools never emitted an opening <details>,
        // so emitting the closing markup here too would produce mismatched/dangling HTML tags.
        if (_signalToolNames.Contains(toolName))
        {
            // "__phase:" sentinels are only ever produced by signal tools (see ToolCallDispatcher),
            // so this check is already fully covered by the _signalToolNames gate above. A non-signal
            // tool's genuine result must never be swallowed just because it happens to start with
            // "__phase:" - RenderToolCallStart already opened a <details> for it that needs closing.
            return string.Empty;
        }

        var encodedResult = WebUtility.HtmlEncode(Truncate(toolResult, MaxResultLength));
        return $"<div class=\"tool-result\"><span class=\"icon icon-check\" aria-hidden=\"true\"></span> {localizer["ToolResult", encodedResult]}</div></details>{Environment.NewLine}";
    }

    public string RenderToolGroupEnd()
        => $"</details>{Environment.NewLine}{Environment.NewLine}";

    private static string Truncate(string text, int maxLength)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
        {
            return text;
        }

        return text[..maxLength] + "...";
    }
}

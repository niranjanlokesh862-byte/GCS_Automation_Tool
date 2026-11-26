namespace GcsAutomation.AutomationWorker.PageObjects;

using GcsAutomation.Application.PreChecks;
using Microsoft.Playwright;

/// <summary>
/// Page Object for '? -> About -> Version'. Uses centrally configured selectors only.
/// </summary>
public sealed class AboutVersionPage
{
    public async Task<(bool Accessible, string? Version, string? Patch)> ReadVersionAsync(
        IPage page,
        PreCheckSelectorProfile selectors)
    {
        if (string.IsNullOrWhiteSpace(selectors.VersionTextSelector))
        {
            return (false, null, null);
        }

        if (!string.IsNullOrWhiteSpace(selectors.HelpMenuSelector))
        {
            var help = page.Locator(selectors.HelpMenuSelector).First;
            if (!await help.IsVisibleAsync()) return (false, null, null);
            await help.ClickAsync();
        }

        if (!string.IsNullOrWhiteSpace(selectors.AboutMenuSelector))
        {
            var about = page.Locator(selectors.AboutMenuSelector).First;
            if (!await about.IsVisibleAsync()) return (false, null, null);
            await about.ClickAsync();
        }

        var versionLocator = page.Locator(selectors.VersionTextSelector).First;
        if (!await versionLocator.IsVisibleAsync())
        {
            return (false, null, null);
        }

        var version = (await versionLocator.InnerTextAsync())?.Trim();
        string? patch = null;
        if (!string.IsNullOrWhiteSpace(selectors.PatchTextSelector))
        {
            var patchLocator = page.Locator(selectors.PatchTextSelector).First;
            if (await patchLocator.IsVisibleAsync())
            {
                patch = (await patchLocator.InnerTextAsync())?.Trim();
            }
        }

        return (!string.IsNullOrWhiteSpace(version), version, patch);
    }
}

/// <summary>
/// Page Object for 'Authoring -> RegLoader/Browser'. Uses centrally configured selectors only.
/// </summary>
public sealed class RegLoaderPage
{
    public async Task<(bool Accessible, string? QuarterRelease)> ReadChemAdvisorQuarterAsync(
        IPage page,
        PreCheckSelectorProfile selectors)
    {
        if (string.IsNullOrWhiteSpace(selectors.ChemAdvisorQuarterSelector))
        {
            return (false, null);
        }

        if (!string.IsNullOrWhiteSpace(selectors.RegLoaderNavSelector))
        {
            var nav = page.Locator(selectors.RegLoaderNavSelector).First;
            if (!await nav.IsVisibleAsync()) return (false, null);
            await nav.ClickAsync();
        }

        var quarterLocator = page.Locator(selectors.ChemAdvisorQuarterSelector).First;
        if (!await quarterLocator.IsVisibleAsync())
        {
            return (false, null);
        }

        var quarter = (await quarterLocator.InnerTextAsync())?.Trim();
        return (!string.IsNullOrWhiteSpace(quarter), quarter);
    }
}

/// <summary>
/// Page Object for 'Management -> Import/Export -> Import -> Subformat from GCS'.
/// </summary>
public sealed class SubformatFromGcsPage
{
    public async Task<(bool Accessible, IReadOnlyList<DiscoveredRegionEntryInput> Entries)> DiscoverRegionsAsync(
        IPage page,
        PreCheckSelectorProfile selectors)
    {
        if (string.IsNullOrWhiteSpace(selectors.SubformatRegionOptionSelector))
        {
            return (false, []);
        }

        if (!string.IsNullOrWhiteSpace(selectors.SubformatNavSelector))
        {
            var nav = page.Locator(selectors.SubformatNavSelector).First;
            if (!await nav.IsVisibleAsync()) return (false, []);
            await nav.ClickAsync();
        }

        var items = page.Locator(selectors.SubformatRegionOptionSelector);
        var count = await items.CountAsync();
        if (count == 0)
        {
            return (false, []);
        }

        var list = new List<DiscoveredRegionEntryInput>(count);
        for (var i = 0; i < count; i++)
        {
            var text = (await items.Nth(i).InnerTextAsync())?.Trim();
            if (!string.IsNullOrWhiteSpace(text))
            {
                list.Add(new DiscoveredRegionEntryInput("Subformat from GCS", text));
            }
        }

        return (list.Count > 0, list);
    }
}

/// <summary>
/// Page Object for 'Management -> Import/Export -> Import -> Rule Group from GCS'.
/// </summary>
public sealed class RuleGroupFromGcsPage
{
    public async Task<(bool Accessible, IReadOnlyList<DiscoveredRegionEntryInput> Entries)> DiscoverEntriesAsync(
        IPage page,
        PreCheckSelectorProfile selectors)
    {
        if (string.IsNullOrWhiteSpace(selectors.RuleGroupEntrySelector))
        {
            return (false, []);
        }

        if (!string.IsNullOrWhiteSpace(selectors.RuleGroupNavSelector))
        {
            var nav = page.Locator(selectors.RuleGroupNavSelector).First;
            if (!await nav.IsVisibleAsync()) return (false, []);
            await nav.ClickAsync();
        }

        var items = page.Locator(selectors.RuleGroupEntrySelector);
        var count = await items.CountAsync();
        if (count == 0)
        {
            return (false, []);
        }

        var list = new List<DiscoveredRegionEntryInput>(count);
        for (var i = 0; i < count; i++)
        {
            var text = (await items.Nth(i).InnerTextAsync())?.Trim();
            if (!string.IsNullOrWhiteSpace(text))
            {
                list.Add(new DiscoveredRegionEntryInput("Rule Group from GCS", text));
            }
        }

        return (list.Count > 0, list);
    }
}

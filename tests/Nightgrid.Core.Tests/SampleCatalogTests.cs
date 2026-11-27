using Nightgrid.Host.Samples;
using Xunit;

namespace Nightgrid.Core.Tests;

/// <summary>An example of testing app logic without Godot. Delete with the sample catalog.</summary>
public class SampleCatalogTests
{
    [Fact]
    public void SearchMatchesEveryWordInAnyCase()
    {
        Assert.Empty(SampleCatalog.Search("  "));
        Assert.Equal(["Aurora"], SampleCatalog.Search("aur").Select(i => i.Title));
        Assert.All(SampleCatalog.Search("alpha"), i => Assert.Equal("Alpha", i.Category));
        Assert.Equal(["Ember"], SampleCatalog.Search("ember alpha").Select(i => i.Title));
    }

    [Fact]
    public void SortsByTheChosenOrder()
    {
        Assert.Equal("Aurora", SampleCatalog.Sorted(SampleCatalog.Items, "title").First().Title);
        Assert.Equal(2023, SampleCatalog.Sorted(SampleCatalog.Items, "year").First().Year);
    }
}

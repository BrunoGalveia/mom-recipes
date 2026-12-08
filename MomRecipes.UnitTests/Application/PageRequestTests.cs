using MomRecipes.Application.Pagination;
using Xunit;

namespace MomRecipes.UnitTests.Application;

public sealed class PageRequestTests
{
    [Theory]
    [InlineData(1, 20, 0)]
    [InlineData(3, 10, 20)]
    [InlineData(2, 100, 100)]
    public void GetOffset_CalculatesTheOffset(int page, int pageSize, int offset)
    {
        var request = new PageRequest { Page = page, PageSize = pageSize };

        Assert.Equal(offset, request.GetOffset());
    }

    [Theory]
    [InlineData(0, 20, "Page")]
    [InlineData(1, 0, "PageSize")]
    [InlineData(1, 101, "PageSize")]
    [InlineData(int.MaxValue, 100, "Page")]
    public void GetOffset_RejectsInvalidPagination(int page, int pageSize, string parameter)
    {
        var request = new PageRequest { Page = page, PageSize = pageSize };

        Assert.Throws<ArgumentOutOfRangeException>(parameter, () => request.GetOffset());
    }
}

using ruoc.common.entity;
using Xunit;

namespace ruoc.tests;

public class PageQuery2Tests
{
	[Fact]
	public void Defaults_AreBounded()
	{
		Assert.Equal(1, PageQuery2.DEFAULT_PAGE_NUM);
		Assert.Equal(20, PageQuery2.DEFAULT_PAGE_SIZE);
		Assert.Equal(500, PageQuery2.MAX_PAGE_SIZE);
		Assert.True(PageQuery2.DEFAULT_PAGE_SIZE <= PageQuery2.MAX_PAGE_SIZE);
	}

	[Fact]
	public void Constructor_SetsPageAndSize()
	{
		var query = new PageQuery2(3, 50);

		Assert.Equal(3, query.PageNum);
		Assert.Equal(50, query.PageSize);
	}

	[Fact]
	public void ParameterlessConstructor_LeavesValuesNull()
	{
		var query = new PageQuery2();

		Assert.Null(query.PageNum);
		Assert.Null(query.PageSize);
		Assert.Null(query.OrderByColumn);
		Assert.Null(query.IsAsc);
	}
}

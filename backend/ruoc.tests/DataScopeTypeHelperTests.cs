using ruoc.common.db.datapermission;
using Xunit;

namespace ruoc.tests;

public class DataScopeTypeHelperTests
{
	[Theory]
	[InlineData("1", DataScopeType.All)]
	[InlineData("2", DataScopeType.Custom)]
	[InlineData("3", DataScopeType.Dept)]
	[InlineData("4", DataScopeType.DeptAndChild)]
	[InlineData("5", DataScopeType.Self)]
	[InlineData("6", DataScopeType.DeptAndChildOrSelf)]
	public void FindCode_ReturnsExpectedEnum(string code, DataScopeType expected)
	{
		Assert.Equal(expected, DataScopeTypeHelper.FindCode(code));
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("0")]
	[InlineData("7")]
	[InlineData("abc")]
	public void FindCode_ReturnsNullForInvalidCode(string code)
	{
		Assert.Null(DataScopeTypeHelper.FindCode(code));
	}
}

using ruoc.sys.bo;
using ruoc.sys.validation;
using Xunit;

namespace ruoc.tests;

public class BoValidationTests
{
	private static SysUserBo ValidUser() => new()
	{
		UserName = "zhangsan",
		NickName = "张三",
		Email = "zhangsan@example.com",
		PhoneNumber = "13800138000",
		Password = "123456",
		RoleIds = [1L]
	};

	[Fact]
	public void ValidateUser_AcceptsValidAdd()
	{
		Assert.Null(BoValidation.ValidateUser(ValidUser(), false));
	}

	[Theory]
	[InlineData("a")]
	[InlineData("")]
	[InlineData(null)]
	public void ValidateUser_RejectsInvalidUserName(string userName)
	{
		var user = ValidUser();
		user.UserName = userName;

		Assert.NotNull(BoValidation.ValidateUser(user, false));
	}

	[Fact]
	public void ValidateUser_RejectsInvalidEmailAndMobile()
	{
		var user = ValidUser();
		user.Email = "not-an-email";
		Assert.Equal("邮箱格式不正确", BoValidation.ValidateUser(user, false));

		user = ValidUser();
		user.PhoneNumber = "12345";
		Assert.Equal("手机号格式不正确", BoValidation.ValidateUser(user, false));
	}

	[Fact]
	public void ValidateUser_RequiresPasswordAndRoleOnAddOnly()
	{
		var user = ValidUser();
		user.Password = "";
		Assert.Equal("用户密码不能为空", BoValidation.ValidateUser(user, false));
		Assert.Null(BoValidation.ValidateUser(user, true));

		user = ValidUser();
		user.RoleIds = [];
		Assert.Equal("用户角色不能为空", BoValidation.ValidateUser(user, false));
		Assert.Null(BoValidation.ValidateUser(user, true));
	}

	[Fact]
	public void ValidateDictType_ChecksPatternAndRequired()
	{
		Assert.Null(BoValidation.ValidateDictType(new SysDictTypeBo { DictName = "性别", DictType = "sys_user_gender" }));
		Assert.NotNull(BoValidation.ValidateDictType(new SysDictTypeBo { DictName = "性别", DictType = "Sys-Gender" }));
		Assert.NotNull(BoValidation.ValidateDictType(new SysDictTypeBo { DictName = "", DictType = "sys" }));
	}

	[Fact]
	public void ValidateMenu_ChecksPermsPatternAndRequired()
	{
		Assert.Null(BoValidation.ValidateMenu(new SysMenuBo
		{
			MenuName = "用户管理",
			MenuType = "C",
			OrderNum = 1,
			Perms = "system:user:list"
		}));
		Assert.NotNull(BoValidation.ValidateMenu(new SysMenuBo
		{
			MenuName = "用户管理",
			MenuType = "C",
			OrderNum = 1,
			Perms = "system:user:list;drop"
		}));
		Assert.NotNull(BoValidation.ValidateMenu(new SysMenuBo { MenuName = "菜单", MenuType = "C" }));
	}

	[Fact]
	public void ValidateRoleAndPost_CheckRequiredAndLength()
	{
		Assert.Null(BoValidation.ValidateRole(new SysRoleBo { RoleName = "管理员", RoleKey = "admin", RoleSort = 1 }));
		Assert.NotNull(BoValidation.ValidateRole(new SysRoleBo { RoleName = "管理员", RoleKey = "admin" }));

		Assert.Null(BoValidation.ValidatePost(new SysPostBo { PostName = "开发", PostCode = "dev", PostSort = 1 }));
		Assert.NotNull(BoValidation.ValidatePost(new SysPostBo { PostName = "开发", PostCode = "", PostSort = 1 }));
	}

	[Fact]
	public void ValidateProfileAndPassword()
	{
		Assert.Null(BoValidation.ValidateProfile(new SysUserProfileBo { NickName = "张三", Email = "a@b.com", PhoneNumber = "13800138000" }));
		Assert.NotNull(BoValidation.ValidateProfile(new SysUserProfileBo { PhoneNumber = "110" }));
		Assert.Null(BoValidation.ValidatePassword(new SysUserPasswordBo { OldPassword = "old", NewPassword = "new" }));
		Assert.NotNull(BoValidation.ValidatePassword(new SysUserPasswordBo { OldPassword = "old" }));
	}
}

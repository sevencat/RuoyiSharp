using System.Text;
using ruoc.config.impl;
using ruoc.config.properties;
using Xunit;

namespace ruoc.tests;

public class LocalOssClientTests : IDisposable
{
	private readonly string _root = Path.Combine(Path.GetTempPath(), "ruoc-oss-tests-" + Guid.NewGuid().ToString("N"));

	public LocalOssClientTests()
	{
		Directory.CreateDirectory(_root);
	}

	public void Dispose()
	{
		if (Directory.Exists(_root))
		{
			Directory.Delete(_root, recursive: true);
		}
	}

	[Fact]
	public async Task SaveAsync_WorksWhenRootHasTrailingSeparator()
	{
		// 回归：根目录尾部带分隔符时，旧的路径越界判断会拼出双分隔符导致所有上传失败
		var config = new MyOssConfig
		{
			Root = _root + Path.DirectorySeparatorChar,
			Url = "http://localhost:7050/upload/"
		};
		var client = new LocalOssClient(config);

		var saved = await client.SaveAsync(new MemoryStream(Encoding.UTF8.GetBytes("hello")), "a.txt");

		Assert.StartsWith("http://localhost:7050/upload/", saved.Url);
		Assert.EndsWith(".txt", saved.ObjectName);
		var path = Path.Combine(_root, saved.ObjectName.Replace('/', Path.DirectorySeparatorChar));
		Assert.True(File.Exists(path));
		Assert.Equal("hello", await File.ReadAllTextAsync(path));
	}

	[Fact]
	public async Task DeleteAsync_RemovesSavedFile_AndIsIdempotent()
	{
		var config = new MyOssConfig { Root = _root, Url = "/upload" };
		var client = new LocalOssClient(config);
		var saved = await client.SaveAsync(new MemoryStream(Encoding.UTF8.GetBytes("data")), "b.txt");

		await client.DeleteAsync(saved.ObjectName);
		var path = Path.Combine(_root, saved.ObjectName.Replace('/', Path.DirectorySeparatorChar));
		Assert.False(File.Exists(path));

		// 对象不存在也视为删除成功
		await client.DeleteAsync(saved.ObjectName);
	}

	[Theory]
	[InlineData("../outside.txt")]
	[InlineData("..\\outside.txt")]
	[InlineData("")]
	public async Task ResolveObjectPath_RejectsTraversalOrBlank(string objectName)
	{
		var config = new MyOssConfig { Root = _root, Url = "/upload" };
		var client = new LocalOssClient(config);

		await Assert.ThrowsAsync<ArgumentException>(() => client.DeleteAsync(objectName));
	}
}

using ruoc.common.db.util;
using Xunit;

namespace ruoc.tests;

public class SnowflakeIdWorkerTests
{
	[Fact]
	public void NextId_GeneratesUniquePositiveIds()
	{
		var worker = new SnowflakeIdWorker(1, 1);
		var ids = new HashSet<long>();
		for (var i = 0; i < 1000; i++)
		{
			var id = worker.NextId();
			Assert.True(id > 0);
			Assert.True(ids.Add(id), $"重复 ID: {id}");
		}

		Assert.Equal(1000, ids.Count);
	}

	[Theory]
	[InlineData(-1, 0)]
	[InlineData(32, 0)]
	[InlineData(0, -1)]
	[InlineData(0, 32)]
	public void Constructor_RejectsOutOfRangeWorkerOrDatacenter(long workerId, long datacenterId)
	{
		Assert.Throws<ArgumentException>(() => new SnowflakeIdWorker(workerId, datacenterId));
	}
}

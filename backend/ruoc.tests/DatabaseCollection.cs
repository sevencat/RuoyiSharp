using Xunit;

namespace ruoc.tests;

/// <summary>
/// 数据库集成测试集合：共享同一个 <see cref="BackendIntegrationFixture"/> 实例，
/// 避免多个测试类并发清空同一个 PostgreSQL 测试库；同时禁用集合内并行。
/// </summary>
[CollectionDefinition("Database", DisableParallelization = true)]
public sealed class DatabaseCollection : ICollectionFixture<BackendIntegrationFixture>
{
}

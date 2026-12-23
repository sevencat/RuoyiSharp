### admin 主要是整个框架的装配工作

使用 SharpBoot（DryIoc 后端）做 DI，会扫描程序集内的 `[Component]` / `[Bean]` 等注解完成注册。

一部分注册移到了 AppModule，请求管道也放在里面；工厂类放在 config 目录下面；demo 目录是测试用的。

#### minio

minio 封装里 endpoint 和 url 可以不一致（内部问题），也解决了通过路径访问的设置，具体参考 `MyOssConfig` / `LocalOssClient` 的写法。

### sys 主要是系统模块

### common 通用模块，基础组件

### 不同模块之间互相调用的话，抽象出一个 api 比如 ruoc.sys.api，把数据库定义和需要暴露给外部的接口在这里体现。

### 缓存统一经 `ICacheClient`（抽象在 `ruoc.common.cache`，实现在 `ruoc.admin.config.impl`）：对象缓存（`GetAsync<T>` / `SetAsync<T>`，承载登录态、验证码、SSE 票据）由宿主组合 FusionCache 提供 L1 + 可选 L2 与 FailSafe/熔断/超时；命令级操作（计数、集合、监控）走 Redis 或内存实现。Redis 可用时走 `RedisCacheClient` 并挂载 FusionCache L2；未配置 `cache:redisurl` 或连接失败时自动退化为 `MemoryCacheClient`，FusionCache 仅用本地 L1。`ruoc.sys` 只依赖 `ICacheClient`，不直接依赖 FusionCache。

### todo

后面把一些私有配置项放到 .env 文件（可参考 `.env.example`）。

### admin 主要是整个框架的装配工作

使用 SharpBoot（DryIoc 后端）做 DI，会扫描程序集内的 `[Component]` / `[Bean]` 等注解完成注册。

一部分注册移到了 AppModule，请求管道也放在里面；工厂类放在 config 目录下面；demo 目录是测试用的。

#### minio

minio 封装里 endpoint 和 url 可以不一致（内部问题），也解决了通过路径访问的设置，具体参考 `MyOssConfig` / `LocalOssClient` 的写法。

### sys 主要是系统模块

### common 通用模块，基础组件

### 不同模块之间互相调用的话，抽象出一个 api 比如 ruoc.sys.api，把数据库定义和需要暴露给外部的接口在这里体现。

### 缓存使用 FusionCache + Redis（FreeRedis），如果以后需要可以替换为其他分布式缓存实现。

### todo

后面把一些私有配置项放到 .env 文件（可参考 `.env.example`）。

# RuoyiSharp

基于 .NET 10 + SharpBoot 的后端与 Vue 3 + Quasar 的前端管理系统。

## 目录结构

```
backend/
  ruoc.sln                 解决方案
  ruoc.admin/              Web 宿主：依赖注入装配、配置、中间件、示例模块
  ruoc.common/             通用模块：实体、AOP、数据权限、异常、工具等
  ruoc.sys/                系统模块：用户 / 角色 / 菜单 / 部门 / 字典 / 日志 / 消息 / OSS 等
frontend/                  Quasar + vxe-table + Element Plus 前端
docs/code-review.md        代码评审问题清单
```

## 本地运行

后端（SQLite 默认库文件位于可执行目录，首次启动自动建表并写入基础数据）：

```bash
cd backend/ruoc.admin
copy .env.example .env    # 按需修改数据库、缓存与上传目录配置
dotnet run
```

前端（Vite 开发代理把 `/api` 与 `/upload` 转发到 `http://localhost:7050`）：

```bash
cd frontend
pnpm install
pnpm dev                  # http://localhost:9000
```

## 配置说明

- 后端配置来自 `backend/ruoc.admin/appsettings.json` 与 `.env`（`.env` 不入库，可参考 `.env.example`）。
- 默认使用 SQLite；切换 MySQL 时把 `db:type` 改为 `mysql` 并配置 `db:url`；切换 PostgreSQL 时改为 `pgsql` 并配置 `db:url`（支持 `postgresql://user:pass@host:port/db` URI 或 `Host=...;Database=...` 形式，库名省略时默认 `ruoc`）。
- Redis 通过 `cache:redisurl` 配置，用于 FusionCache 二级缓存、在线会话与密码错误计数；未配置或连接失败时自动退化为进程内内存缓存（重启后丢失、多实例不共享）。
- 文件上传通过 `oss:root` 指定存储根目录，`oss:url` 指定访问前缀（默认同源 `/upload`）。

## 构建检查

```bash
dotnet build backend/ruoc.sln
dotnet test backend/ruoc.tests/ruoc.tests.csproj
cd frontend && pnpm type-check && pnpm build
```

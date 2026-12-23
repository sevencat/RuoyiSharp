# 代码评审问题清单（2026-12-15）

本清单汇总对 `backend`（ruoc.admin / ruoc.common / ruoc.sys）与 `frontend` 的通读结论。

状态说明：`[x]` 已处理；`[ ]` 待处理/部分处理（备注里写明已完成与剩余项）。

## 一、高优先级：安全与正确性问题

### 第一批（已修复）

- [x] **1. 逻辑删除过滤缺失，已删除用户仍可能登录 / 占用唯一性校验**
  - `LoginService.login` 只按 `UserName` 查询，未过滤 `DelFlag`，禁用/删除账号（`del_flag='1'`）只要密码未变仍可登录。
  - `SysUserService.SelectUserById / SelectUserByUserName / CheckUserNameUnique / CheckPhoneUnique / CheckEmailUnique / CheckUserDataScope` 同样未带 `DelFlag == NORMAL`。
  - 处理：在以上查询统一补齐 `DelFlag == SystemConstants.NORMAL`。

- [x] **2. 禁用 / 删除 / 改密 / 改权限后在线 token 与权限缓存不失效**
  - `LoginUser`（含 `MenuPermission` / `RolePermission` / `Roles`）按 token 缓存 1 天；管理端变更用户状态、密码、角色、角色菜单/数据权限、菜单后，旧 token 与旧权限仍有效。
  - 处理：新增按用户踢出在线会话（清理 FusionCache token 缓存并 `SseManager.KickOffAll`）的逻辑，覆盖：
    - 用户侧：`UpdateUser`、`DeleteUserByIds`、`ResetUserPwd`、`UpdateUserStatus(禁用)`、`InsertUserAuth`；
    - 角色侧：`UpdateRoleBaseInfo`、`UpdateRolePermission`、`UpdateRoleStatus`、`DeleteAuthUser`、`DeleteAuthUsers`、`InsertAuthUsers`；
    - 菜单侧：菜单新增/修改/删除后踢出全部在线会话（菜单权限可能影响所有角色）。

- [x] **3. 权限 / 数据权限存在 fail-open 分支，部门祖先串子串匹配会误判**
  - `SaCheckPermissionAttribute` / `SaCheckRoleAttribute`：`filterFunc.Value == null` 时直接放行 → 改为返回无权限。
  - `DataPermissionHelper.ShouldFilter` 与 `DataPermissionFilter.BuildPredicate`：非超管但无角色、或角色数据范围无法识别时返回 `1 = 1` 放行 → 改为 fail-closed（返回恒假条件）。
  - `SysDataScopeService.IsDeptOrChild`、`SysDeptService.Private.IsInAncestors` 使用 `$"{ancestors},".Contains($"{deptId},")` 子串判断，ID 互为后缀时会误匹配 → 改为按逗号拆分后精确比较。

- [x] **4. 上传缺少扩展名白名单、`LocalOssClient` 根目录尾斜杠导致越界判断失效**
  - `LocalOssClient.ResolveObjectPath`：`EffectiveRoot` 带尾斜杠时与 `Path.DirectorySeparatorChar` 拼出双斜杠，`StartsWith` 恒为 false；Windows 路径比较未忽略大小写。
  - 上传可传任意扩展名（如 `.html` / `.svg`）并在同源 `/upload` 下静态访问，存在存储型 XSS 风险；且“先写文件再插库”“先删文件再删库”存在不一致风险。
  - 处理：扩展名白名单（`oss:allowedExtensions` 可配置，默认图片/文档/压缩包/音视频），先校验后保存；插库失败清理已保存文件；删除改为先删库再删文件并容错；修复根路径归一化与比较方式。

- [x] **5. 操作日志敏感信息外泄、未登录接口空引用、字典接口误写日志、登录页硬编码演示账号**
  - `OperLogWorker` 序列化请求参数与 URL 时仅排除 password 类字段，`clientSecret`、`token` 等明文入库；在线用户强退接口把 token 放在路由里写入 `oper_url`。
    - 处理：`EXCLUDE_PROPERTIES` 增加 `clientSecret`、`token`、`accessToken`、`authorization`、`secret`；`oper_url` 对 32 位以上十六进制 token 片段做掩码。
  - `SysMessageController.GetBox`、`SysMessageController.SseConnect`、`SysSocialController.List`、`SysMenuController` 多处 `(await LoginHelper.GetLoginUid()).Value` / `lu.UserId.Value`，未登录或 token 失效时抛 `NullReferenceException` 并被全局异常中间件回显给前端 → 补充空值判断，统一返回未登录提示/401。
  - `SysDictDataController.DictType`（`GET type/{dictType}`）误挂 `[Log("字典数据", BusinessTypeEnum.Insert)]`，每次前端取字典都写操作日志 → 移除。
  - 登录页硬编码展示并可一键填入 `admin / admin123` → 移除演示账号区域与预填逻辑。

### 其它高优先级

- [x] **6. 异常信息直接回显给前端**：`GlobalExceptionMiddleware` 未处理异常已改为返回通用提示「系统异常，请稍后重试」，异常详情只记服务端日志。
- [x] **7. 生产凭据与配置泄露风险**
  - 已完成：密码错误计数增加 10 分钟 TTL；按需求数据库初始化时打印超级管理员账号与初始密码，方便首次部署；SSE 改为短期票据认证（前端先 `POST /api/resource/message/ticket` 获取票据，SSE 连接用 `?ticket=`，登录 token 不再出现在 URL/访问日志中）；密码错误计数改为缓存客户端的 `INCR` + `EXPIRE` 原子累加（Redis 模式走 Redis 原生命令，内存退化模式走进程内锁），并统一通过 `ICacheClient` 读写；种子客户端密钥改为强口令（`pc` → `Pc#2026!aB9xQm2s`，`app` → `App#2026!zR7kTn4w`），并同步更新 `ClientId` 为新的 md5 值与前端 `.env` 中的 `VITE_APP_CLIENT_ID`；`appsettings.json` 默认关闭验证码（用户确认没问题）。
- [x] **8. 登录态校验覆盖面**
  - 已完成：管理端写操作主动失效 token/SSE；登录/登录日志的设备类型从 `sys_client.device_type` 解析；`LoginService.GetLoginUser` / `GetLoginUserByToken` 每次读取缓存后校验账号当前 `Status`/`DelFlag`（Redis `global:user_status:{userId}` 缓存 60 秒，管理端修改/删除用户时清理该缓存，失效则立即移除 token 与在线索引）；在线会话改为 Redis Set `global:online_tokens` 独立索引（登录加入、登出/踢出/过期移除），不再扫描 Redis key。
- [x] **9. `SysUserController.getInfo` 未忽略数据权限**：已改为与 `SysProfileController` 一致，使用 `DataPermissionHelper.IgnoreAsync`。

## 二、中优先级：功能缺陷与性能隐患

- [x] **1. 接口权限/日志/死代码**
  - `SysUserController.importTemplate` 已补 `[SaCheckPermission("system:user:import")]`。
  - 无调用方的 `SysPermissionService` 已删除，并从 `LoginService` 构造函数移除未使用注入；其余未使用注入/变量清理见 2.10。
- [x] **2. `FSqlExt.UseTransactionAsync<TResult>(Func<IFreeSql, Task>)` 未提交事务**：已改为无泛型参数重载并补 `uow.Commit()`。
- [x] **3. 分页缺少上限与排序字段校验**：`PageQuery2.DEFAULT_PAGE_SIZE` 改为 20，新增 `MAX_PAGE_SIZE = 500`；`ToPage` 归一化页码/页大小并校验 `OrderByColumn` 为实体公开属性。
- [x] **4. 日期范围查询漏掉结束当天**：6 处 `el-date-picker` 均补 `:default-time="[00:00:00, 23:59:59]"`。
- [x] **5. MySQL 字符集配置与代码假设冲突**：`DbMysqlConfig` 改为 `CharacterSet = "utf8mb4"`。
- [x] **6. 缓存配置与部署配置**
  - `CacheConfig` 通过 `ICacheClient`（`ruoc.common.cache`）抽象缓存客户端：配置 `cache:redisurl` 且 `Ping()` 成功时走 `RedisCacheClient` 并挂载 FusionCache L2；未配置或连接失败时自动退化为 `MemoryCacheClient`（进程内、重启丢失、多实例不共享），FusionCache 仅用本地 L1，并启用 FailSafe / 熔断 / 分布式缓存超时。`LoginService` / `SysUserOnlineService` / `CacheController` 统一注入 `ICacheClient`，无 Redis 时登录、在线会话、密码错误计数与缓存监控均可正常工作。
  - `appsettings.json` 的 `oss.url` 改为相对路径 `/upload`，开发代理补充 `/upload`；新增 `backend/ruoc.admin/.env.example` 与根目录 `README.md`。
- [x] **7. 在线用户监控使用 Redis `KEYS`**：`SysUserOnlineService.GetOnlineSessions` 已改用 FreeRedis `Scan(pattern, 500, null)` 增量扫描。
- [x] **8. SSE 实现并发与连接管理隐患（单实例部分已修复）**
  - 已完成：`SseManager` 为每个连接封装写入锁串行化写入；增加 15 秒心跳注释行；`KickOff/KickOffAll` 通过取消信号唤醒 `RegisterClientAsync` 并统一释放；移除前端 `push.ts` 中后端不支持 WebSocket 分支。
  - 不处理（用户确认）：多实例 SSE 广播。`_onlineUsers` 为进程内内存，单实例下工作正常；若后续需要跨实例广播不会走 SSE 方案，此处不再考虑多实例转发。
- [x] **9. 请求模型校验缺失**
  - 已完成：新增 `ruoc.sys/validation/BoValidation.cs` 统一校验（用户、部门、角色、岗位、菜单、公告、参数、字典数据/类型、客户端、个人资料、修改密码），覆盖必填、长度、邮箱/手机号/字典类型/权限标识格式；控制器写入接口统一调用；`AppModule` 配置 `InvalidModelStateResponseFactory`，模型绑定失败统一返回 R 结构。
- [ ] **10. 其它实现问题**
  - [x] `LoginVo.expireqIn` 拼写错误 → 已改为 `ExpireIn`（JSON 名保持 `expire_in`）。
  - [x] `LongToStringConverter` 范围收紧：仅超出 JavaScript 安全整数（±2^53-1）的雪花 ID 输出为字符串，其他 long（计数、排序、时间戳、超时秒数等）保持数字类型；补充了单元测试。
  - [x] 定向消息与消息盒子性能：新增 `sys_message_receiver` 关联表（`TSysMessageReceiver`，索引 `(UserId, MessageId)`），`PushPayloadDTO.TargetUserIds` + `PublishToUsers` 支持定向消息，推送按目标用户发送；消息盒子查询改为 JOIN 关联表（不再 LIKE 扫描 `send_user_ids`），三类消息并行查询；`DeleteByRefIds` 同事务清理关联行；已有库启动时自动建表并从旧 `send_user_ids` 回填接收人数据；`sys_message.send_user_ids` 保留兼容写入。
  - [x] 过时注释已更新：`SysNoticeController` / `SysMessageService` 的 SSE 说明、`MenuService` 等数据权限说明、`SysLoginInfoService` 设备类型说明，以及角色控制器中“无事件总线”的旧注释。
  - [x] `SysDbInitializer` 已有库始终自动同步 `sys_message` / `sys_message_receiver` 结构（不再要求 `sys_message` 已存在）；`DiscoverEntityTypes` 排除 `ruoc.demo.*`，demo 的 `TTestDemo/TTestTree` 不再进入生产建表；其它表结构变更仍需手工处理。
  - [x] 编译警告：`SseManager.cs` nullable 注解、未使用注入 `postService`/`sysPermissionService`、未使用 `ex` 已清理，当前后端构建 0 警告 0 错误。

## 三、前端与工程卫生

- [x] **1. HTTP 401 处理链路断层**：`SaCheckPermissionAttribute` / `SaCheckRoleAttribute` 区分未登录返回 HTTP 401、无权限返回 HTTP 403；前端 `request.ts` 抽出 `showReloginDialog`，在 error 拦截器识别 401 后弹出重新登录提示。
- [x] **2. 前端残留无后端端点的 API**：移除 `api/login.ts` 的 `register`、`callback` 与登出时调用不存在的 `/resource/message/close`；删除 `api/system/social/auth.ts`。
- [x] **3. 布局初始化缺少异常处理**：`layout/index.vue` 的 `initMessageBox()` 已加 catch，失败仅告警并继续初始化 SSE。
- [x] **4. 重命名与旧路径残留**：`frontend/package.json` 改为 `ruoc-quasar`；`frontend/README.md`、`vite.config.ts`、`router/index.ts`、`backend/ruoc.admin/readme.md` 已更新为 `ruoc` / SharpBoot 现状及已启用的 SPA 回退说明。
- [ ] **5. 仓库卫生（按用户要求保留 `frontendold/`）**
  - 已完成：新增根目录 `README.md`、`backend/ruoc.admin/.env.example`；`.gitignore` 增加 `*.db`、`www/`。
  - 按用户要求：`frontendold/` 不动。
- [x] **6. 缺少测试与 CI**：新增 `backend/ruoc.tests`（xunit，48 个用例覆盖 Excel 字典转换、数据权限枚举、分页默认值、long 字符串转换范围、雪花 ID、OSS 路径与上传/删除回归、BO 统一校验），并新增 `.github/workflows/ci.yml` 执行 `dotnet build`、`dotnet test` 与 `pnpm type-check`。
  - 待补充：登录/权限/用户 CRUD 的集成测试。
- [ ] **7. `launchSettings.json` 的 `applicationUrl` 带了 `/scalar` 路径**：按用户要求该文件不动。
- [x] **8. 命名空间与目录不一致**：`backend/ruoc.common/ioc/IocFactory.cs` 已移动到 `backend/ruoc.common/IocFactory.cs`，与命名空间 `ruoc.common` 对应。

## 四、复查发现的新问题

- [x] **1. SSE 票据 5 分钟过期，EventSource 自动重连会失效**
  - 已处理：票据有效期 `SseTicketExpire` 与登录 token 一致（1 天），断线自动重连复用同一票据不再 401；票据解析仍会校验登录态是否仍有效。

- [x] **2. `SysDbInitializer` 对“有用户数据但没有 message 表”的旧库不会建消息表**
  - 已处理：`EnsureSchemaForExistingDb` 去掉 `ExistsTable("sys_message")` 提前返回，始终幂等同步 `sys_message` 与 `sys_message_receiver` 并回填接收人。

- [x] **3. 在线会话索引升级过渡期**
  - 不处理（用户确认）：没有老系统，无需考虑升级过渡期。

- [x] **4. `PublishToUsers` 传空列表会退化为全局广播**
  - 已处理：`PublishToUsers` 对空接收人直接返回原 payload，不落库、不推送，避免落入全局广播分支。

- [x] **5. `BoValidation` 严格校验对历史脏数据的兼容**
  - 已确认：不做历史脏数据兼容，保持当前的严格校验（昵称必填、手机号/邮箱格式、排序值必填等）。

- [x] **6. `LongToStringConverter` 行为变化兼容性检查**
  - 已检查前端：受影响的 long 字段（`loginTime`、`timestamp`、`activeTimeout`、`timeout`、`expireIn` 等）前端类型均为 `number` 或 `number | string`，`parseTime` 支持数字与字符串，`NoticeBox`/`store/notice` 也按值使用，无 `=== '...'` 之类的字符串假设；雪花 ID 仍为字符串。无需调整。

- [x] **7. 登录/权限/用户 CRUD 集成测试**
  - 已新增 `backend/ruoc.tests/BackendIntegrationFixture.cs` 与 `BackendIntegrationTests.cs`：使用临时 SQLite 真实建表 + 种子数据与缓存客户端（本地 Redis 可用时走 Redis，否则自动退化为 `MemoryCacheClient`，亦可通过 `CreateMemory()` 强制内存模式），覆盖管理员登录与超级权限、错误密码原子计数与清零、连续失败锁定与解锁、停用后 token 失效与登录拦截、角色菜单决定权限/角色校验、取消角色后旧会话失效、用户增删改查（含逻辑删除、用户名复用、重置密码旧 token 失效）以及无 Redis 的内存回退流程；另有 `CacheConfigTests` / `MemoryCacheClientTests` 覆盖退化选择与内存实现行为。无 Redis 时测试不再跳过。
  - 已新增 `DatabaseTests.cs`（与集成测试共享 `Database` 集合 fixture）覆盖空库建表与种子数据、幂等初始化、`WhereLike`/`WhereTimeRange`/`WhereHasTextEq`/`WhereNotNullEq`/`ToPage` 跨库查询工具、同步与异步事务提交回滚、雪花主键与审计字段、身份列自增、布尔列、长文本列、`find_in_set` 精确拆分语义；通过环境变量 `RUOC_TEST_DB_TYPE=pgsql` 可将同一套用例切到 PostgreSQL 测试库（默认 `ruoc_test`，可用 `RUOC_TEST_PG_URL` 覆盖），SQLite 与 PostgreSQL 两种模式当前 79 个测试全部通过。
  - 借由 PG 测试发现并修复：`TSysNotice.NoticeContent`、`TSysMessage.Content`、`TSysMessage.DataJson` 未声明类型，FreeSql 在 PG 下默认建为 `varchar(255)`，已显式标注 `DbType = "text"` 以与 SQLite/MySQL 一致。
  - 数据库对象标识符全小写约定：业务实体 20 张表的表名、列名、索引名均为小写（Quartz 的 `qrtz_*` 与 QuartzBox 的 `quartz_box_execution` 由各自组件管理、不纳入），`BusinessDatabaseIdentifiers_AreAllLowercase` 同时校验实体特性声明与库中实际对象名，防止后续新增实体破坏约定。
  - 从 HubWMS 移植 `FSqlExt` 的 `ApplyUserSort` / `SupportsRowLock` / `ForUpdateIfSupported`：11 个分页 `Build*Query` 增加 `PageQuery2` 参数并在默认排序前调用 `ApplyUserSort`，使用户点列排序优先于默认排序；`ApplyUserSort_TakesPrecedenceOverDefaultOrder` 与 `SupportsRowLock_And_ForUpdateIfSupported` 覆盖新行为。

- [ ] **8. 其它既有待办**：`frontendold/` 保留、`launchSettings.json` 不动（按用户要求）。

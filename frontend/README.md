# sevencat.ruoyi.web.quasar 部署说明

Quasar + vxe-table + Element Plus 混合方案的前端工程，替代原 `sevencat.ruoyi.web`。
后端 `sevencat.ruoyi` 无需任何改动即可直接运行。

---

## 一、技术栈

| 层 | 选型 | 说明 |
|---|---|---|
| 框架 | Vue 3.5 + Quasar 2.36 | 布局、按钮、通知、抽屉等 |
| 表格 | vxe-table 4.20 | 26 个数据表格，原生全高滚动 |
| 表单/弹窗 | Element Plus 2.14 | 保留表单校验、树选择、上传、日期范围 |
| 构建 | Vite 8 + UnoCSS | |
| 路由 | vue-router 5（**hash 模式**） | 后端无 SPA 回退，hash 可直接深链刷 |

---

## 二、开发环境

```bash
cd F:\github\ruoyi\sevencat.ruoyi.web.quasar
pnpm install
pnpm dev          # http://localhost:9000
```

开发代理（`vite.config.ts`）：

```
/api  ->  http://localhost:7050/api
```

`/api` 前缀会被剥掉，所以最终请求形如 `http://localhost:7050/api/system/user`，
与后端控制器路由完全一致。

后端启动：

```bash
cd F:\github\ruoyi\sevencat.ruoyi\sevencat.ruoyi.admin
dotnet run --no-launch-profile     # 监听 http://*:7050
```

依赖：MySQL `127.0.0.1:3307`、Redis `127.0.0.1:6379`（见 `appsettings.json` 与 `.env`）。
空库首次启动会自动建表并写入基础数据。

---

## 三、生产构建与部署

```bash
pnpm build        # 产物在 dist/
```

构建产物约 6MB（含 Element Plus + vxe-table 样式）。

### 部署到后端静态目录

后端只从**可执行文件同级的 `www` 目录**托管静态文件（`AppModule.cs` 中 `Path.Combine(exeDir, "www")`）。
Debug 运行时的路径示例：

```
sevencat.ruoyi\sevencat.ruoyi.admin\bin\Debug\net10.0\www\
```

把 `dist` 内容复制进去即可：

```powershell
Copy-Item "sevencat.ruoyi.web.quasar\dist\*" `
          "sevencat.ruoyi\sevencat.ruoyi.admin\bin\Debug\net10.0\www\" -Recurse -Force
```

然后访问 `http://localhost:7050/` 即可（与 API 同源，无需额外配置代理或跨域）。

### 部署到 nginx / IIS

把 `dist` 内容放到站点根目录。因为是 hash 路由，**不需要**配置 `try_files` 回退，直接托管静态文件即可。

---

## 四、路由模式：为什么用 hash

后端 `AppModule.cs` 里的 SPA 回退 `MapFallbackToFile` 是**注释状态**，即刷新 `/system/user`
这类 history 路径会 404。hash 模式（`/#/system/user`）完全不依赖服务端重写，零改动可用。

如需改为 history：

1. `src/router/index.ts`：`createWebHashHistory` → `createWebHistory`
2. `sevencat.ruoyi.admin/AppModule.cs`：放开
   ```csharp
   app.MapFallbackToFile("{*path:nonfile}", "index.html", wwwOptions);
   ```
   注意要放在 `MapControllers` / `MapOpenApi` / `MapQuartzBox` **之后**。

---

## 五、关键约定

### 1. 页面目录必须与后端菜单一一对应

后端菜单表返回的是 `component = "system/user/index"` 这样的字符串，
前端通过 `import.meta.glob('./../../pages/**/*.vue')` 建表映射。

所以 **`src/pages` 下的目录层级不能随意改动**，否则动态路由加载不到组件。
改名等于改后端菜单配置。

已实现页面（20 条路由）：

```
pages/index.vue                       首页
pages/login/index.vue                 登录
pages/system/user/index.vue           用户管理（+ view.vue 详情抽屉 + authRole.vue 分配角色）
pages/system/role/index.vue           角色管理（+ authUser.vue 分配用户 + selectUser.vue 选择用户）
pages/system/menu/index.vue           菜单管理
pages/system/dept/index.vue           部门管理
pages/system/post/index.vue           岗位管理
pages/system/dict/index.vue           字典管理
pages/system/config/index.vue         参数设置
pages/system/notice/index.vue         通知公告
pages/system/client/index.vue         客户端管理
pages/system/oss/index.vue            文件管理
pages/system/user/profile/            个人中心（index + userInfo + resetPwd + userAvatar + onlineDevice）
pages/monitor/operlog/                操作日志（+ operInfoDialog.vue）
pages/monitor/logininfo/index.vue     登录日志
pages/monitor/online/index.vue        在线用户
pages/monitor/cache/index.vue         缓存监控
pages/demo/demo/index.vue             测试单表
pages/demo/tree/index.vue             测试树表
pages/error/401.vue  404.vue          错误页
pages/error/not-implemented.vue       页面缺失兜底
```

### 2. 两套 UI 库共存

代码里 `el-*` 与 `q-*` 同时使用，需注意：

- **暗色模式必须双切**：`Dark.set(true)` 加 `body--dark`（Quasar），同时给
  `document.documentElement` 加 `dark` 类（Element Plus 的 `dark/css-vars.css` 依赖它）。
  见 `layout/components/Settings.vue` 的 `applyDark`。
- **主题色必须双写**：`utils/theme.ts` 的 `handleThemeStyle` 同时设置
  `--el-color-primary` 与 `--q-primary`。
- **z-index**：vxe 的弹层设了 `zIndex: 999999`（`main.ts`），高于 EP 的 dialog。

### 3. 表格统一走 `DataTable`

`components/DataTable` 封装 vxe-table，`fill` 模式用 `height="auto"` +
父容器 flex 实现内部滚动，**不再需要** `useFullHeightTable` 那套 DOM 补丁。

`components/CrudPage` + `components/SearchPanel` 是列表页骨架，新页面直接套用。

### 4. 权限

- 指令：`v-hasPermi="['system:user:add']"`（71 处）
- 函数：`checkPermi([...])`（5 处，用于 `el-dropdown-item` 这类延迟渲染场景）
- 超管 `*:*:*` 通配

---

## 六、已验证的功能（真实后端联调）

| 项 | 结果 |
|---|---|
| 登录 / 登出 / 验证码开关 | 通过（后端 `captcha.enabled=false` 时自动隐藏） |
| 动态菜单 + 动态路由（22 条） | 通过 |
| 权限指令（超管 `*:*:*`） | 通过 |
| 字典渲染（18 个页面用 `useDict`） | 通过 |
| 导出 xlsx | 通过（HTTP 200 / 5348 字节 / magic `50 4B 03 04`） |
| 导入模板下载 | 通过（4833 字节 / 合法 xlsx） |
| OSS 上传 + 文件可访问 + 删除 | 通过 |
| 三种导航（left / mix / top）× 明暗色 6 组合 | 通过 |
| 多页签（关闭/右键/刷新/固定） | 通过 |
| 部署到 `www` 后同源运行 | 通过 |

---

## 七、已知限制

1. **注册页**：后端 `AuthController` 只有 `code` / `login` / `logout`，无 `register` 端点，未实现。
2. **第三方登录**：后端无 `social` 端点，`thirdParty` 页面已裁掉。
3. **OSS 配置管理页**：后端只有 `SysOssConfigBo/Vo`，无控制器，配置来自 `appsettings.json`，未实现。
4. **租户**：`LoginBody` 无 `tenantId` 字段，未实现。

> 已修复项（原为限制，现可用）：
> - **账号解锁**：`/system/user/unlock/{userId}` 与 `/monitor/logininfo/unlock/{userName}` 均已实现，
>   会清除账号的密码错误计数。计数上限由 `appsettings.json` 的 `user.password.maxRetryCount` 控制（默认 5）。
> - **公告消息联动**：公告新增/修改/删除会同步维护 `sys_message` 中的对应消息，不再产生孤儿消息。

---

## 八、常用脚本

```bash
pnpm dev           # 开发服务（9000）
pnpm build         # 生产构建
pnpm preview       # 预览构建产物
pnpm type-check    # vue-tsc 类型检查
```

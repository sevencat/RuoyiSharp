import { createRouter, createWebHashHistory, type RouteRecordRaw } from 'vue-router';
import Layout from '@/layout/index.vue';

/**
 * 路由说明
 *
 * ⚠️ 路由模式使用 hash（createWebHashHistory）：
 *    后端 sevencat.ruoyi.admin 只托管 exe 旁 www 目录的静态文件，
 *    AppModule.cs 里的 SPA 回退（MapFallbackToFile）是注释状态，
 *    history 模式下刷新 /system/user 会 404。hash 模式零后端改动即可深链刷新。
 *
 *    如需切到 history：把 createWebHashHistory 换成 createWebHistory，
 *    并放开 sevencat.ruoyi.admin/AppModule.cs 中的
 *    app.MapFallbackToFile("{*path:nonfile}", "index.html", wwwOptions);
 *
 * 页面目录约定：
 *    后端菜单表返回的 component 是 "system/user/index" 这样的字符串，
 *    store/modules/permission.ts 通过 import.meta.glob 扫描 src/pages 下所有 vue 文件做映射，
 *    因此 src/pages 下的目录层级必须与后端菜单配置一一对应，不可随意改动。
 */
export const constantRoutes: RouteRecordRaw[] = [
	{
		path: '/redirect',
		component: Layout,
		hidden: true,
		children: [
			{
				path: '/redirect/:path(.*)',
				component: () => import('@/pages/redirect/index.vue')
			}
		]
	},
	{
		path: '/login',
		component: () => import('@/pages/login/index.vue'),
		hidden: true
	},
	{
		path: '/:pathMatch(.*)*',
		component: () => import('@/pages/error/404.vue'),
		hidden: true
	},
	{
		path: '/401',
		component: () => import('@/pages/error/401.vue'),
		hidden: true
	},
	{
		path: '',
		component: Layout,
		redirect: '/index',
		children: [
			{
				path: '/index',
				component: () => import('@/pages/index.vue'),
				name: 'Index',
				meta: { title: '首页', icon: 'dashboard', affix: true }
			}
		]
	},
	{
		path: '/user',
		component: Layout,
		hidden: true,
		redirect: 'noredirect',
		children: [
			{
				path: 'profile',
				component: () => import('@/pages/system/user/profile/index.vue'),
				name: 'Profile',
				meta: { title: '个人中心', icon: 'user' }
			}
		]
	}
];

// 动态路由，基于用户权限动态去加载
export const dynamicRoutes: RouteRecordRaw[] = [];

const router = createRouter({
	history: createWebHashHistory(import.meta.env.VITE_APP_CONTEXT_PATH),
	routes: constantRoutes,
	// 刷新时，滚动条位置还原
	scrollBehavior(to, from, savedPosition) {
		if (savedPosition) {
			return savedPosition;
		}
		return { top: 0 };
	}
});

export default router;

import { createRouter, createWebHashHistory, type RouteRecordRaw } from 'vue-router';
import Layout from '@/layout/index.vue';

/**
 * 路由说明
 *
 * ⚠️ 路由模式当前使用 hash（createWebHashHistory）：
 *    后端 ruoc.admin 托管 exe 旁 www 目录的静态文件，并已在
 *    AppModule.cs 中启用 SPA 回退（MapFallbackToFile）。
 *    hash 模式（/#/system/user）不依赖服务端重写，部署到任意静态站点均可直接刷新。
 *
 *    如需切到 history：把 createWebHashHistory 换成 createWebHistory，
 *    后端 SPA 回退已就绪，无需额外改动。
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

import type { RouteRecordRaw } from 'vue-router';
import { defineStore } from 'pinia';
import { ref } from 'vue';
import { Notify } from 'quasar';
import { getRouters } from '@/api/menu';
import ParentView from '@/layout/components/ParentView.vue';
import InnerLink from '@/layout/components/InnerLink.vue';
import Layout from '@/layout/index.vue';
import auth from '@/plugins/auth';
import router, { constantRoutes, dynamicRoutes } from '@/router';
import { createCustomNameComponent } from '@/utils/createCustomNameComponent';

/**
 * 页面模块映射
 *
 * 后端菜单表里存的是 "system/user/index" 这类字符串，这里把 src/pages 下
 * 所有 .vue 预建成查找表。⚠️ src/pages 的目录层级必须与后端菜单配置完全一致，
 * 改名或挪目录会导致动态路由加载不到组件（页面空白，控制台无报错）。
 */
const modules = import.meta.glob('./../../pages/**/*.vue');
const viewModuleMap = new Map<string, () => Promise<any>>();
for (const path in modules) {
	const viewsIndex = path.indexOf('/pages/');
	if (viewsIndex === -1) continue;
	const dir = path.substring(viewsIndex + 7, path.lastIndexOf('.vue'));
	viewModuleMap.set(dir, modules[path] as () => Promise<any>);
}

export const usePermissionStore = defineStore('permission', () => {
	const routes = ref<RouteRecordRaw[]>([]);
	const addRoutes = ref<RouteRecordRaw[]>([]);
	const defaultRoutes = ref<RouteRecordRaw[]>([]);
	const topbarRouters = ref<RouteRecordRaw[]>([]);
	const sidebarRouters = ref<RouteRecordRaw[]>([]);

	const getRoutes = (): RouteRecordRaw[] => {
		return routes.value as RouteRecordRaw[];
	};
	const getDefaultRoutes = (): RouteRecordRaw[] => {
		return defaultRoutes.value as RouteRecordRaw[];
	};
	const getSidebarRoutes = (): RouteRecordRaw[] => {
		return sidebarRouters.value as RouteRecordRaw[];
	};
	const getTopbarRoutes = (): RouteRecordRaw[] => {
		return topbarRouters.value as RouteRecordRaw[];
	};

	const setRoutes = (newRoutes: RouteRecordRaw[]): void => {
		addRoutes.value = newRoutes;
		routes.value = constantRoutes.concat(newRoutes);
	};
	const setDefaultRoutes = (routes: RouteRecordRaw[]): void => {
		defaultRoutes.value = constantRoutes.concat(routes);
	};
	const setTopbarRoutes = (routes: RouteRecordRaw[]): void => {
		topbarRouters.value = routes;
	};
	const setSidebarRouters = (routes: RouteRecordRaw[]): void => {
		sidebarRouters.value = routes;
	};
	const generateRoutes = async (): Promise<RouteRecordRaw[]> => {
		const res = await getRouters();
		const data = Array.isArray(res.data) ? res.data : [];
		const sdata = structuredClone(data);
		const rdata = structuredClone(data);
		const defaultData = structuredClone(data);
		const sidebarRoutes = filterAsyncRouter(sdata);
		const rewriteRoutes = filterAsyncRouter(rdata, undefined, true);
		const defaultRoutes = filterAsyncRouter(defaultData);
		const asyncRoutes = filterDynamicRoutes(dynamicRoutes);
		asyncRoutes.forEach(route => {
			router.addRoute(route);
		});
		setRoutes(rewriteRoutes);
		setSidebarRouters(constantRoutes.concat(sidebarRoutes));
		setDefaultRoutes(sidebarRoutes);
		setTopbarRoutes(defaultRoutes);
		// 路由name重复检查
		duplicateRouteChecker(asyncRoutes, sidebarRoutes);
		return rewriteRoutes;
	};

	/**
	 * 遍历后台传来的路由字符串，转换为组件对象
	 * @param asyncRouterMap 后台传来的路由字符串
	 * @param lastRouter 上一级路由
	 * @param type 是否是重写路由
	 */
	const filterAsyncRouter = (
		asyncRouterMap: RouteRecordRaw[],
		lastRouter?: RouteRecordRaw,
		type = false
	): RouteRecordRaw[] => {
		return asyncRouterMap.filter(route => {
			if (type && route.children) {
				route.children = filterChildren(route.children, undefined);
			}
			// Layout ParentView 组件特殊处理
			if (route.component?.toString() === 'Layout') {
				route.component = Layout;
			} else if (route.component?.toString() === 'ParentView') {
				route.component = ParentView;
			} else if (route.component?.toString() === 'InnerLink') {
				route.component = InnerLink;
			} else {
				route.component = loadView(route.component, route.name as string);
			}
			if (route.children != null && route.children && route.children.length) {
				route.children = filterAsyncRouter(route.children, route, type);
			} else {
				delete route.children;
				delete route.redirect;
			}
			return true;
		});
	};
	const filterChildren = (childrenMap: RouteRecordRaw[], lastRouter?: RouteRecordRaw): RouteRecordRaw[] => {
		let children: RouteRecordRaw[] = [];
		childrenMap.forEach(el => {
			el.path = lastRouter ? lastRouter.path + '/' + el.path : el.path;
			if (el.children && el.children.length && el.component?.toString() === 'ParentView') {
				children = children.concat(filterChildren(el.children, el));
			} else {
				children.push(el);
			}
		});
		return children;
	};
	return {
		routes,
		topbarRouters,
		sidebarRouters,
		defaultRoutes,

		getRoutes,
		getDefaultRoutes,
		getSidebarRoutes,
		getTopbarRoutes,

		setRoutes,
		generateRoutes,
		setSidebarRouters
	};
});

// 动态路由遍历，验证是否具备权限
export const filterDynamicRoutes = (routes: RouteRecordRaw[]) => {
	const res: RouteRecordRaw[] = [];
	routes.forEach(route => {
		if (route.permissions) {
			if (auth.hasPermiOr(route.permissions)) {
				res.push(route);
			}
		} else if (route.roles) {
			if (auth.hasRoleOr(route.roles)) {
				res.push(route);
			}
		}
	});
	return res;
};

export const loadView = (view: any, name: string) => {
	const loader = viewModuleMap.get(view);
	if (loader) {
		return createCustomNameComponent(loader, { name });
	}
	// 页面文件尚未创建时给出明确占位页，而不是渲染空白
	const missing = view?.toString();
	console.warn(`[router] 未找到页面组件: ${missing}，请检查 src/pages/${missing}.vue 是否存在`);
	return () => import('@/pages/error/not-implemented.vue');
};

interface Route {
	name?: string | symbol;
	path: string;
	children?: Route[];
}

/**
 * 检查路由name是否重复
 * @param localRoutes 本地路由
 * @param routes 动态路由
 */
function duplicateRouteChecker(localRoutes: Route[], routes: Route[]) {
	// 展平
	function flatRoutes(routes: Route[]) {
		const res: Route[] = [];
		routes.forEach(route => {
			if (route.children) {
				res.push(...flatRoutes(route.children));
			} else {
				res.push(route);
			}
		});
		return res;
	}

	const allRoutes = flatRoutes([...localRoutes, ...routes]);

	const nameList: string[] = [];
	allRoutes.forEach(route => {
		const name = route.name?.toString() ?? '';
		if (!name) return;
		if (nameList.includes(name)) {
			const message = `路由名称: [${name}] 重复, 会造成 404`;
			console.error(message);
			Notify.create({
				type: 'negative',
				message,
				caption: '路由名称重复'
			});
			return;
		}
		nameList.push(name);
	});
}

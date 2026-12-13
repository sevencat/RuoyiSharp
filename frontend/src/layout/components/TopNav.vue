<template>
	<nav class="top-nav">
		<!-- 一级菜单（超出部分折叠进「更多」） -->
		<template v-for="item in renderMenus" :key="item.path">
			<div
				class="top-nav__item"
				:class="{ 'top-nav__item--active': isTopActive(item) }"
				@click="handleSelect(item.path)"
			>
				<svg-icon v-if="item.meta?.icon && item.meta.icon !== '#'" :icon-class="item.meta.icon" />
				<span class="top-nav__label">{{ item.meta?.title }}</span>
			</div>
		</template>

		<!-- 超出一级菜单折叠到「更多」 -->
		<div v-if="overflowMenus.length" class="top-nav__item top-nav__item--more">
			<span class="top-nav__label">更多菜单</span>
			<q-icon name="arrow_drop_down" size="18px" />
			<q-menu anchor="bottom left" self="top left">
				<q-list style="min-width: 160px">
					<q-item v-for="item in overflowMenus" :key="item.path" clickable v-close-popup @click="handleSelect(item.path)">
						<q-item-section avatar>
							<svg-icon v-if="item.meta?.icon && item.meta.icon !== '#'" :icon-class="item.meta.icon" />
						</q-item-section>
						<q-item-section>{{ item.meta?.title }}</q-item-section>
					</q-item>
				</q-list>
			</q-menu>
		</div>
	</nav>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref } from 'vue';
import { useRoute, useRouter, type RouteRecordRaw } from 'vue-router';
import { constantRoutes } from '@/router';
import SvgIcon from '@/components/SvgIcon/index.vue';
import { useAppStore } from '@/store/modules/app';
import { usePermissionStore } from '@/store/modules/permission';
import { isHttp } from '@/utils/validate';

defineOptions({ name: 'TopNav' });

/** 单条菜单估算宽度，超出后折叠进「更多」 */
const ITEM_WIDTH = 110;
const visibleNumber = ref(-1);

/** 顶部导航下不显示侧边栏的路由 */
const hideList = ['/index', '/user/profile'];

const route = useRoute();
const router = useRouter();
const appStore = useAppStore();
const permissionStore = usePermissionStore();

const routers = computed<RouteRecordRaw[]>(() => permissionStore.getTopbarRoutes() as RouteRecordRaw[]);

/** 一级菜单（兼容 path 为 '/' 的折中写法） */
const topMenus = computed(() => {
	const list: RouteRecordRaw[] = [];
	routers.value.forEach(menu => {
		if (menu.hidden === true) return;
		if (menu.path === '/' && menu.children) {
			list.push((menu.children[0] || menu) as RouteRecordRaw);
		} else {
			list.push(menu);
		}
	});
	return list;
});

/** 可见 / 溢出切分 */
const visibleMenus = computed(() =>
	visibleNumber.value < 0 ? topMenus.value : topMenus.value.slice(0, visibleNumber.value)
);
const overflowMenus = computed(() =>
	visibleNumber.value < 0 || topMenus.value.length <= visibleNumber.value
		? []
		: topMenus.value.slice(visibleNumber.value)
);

// 模板里直接遍历 topMenus，这里改为按可见数量渲染
const renderMenus = computed(() => visibleMenus.value);

/** 所有二级菜单（拼好完整 path，供一级菜单联动侧边栏使用） */
const childrenMenus = computed(() => {
	const list: RouteRecordRaw[] = [];
	routers.value.forEach(parent => {
		parent.children?.forEach(item => {
			if (item.parentPath === undefined) {
				if (parent.path === '/') {
					item.path = '/' + item.path;
				} else if (!isHttp(item.path)) {
					item.path = parent.path + '/' + item.path;
				}
				item.parentPath = parent.path;
			}
			list.push(item);
		});
	});
	return constantRoutes.concat(list);
});

/** 当前一级菜单是否高亮 */
const isTopActive = (item: any) => {
	if (route.meta?.activeMenu) return route.meta.activeMenu === item.path;
	return String(route.path).startsWith(item.path);
};

/** 设置侧边栏为指定一级菜单的子菜单 */
const activeRoutes = (key: string) => {
	const matched: RouteRecordRaw[] = [];
	childrenMenus.value.forEach(item => {
		if (key === item.parentPath) {
			matched.push(item);
		}
	});
	if (matched.length) {
		permissionStore.setSidebarRouters(matched);
	} else {
		appStore.toggleSideBarHide(true);
	}
	return matched;
};

const handleSelect = (key: string) => {
	if (!key) return;
	const menu = routers.value.find(item => item.path === key);

	if (isHttp(key)) {
		window.open(key, '_blank');
		return;
	}

	if (!menu || !menu.children) {
		// 无子菜单：直接跳转，并隐藏侧边栏
		const leaf = childrenMenus.value.find(item => item.path === key);
		if (leaf && leaf.query) {
			router.push({ path: key, query: JSON.parse(leaf.query) } as any);
		} else {
			router.push(key);
		}
		appStore.toggleSideBarHide(true);
		return;
	}

	// 有子菜单：侧边栏联动显示该分支
	activeRoutes(key);
	appStore.toggleSideBarHide(false);
};

/** 根据窗口宽度计算可显示数量 */
const setVisibleNumber = () => {
	let width = document.body.getBoundingClientRect().width;
	if (width >= 1000) {
		width -= 420;
	}
	visibleNumber.value = Math.max(1, Math.floor(width / ITEM_WIDTH));
};

onMounted(() => {
	setVisibleNumber();
	window.addEventListener('resize', setVisibleNumber);
});

onBeforeUnmount(() => {
	window.removeEventListener('resize', setVisibleNumber);
});

// 打开顶部导航时，若当前路由有归属的一级菜单，先联动一次
onMounted(() => {
	const activePath = route.meta?.activeMenu || route.path;
	const parent = String(activePath).split('/').filter(Boolean)[0];
	if (parent && !hideList.includes(route.path)) {
		activeRoutes('/' + parent);
	}
});
</script>

<style scoped>
.top-nav {
	display: flex;
	align-items: center;
	gap: 6px;
	min-width: 0;
	height: 40px;
	overflow: hidden;
}

.top-nav__item {
	display: inline-flex;
	align-items: center;
	gap: 6px;
	height: 32px;
	padding: 0 12px;
	border-radius: 8px;
	font-size: 13px;
	color: #5b6b7c;
	white-space: nowrap;
	cursor: pointer;
	transition: all 0.18s ease;
}

.top-nav__item:hover {
	background: rgba(0, 0, 0, 0.05);
	color: var(--q-primary);
}

.top-nav__item--active {
	background: color-mix(in srgb, var(--q-primary) 12%, #fff);
	color: var(--q-primary);
	font-weight: 500;
}

.top-nav__label {
	max-width: 120px;
	overflow: hidden;
	text-overflow: ellipsis;
}

.top-nav__item--more {
	border: 1px dashed rgba(0, 0, 0, 0.12);
}

/* 暗色 */
:global(.body--dark) .top-nav__item {
	color: rgba(255, 255, 255, 0.75);
}

:global(.body--dark) .top-nav__item:hover {
	background: rgba(255, 255, 255, 0.08);
}

:global(.body--dark) .top-nav__item--active {
	background: rgba(255, 255, 255, 0.12);
	color: #fff;
}
</style>

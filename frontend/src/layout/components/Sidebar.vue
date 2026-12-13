<template>
	<nav class="sidebar-menu">
		<!-- Logo -->
		<div v-if="settingsStore.sidebarLogo" class="sidebar-logo" @click="goHome">
			<img :src="appLogo" alt="logo" class="sidebar-logo__img" />
			<span class="sidebar-logo__title ellipsis">{{ appTitle }}</span>
		</div>

		<q-scroll-area class="sidebar-scroll">
			<q-list class="sidebar-list">
				<sidebar-item
					v-for="(item, index) in menuRoutes"
					:key="item.path + index"
					:item="item"
					:base-path="item.path"
				/>
			</q-list>
		</q-scroll-area>
	</nav>
</template>

<script setup lang="ts">
import { computed } from 'vue';
import { useRouter, type RouteRecordRaw } from 'vue-router';
import appLogo from '@/assets/logo/logo.svg';
import { usePermissionStore } from '@/store/modules/permission';
import { useSettingsStore } from '@/store/modules/settings';
import SidebarItem from './SidebarItem.vue';

const router = useRouter();
const permissionStore = usePermissionStore();
const settingsStore = useSettingsStore();

/** 侧边栏放短名（完整标题太长会被省略号截断） */
const appTitle = import.meta.env.VITE_APP_LOGO_TITLE || 'RuoyiSharp';

/**
 * 侧边菜单数据源
 *
 * sidebarRouters = constantRoutes + 后端菜单树（已转成 RouteRecordRaw）。
 * 这里只取后端菜单部分：过滤掉 hidden 的常量路由（login/404/redirect 等，
 * 它们的 path 以 '/' 开头且没有 children 或已标记 hidden）。
 */
const menuRoutes = computed<RouteRecordRaw[]>(() => {
	return (permissionStore.sidebarRouters as unknown as RouteRecordRaw[]).filter(route => {
		// 常量路由里的隐藏项（login/401/404/redirect）不显示
		if (route.hidden) return false;
		return true;
	});
});

const goHome = () => {
	router.push('/index');
};
</script>

<style scoped>
.sidebar-menu {
	display: flex;
	flex-direction: column;
	height: 100%;
	background: #1f2d3d;
	color: rgba(255, 255, 255, 0.82);
}

.sidebar-logo {
	display: flex;
	align-items: center;
	gap: 10px;
	height: 56px;
	padding: 0 16px;
	cursor: pointer;
	border-bottom: 1px solid rgba(255, 255, 255, 0.08);
	flex-shrink: 0;
}

.sidebar-logo__img {
	width: 28px;
	height: 28px;
	object-fit: contain;
}

.sidebar-logo__title {
	flex: 1;
	min-width: 0;
	font-size: 15px;
	font-weight: 600;
	color: #fff;
	white-space: nowrap;
	overflow: hidden;
	text-overflow: ellipsis;
}

.sidebar-scroll {
	flex: 1;
	min-height: 0;
}

.sidebar-list {
	padding: 6px 0;
	color: inherit;
}
</style>

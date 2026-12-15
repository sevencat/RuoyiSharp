<template>
	<q-layout view="hHh Lpr fFf" class="app-shell">
		<!-- 侧边菜单：left / mix 模式显示；top 模式隐藏 -->
		<q-drawer
			v-if="showSidebar"
			v-model="drawerModel"
			show-if-above
			:width="220"
			:breakpoint="992"
			:bordered="false"
			class="app-drawer"
		>
			<sidebar />
		</q-drawer>

		<!-- 顶部栏 -->
		<q-header elevated class="app-header-wrap">
			<app-header />
			<!-- 顶部 / 混合导航的一级菜单 -->
			<top-nav v-if="navType !== NavTypeEnum.LEFT" class="app-topnav" />
			<!-- 多页签（可在设置抽屉中关闭） -->
			<tags-view v-if="settingsStore.tagsView" />
		</q-header>

		<!-- 主内容区 -->
		<q-page-container class="app-main">
			<router-view v-slot="{ Component, route: currentRoute }">
				<!--
					注意：这里不能给 transition 加 mode="out-in"。
					keep-alive 切走时会把旧组件 DOM 移入隐藏容器，导致旧组件的 leave 钩子
					永远等不到 transitionend，mode="out-in" 便会一直卡在"等待离开"阶段，
					新组件永远不插入 —— 表现为从页签切回已缓存页面时内容区空白。
					去掉 mode 后进出动画同时进行，配合 keep-alive 才正常工作。
				-->
				<transition name="fade-transform">
					<!-- 按 cachedViews 精确缓存：页签关闭后对应组件随之销毁 -->
					<keep-alive :include="cachedViews">
						<component :is="Component" :key="currentRoute.path" />
					</keep-alive>
				</transition>
			</router-view>
		</q-page-container>

		<!-- 系统设置抽屉 -->
		<settings ref="settingsRef" />
		<!-- 全局菜单搜索（Ctrl+K） -->
		<menu-search ref="menuSearchRef" />
	</q-layout>
</template>

<script setup lang="ts">
import { computed, onMounted, provide, ref, watch } from 'vue';
import { Dark, useQuasar } from 'quasar';
import { useAppStore } from '@/store/modules/app';
import { useSettingsStore } from '@/store/modules/settings';
import { useTagsViewStore } from '@/store/modules/tagsView';
import { initMessageBox, initPush } from '@/utils/push';
import { handleThemeStyle } from '@/utils/theme';
import { NavTypeEnum } from '@/enums/NavTypeEnum';
import AppHeader from './components/AppHeader.vue';
import MenuSearch from './components/MenuSearch.vue';
import Sidebar from './components/Sidebar.vue';
import Settings from './components/Settings.vue';
import TagsView from './components/TagsView.vue';
import TopNav from './components/TopNav.vue';

const $q = useQuasar();
const appStore = useAppStore();
const settingsStore = useSettingsStore();
const tagsViewStore = useTagsViewStore();
const settingsRef = ref<InstanceType<typeof Settings>>();
const menuSearchRef = ref<InstanceType<typeof MenuSearch>>();

const navType = computed(() => settingsStore.navType);

/**
 * 侧边栏显示条件
 * - left：常显（默认左侧导航）
 * - mix：常显（顶部一级 + 左侧二级联动）
 * - top：隐藏（一级二级都在顶部）
 * 另外 appStore.sidebar.hide 为 true 时（如顶部菜单选中无子项的路由）也隐藏
 */
const showSidebar = computed(() => {
	if (appStore.sidebar.hide) return false;
	return navType.value !== NavTypeEnum.TOP;
});

/** 供顶栏通过 provide 调用：打开设置抽屉 / 菜单搜索 */
provide('openSettings', () => settingsRef.value?.openSetting());
provide('openMenuSearch', () => menuSearchRef.value?.open());

/** keep-alive 的缓存名单来自 tagsView store，页签关闭后组件会被销毁 */
const cachedViews = computed(() => tagsViewStore.cachedViews);

/** 抽屉开关与 store 双向同步（移动端由 Quasar 自行管理遮罩） */
const drawerModel = computed({
	get: () => appStore.sidebar.opened,
	set: value => {
		if (value !== appStore.sidebar.opened) {
			appStore.toggleSideBar(false);
		}
	}
});

/**
 * 响应式：与 RuoYi 原实现一致，宽度 < 992 视为移动端并收起侧边栏。
 * 否则移动端首屏会被抽屉遮罩盖住内容。
 */
const WIDTH = 992;
watch(
	() => $q.screen.width,
	w => {
		if (w - 1 < WIDTH) {
			appStore.toggleDevice('mobile');
			if (appStore.sidebar.opened) {
				appStore.closeSideBar({ withoutAnimation: true });
			}
		} else {
			appStore.toggleDevice('desktop');
		}
	},
	{ immediate: true }
);

onMounted(async () => {
	// 应用启动即恢复主题色与暗色偏好（不等用户打开设置抽屉）
	handleThemeStyle(settingsStore.theme);
	Dark.set(settingsStore.dark);
	if (settingsStore.dark) {
		document.documentElement.classList.add('dark');
	} else {
		document.documentElement.classList.remove('dark');
	}

	// 未读消息与 SSE 推送：消息盒子加载失败不应中断页面初始化，SSE 仍照常连接
	try {
		await initMessageBox();
	} catch (err) {
		console.warn('初始化消息盒子失败:', err);
	} finally {
		await initPush();
	}
});
</script>

<style scoped>
.app-drawer {
	background: #1f2d3d;
}

.app-topnav {
	padding: 0 12px 4px;
}

.app-header-wrap {
	background: transparent;
	color: inherit;
	box-shadow: none;
}

.app-main {
	background: var(--q-color-page, #f5f7fa);
}

/* 路由切换动画 */
.fade-transform-enter-active,
.fade-transform-leave-active {
	transition: all 0.2s;
}

.fade-transform-enter-from {
	opacity: 0;
	transform: translateX(-8px);
}

.fade-transform-leave-to {
	opacity: 0;
	transform: translateX(8px);
}
</style>

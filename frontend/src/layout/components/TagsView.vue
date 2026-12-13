<template>
	<div class="tags-view">
		<q-scroll-area
			ref="scrollRef"
			horizontal
			class="tags-view__scroll"
			:thumb-style="{ height: '3px', background: 'rgba(0,0,0,0.18)' }"
		>
			<div class="tags-view__list">
				<div
					v-for="tag in visitedViews"
					:key="tag.path"
					class="tag-item"
					:class="{ 'tag-item--active': isActive(tag) }"
					:data-path="tag.path"
					@click="onTagClick(tag)"
					@click.middle.prevent="!isAffix(tag) && closeSelectedTag(tag)"
					@contextmenu.prevent="openMenu(tag, $event)"
				>
					<q-icon v-if="settingsStore.tagsIcon && tag.meta?.icon" :name="iconName(tag.meta.icon)" size="13px" />
					<span class="tag-item__title">{{ tag.title || tag.meta?.title }}</span>
					<q-icon
						v-if="!isAffix(tag)"
						name="close"
						size="13px"
						class="tag-item__close"
						@click.stop="closeSelectedTag(tag)"
					/>
				</div>
			</div>
		</q-scroll-area>

		<!-- 右侧固定操作 -->
		<div class="tags-view__actions">
			<q-btn flat dense round size="sm" icon="more_horiz">
				<q-tooltip>页签操作</q-tooltip>
				<q-menu anchor="bottom right" self="top right">
					<q-list style="min-width: 150px">
						<q-item clickable v-close-popup @click="refreshSelectedTag(currentTag)">
							<q-item-section avatar><q-icon name="refresh" size="18px" /></q-item-section>
							<q-item-section>刷新当前</q-item-section>
						</q-item>
						<q-item clickable v-close-popup @click="closeOthersTags">
							<q-item-section avatar><q-icon name="cancel" size="18px" /></q-item-section>
							<q-item-section>关闭其他</q-item-section>
						</q-item>
						<q-item clickable v-close-popup @click="closeLeftTags">
							<q-item-section avatar><q-icon name="chevron_left" size="18px" /></q-item-section>
							<q-item-section>关闭左侧</q-item-section>
						</q-item>
						<q-item clickable v-close-popup @click="closeRightTags">
							<q-item-section avatar><q-icon name="chevron_right" size="18px" /></q-item-section>
							<q-item-section>关闭右侧</q-item-section>
						</q-item>
						<q-separator />
						<q-item clickable v-close-popup @click="closeAllTags">
							<q-item-section avatar><q-icon name="delete_sweep" size="18px" /></q-item-section>
							<q-item-section>全部关闭</q-item-section>
						</q-item>
					</q-list>
				</q-menu>
			</q-btn>
			<q-btn flat dense round size="sm" icon="fullscreen" @click="toggleFullscreen">
				<q-tooltip>{{ isFullscreen ? '退出全屏' : '全屏' }}</q-tooltip>
			</q-btn>
		</div>

		<!-- 右键上下文菜单：自绘浮层（QMenu 的坐标定位在 programmatic 调用下不稳定） -->
		<div
			v-show="contextMenuVisible"
			class="tags-context-menu"
			:style="{ left: left + 'px', top: top + 'px' }"
			@click.stop
		>
			<ul>
				<li @click="onContextAction('refresh')">
					<q-icon name="refresh" size="16px" />
					<span>刷新</span>
				</li>
				<li v-if="!isAffix(selectedTag)" @click="onContextAction('close')">
					<q-icon name="close" size="16px" />
					<span>关闭</span>
				</li>
				<li @click="onContextAction('others')">
					<q-icon name="cancel" size="16px" />
					<span>关闭其他</span>
				</li>
				<li v-if="!isFirstView()" @click="onContextAction('left')">
					<q-icon name="chevron_left" size="16px" />
					<span>关闭左侧</span>
				</li>
				<li v-if="!isLastView()" @click="onContextAction('right')">
					<q-icon name="chevron_right" size="16px" />
					<span>关闭右侧</span>
				</li>
				<li @click="onContextAction('all')">
					<q-icon name="delete_sweep" size="16px" />
					<span>全部关闭</span>
				</li>
			</ul>
		</div>
	</div>
</template>

<script setup lang="ts">
import { computed, nextTick, onBeforeUnmount, onMounted, ref, watch } from 'vue';
import { useRoute, useRouter, type RouteLocationNormalized } from 'vue-router';
import { useTagsViewStore } from '@/store/modules/tagsView';
import { useSettingsStore } from '@/store/modules/settings';
import tab from '@/plugins/tab';

defineOptions({ name: 'TagsView' });

const route = useRoute();
const router = useRouter();
const tagsViewStore = useTagsViewStore();
const settingsStore = useSettingsStore();

const scrollRef = ref();
const contextMenuVisible = ref(false);
const left = ref(0);
const top = ref(0);
const selectedTag = ref<Partial<RouteLocationNormalized>>({});
const isFullscreen = ref(false);

const visitedViews = computed(() => tagsViewStore.visitedViews as any[]);

const isActive = (tag: any) => tag.path === route.path;
const isAffix = (tag: any) => Boolean(tag?.meta?.affix);

/** 后端图标是项目自带 svg 名称，Quasar 没有同名图标，这里统一走通用图标兜底 */
const iconName = (icon?: string) => {
	if (!icon) return 'circle';
	const map: Record<string, string> = {
		dashboard: 'dashboard',
		user: 'person',
		peoples: 'groups',
		system: 'settings',
		monitor: 'monitor_heart',
		tree: 'account_tree',
		dict: 'menu_book',
		edit: 'edit',
		message: 'chat',
		log: 'receipt_long',
		build: 'build',
		chart: 'bar_chart'
	};
	return map[icon] || 'circle';
};

const currentTag = computed(() => visitedViews.value.find(tag => tag.path === route.path) || {});

/** 打开右键菜单 */
const openMenu = (tag: any, event: MouseEvent) => {
	event.preventDefault();
	selectedTag.value = tag;
	left.value = event.clientX;
	top.value = event.clientY;
	contextMenuVisible.value = true;
};

/** 上下文菜单动作分发 */
const onContextAction = (action: 'refresh' | 'close' | 'others' | 'left' | 'right' | 'all') => {
	contextMenuVisible.value = false;
	switch (action) {
		case 'refresh':
			refreshSelectedTag(selectedTag.value);
			break;
		case 'close':
			closeSelectedTag(selectedTag.value);
			break;
		case 'others':
			closeOthersTags();
			break;
		case 'left':
			closeLeftTags();
			break;
		case 'right':
			closeRightTags();
			break;
		case 'all':
			closeAllTags();
			break;
	}
};

const onTagClick = (tag: any) => {
	if (isActive(tag)) return;
	router.push({ path: tag.path, query: tag.query } as any);
};

const isFirstView = () => {
	const first = visitedViews.value[0];
	return !first || isAffix(first) || selectedTag.value.path === first.path;
};

const isLastView = () => {
	const last = visitedViews.value[visitedViews.value.length - 1];
	return !last || isAffix(last) || selectedTag.value.path === last.path;
};

/* ---------------- 页签操作 ---------------- */

/** 刷新当前页签：走 /redirect 中转，触发组件重建 */
const refreshSelectedTag = (tag: any) => {
	if (!tag?.path) return;
	const { fullPath } = tag;
	nextTick(() => {
		router.replace({ path: '/redirect' + fullPath });
	});
};

const closeSelectedTag = async (tag: any) => {
	if (!tag?.path) return;
	const { visitedViews: rest } = await tagsViewStore.delView(tag);
	if (isActive(tag)) {
		const latest = rest.slice(-1)[0];
		if (latest) {
			router.push({ path: latest.fullPath } as any);
		} else {
			router.push('/');
		}
	}
};

const closeOthersTags = async () => {
	await tab.closeOtherPage(selectedTag.value as any);
	if (!isActive(selectedTag.value)) {
		router.push({ path: selectedTag.value.fullPath } as any);
	}
};

const closeLeftTags = async () => {
	await tab.closeLeftPage(selectedTag.value as any);
	if (!isActive(selectedTag.value)) {
		router.push({ path: selectedTag.value.fullPath } as any);
	}
};

const closeRightTags = async () => {
	await tab.closeRightPage(selectedTag.value as any);
	if (!isActive(selectedTag.value)) {
		router.push({ path: selectedTag.value.fullPath } as any);
	}
};

const closeAllTags = async () => {
	await tab.closeAllPage();
	const rest = visitedViews.value;
	if (rest.length) {
		router.push({ path: rest[rest.length - 1].fullPath } as any);
	} else {
		router.push('/');
	}
};

const toggleFullscreen = () => {
	if (!document.fullscreenElement) {
		document.documentElement.requestFullscreen();
		isFullscreen.value = true;
	} else {
		document.exitFullscreen();
		isFullscreen.value = false;
	}
};

/* ---------------- 生命周期 ---------------- */

/** 固定页签初始化 */
const initAffixTags = () => {
	const affixTags = router.getRoutes().filter(r => (r.meta as any)?.affix);
	affixTags.forEach(r => {
		tagsViewStore.addAffixView({
			path: r.path,
			fullPath: r.path,
			name: r.name,
			meta: r.meta,
			query: {},
			hash: '',
			matched: [],
			params: {},
			redirectedFrom: undefined
		} as any);
	});
};

watch(
	() => route.path,
	() => {
		if (route.meta?.title) {
			tagsViewStore.addView(route as any);
		}
	},
	{ immediate: true }
);

onMounted(() => {
	initAffixTags();
	// 恢复持久化页签
	if (settingsStore.tagsViewPersist) {
		tagsViewStore.loadPersistedViews();
	}
	// 点击其他区域关闭右键菜单
	document.addEventListener('click', closeContextMenu);
});

onBeforeUnmount(() => {
	document.removeEventListener('click', closeContextMenu);
});

const closeContextMenu = () => {
	contextMenuVisible.value = false;
};
</script>

<style scoped>
.tags-view {
	display: flex;
	align-items: center;
	gap: 4px;
	height: 40px;
	padding: 0 8px 0 12px;
	background: #fff;
	border-bottom: 1px solid rgba(0, 0, 0, 0.06);
	flex-shrink: 0;
}

.tags-view__scroll {
	flex: 1;
	min-width: 0;
	height: 100%;
}

.tags-view__list {
	display: flex;
	align-items: center;
	gap: 6px;
	height: 40px;
	padding-right: 8px;
}

.tag-item {
	display: inline-flex;
	align-items: center;
	gap: 4px;
	height: 26px;
	padding: 0 8px;
	border: 1px solid rgba(0, 0, 0, 0.1);
	border-radius: 6px;
	background: #fff;
	color: #5b6b7c;
	font-size: 12px;
	white-space: nowrap;
	cursor: pointer;
	user-select: none;
	transition: all 0.18s ease;
}

.tag-item:hover {
	border-color: var(--q-primary);
	color: var(--q-primary);
}

.tag-item--active {
	border-color: var(--q-primary);
	background: color-mix(in srgb, var(--q-primary) 10%, #fff);
	color: var(--q-primary);
	font-weight: 500;
}

.tag-item--active::before {
	content: '';
	width: 6px;
	height: 6px;
	border-radius: 50%;
	background: var(--q-primary);
	margin-right: 2px;
}

.tag-item__close {
	margin-left: 2px;
	border-radius: 50%;
	opacity: 0.7;
}

.tag-item__close:hover {
	opacity: 1;
	background: rgba(0, 0, 0, 0.08);
}

.tags-view__actions {
	display: flex;
	align-items: center;
	gap: 2px;
	flex-shrink: 0;
	padding-left: 6px;
	border-left: 1px solid rgba(0, 0, 0, 0.06);
	color: #6b7785;
}

.tags-context-menu {
	position: fixed;
	z-index: 9999;
	min-width: 140px;
	padding: 4px 0;
	background: #fff;
	border-radius: 8px;
	box-shadow: 0 6px 24px rgba(15, 35, 60, 0.16);
	border: 1px solid rgba(0, 0, 0, 0.06);
}

.tags-context-menu ul {
	list-style: none;
	margin: 0;
	padding: 0;
}

.tags-context-menu li {
	display: flex;
	align-items: center;
	gap: 8px;
	padding: 7px 14px;
	font-size: 13px;
	color: #33445a;
	cursor: pointer;
	user-select: none;
}

.tags-context-menu li:hover {
	background: rgba(25, 118, 210, 0.08);
	color: var(--q-primary);
}
</style>

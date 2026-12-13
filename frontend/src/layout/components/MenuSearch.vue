<template>
	<q-dialog v-model="visible" @hide="onHide">
		<q-card class="menu-search">
			<div class="menu-search__input">
				<q-icon name="search" size="20px" class="menu-search__icon" />
				<input
					ref="inputRef"
					v-model="keyword"
					type="text"
					class="menu-search__field"
					placeholder="搜索菜单（↑↓ 选择，Enter 跳转）"
					@keydown="onKeydown"
				/>
				<q-btn flat dense round size="sm" icon="close" @click="visible = false" />
			</div>

			<q-separator />

			<div class="menu-search__list">
				<div v-if="!options.length" class="menu-search__empty">没有匹配的菜单</div>

				<div
					v-for="(item, index) in options"
					:key="item.path"
					class="menu-search__item"
					:class="{ 'menu-search__item--active': index === activeIndex }"
					@click="handleSelect(item)"
					@mouseenter="activeIndex = index"
				>
					<svg-icon v-if="item.icon && item.icon !== '#'" :icon-class="item.icon" class="menu-search__item-icon" />
					<q-icon v-else name="chevron_right" size="14px" class="menu-search__item-icon" />
					<span class="menu-search__item-title ellipsis">{{ item.fullTitle }}</span>
					<q-icon v-if="item.isExternal" name="open_in_new" size="14px" class="text-grey-5" />
				</div>
			</div>
		</q-card>
	</q-dialog>
</template>

<script setup lang="ts">
import { computed, nextTick, onBeforeUnmount, onMounted, ref, watch } from 'vue';
import { useRouter, type RouteRecordRaw } from 'vue-router';
import SvgIcon from '@/components/SvgIcon/index.vue';
import { usePermissionStore } from '@/store/modules/permission';
import { getNormalPath } from '@/utils/ruoyi';
import { isHttp } from '@/utils/validate';

defineOptions({ name: 'MenuSearch' });

interface SearchMenuItem {
	path: string;
	icon: string;
	title: string[];
	fullTitle: string;
	query?: string;
	isExternal?: boolean;
}

const router = useRouter();
const permissionStore = usePermissionStore();

const visible = ref(false);
const keyword = ref('');
const activeIndex = ref(-1);
const inputRef = ref<HTMLInputElement>();

/** 把菜单树拍平成带层级标题的列表 */
const generateRoutes = (routeList: RouteRecordRaw[], basePath = '', prefixTitle: string[] = []): SearchMenuItem[] => {
	let result: SearchMenuItem[] = [];
	routeList.forEach(route => {
		if (route.hidden) return;

		const currentPath = route.path?.startsWith('/') ? route.path : `/${route.path ?? ''}`;
		const external = isHttp(route.path || '');
		const item: SearchMenuItem = {
			path: external ? String(route.path) : getNormalPath(basePath + currentPath),
			icon: String(route.meta?.icon || ''),
			title: [...prefixTitle],
			fullTitle: '',
			query: route.query ? String(route.query) : undefined,
			isExternal: external
		};

		if (route.meta?.title) {
			item.title = [...item.title, String(route.meta.title)];
			item.fullTitle = item.title.join(' / ');
			if (route.redirect !== 'noRedirect') {
				result.push(item);
			}
		}

		if (route.children?.length) {
			result = [...result, ...generateRoutes(route.children, item.path, item.title)];
		}
	});
	return result;
};

const menuList = computed<SearchMenuItem[]>(() => {
	const routes = permissionStore.sidebarRouters as unknown as RouteRecordRaw[];
	return generateRoutes(routes);
});

const options = computed<SearchMenuItem[]>(() => {
	const kw = keyword.value.trim().toLowerCase();
	if (!kw) return menuList.value;
	return menuList.value.filter(
		item => item.fullTitle.toLowerCase().includes(kw) || item.path.toLowerCase().includes(kw)
	);
});

watch(options, () => {
	activeIndex.value = options.value.length ? 0 : -1;
});

const onKeydown = (event: KeyboardEvent) => {
	if (event.key === 'ArrowDown') {
		event.preventDefault();
		if (!options.value.length) return;
		activeIndex.value = activeIndex.value >= options.value.length - 1 ? 0 : activeIndex.value + 1;
		return;
	}
	if (event.key === 'ArrowUp') {
		event.preventDefault();
		if (!options.value.length) return;
		activeIndex.value = activeIndex.value <= 0 ? options.value.length - 1 : activeIndex.value - 1;
		return;
	}
	if (event.key === 'Escape') {
		visible.value = false;
		return;
	}
	if (event.key === 'Enter') {
		event.preventDefault();
		const target = options.value[activeIndex.value] || options.value[0];
		if (target) handleSelect(target);
	}
};

const handleSelect = async (item: SearchMenuItem) => {
	visible.value = false;
	if (item.isExternal) {
		const start = item.path.indexOf('http');
		window.open(item.path.substring(start), '_blank');
		return;
	}
	if (item.query) {
		try {
			await router.push({ path: item.path, query: JSON.parse(item.query) } as any);
			return;
		} catch {
			// query 解析失败时退回纯路径跳转
		}
	}
	await router.push(item.path);
};

const onHide = () => {
	keyword.value = '';
	activeIndex.value = -1;
};

const open = () => {
	visible.value = true;
	nextTick(() => inputRef.value?.focus());
};

/** 全局快捷键：Ctrl+K / Cmd+K */
const onGlobalKeydown = (e: KeyboardEvent) => {
	if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
		e.preventDefault();
		open();
	}
	if (e.key === 'F2') {
		// 兼容原项目的快捷入口习惯
		e.preventDefault();
		open();
	}
};

onMounted(() => {
	window.addEventListener('keydown', onGlobalKeydown);
});

onBeforeUnmount(() => {
	window.removeEventListener('keydown', onGlobalKeydown);
});

defineExpose({ open });
</script>

<style scoped>
.menu-search {
	width: 600px;
	max-width: 92vw;
	border-radius: 12px;
	overflow: hidden;
	/* 用 margin 把面板推到视口偏上位置，代替 position="top"（后者在窄视口下会贴到右侧） */
	margin-top: -18vh;
}

.menu-search__input {
	display: flex;
	align-items: center;
	gap: 10px;
	padding: 12px 14px;
}

.menu-search__icon {
	color: #9aa7b4;
	flex-shrink: 0;
}

.menu-search__field {
	flex: 1;
	min-width: 0;
	border: none;
	outline: none;
	background: transparent;
	font-size: 15px;
	color: inherit;
}

.menu-search__list {
	max-height: 420px;
	min-height: 60px;
	overflow-y: auto;
	overflow-x: hidden;
}

.menu-search__empty {
	padding: 28px 16px;
	text-align: center;
	font-size: 13px;
	color: #9aa7b4;
}

.menu-search__item {
	display: flex;
	align-items: center;
	gap: 10px;
	padding: 9px 16px;
	font-size: 13px;
	color: #33445a;
	cursor: pointer;
}

.menu-search__item--active {
	background: color-mix(in srgb, var(--q-primary) 10%, transparent);
	color: var(--q-primary);
}

.menu-search__item-icon {
	flex: 0 0 auto;
	font-size: 15px;
	opacity: 0.85;
}

.menu-search__item-title {
	flex: 1;
	min-width: 0;
}

:global(.body--dark) .menu-search__item {
	color: rgba(255, 255, 255, 0.78);
}

:global(.body--dark) .menu-search__item--active {
	background: rgba(255, 255, 255, 0.1);
	color: #fff;
}
</style>

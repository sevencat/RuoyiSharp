<template>
	<template v-if="!item.hidden">
		<!-- 只有一个可见子项（或没有子项）→ 直接渲染成一级菜单项 -->
		<q-item
			v-if="hasOneShowingChild(item, item.children) && (!onlyOneChild.children || onlyOneChild.noShowingChildren) && !item.alwaysShow"
			clickable
			:to="resolvePath(onlyOneChild.path, onlyOneChild.query)"
			:active="isActive(resolvePath(onlyOneChild.path))"
			active-class="menu-item--active"
			class="menu-item"
			:style="isNest ? 'padding-left: 40px' : ''"
		>
			<q-item-section avatar class="menu-icon">
				<svg-icon
					v-if="onlyOneChild.meta?.icon || item.meta?.icon"
					:icon-class="onlyOneChild.meta?.icon || item.meta?.icon || ''"
				/>
				<q-icon v-else name="circle" size="8px" />
			</q-item-section>
			<q-item-section>
				<q-item-label class="ellipsis">{{ onlyOneChild.meta?.title }}</q-item-label>
			</q-item-section>
		</q-item>

		<!-- 多个子项 → 可展开分组 -->
		<q-expansion-item
			v-else
			:icon="undefined"
			:default-opened="defaultOpened"
			class="menu-group"
			:header-class="isNest ? 'menu-group__header menu-group__header--nest' : 'menu-group__header'"
		>
			<template #header>
				<q-item-section avatar class="menu-icon">
					<svg-icon v-if="item.meta?.icon" :icon-class="item.meta.icon" />
					<q-icon v-else name="folder" size="18px" />
				</q-item-section>
				<q-item-section>
					<q-item-label class="ellipsis">{{ item.meta?.title }}</q-item-label>
				</q-item-section>
			</template>

			<sidebar-item
				v-for="(child, index) in item.children"
				:key="child.path + index"
				:is-nest="true"
				:item="child"
				:base-path="resolvePath(child.path)"
			/>
		</q-expansion-item>
	</template>
</template>

<script setup lang="ts">
import type { RouteRecordRaw } from 'vue-router';
import { useRoute } from 'vue-router';
import { getNormalPath } from '@/utils/ruoyi';
import { isExternal } from '@/utils/validate';
import SvgIcon from '@/components/SvgIcon/index.vue';

const props = defineProps({
	item: {
		type: Object as PropType<RouteRecordRaw>,
		required: true
	},
	isNest: {
		type: Boolean,
		default: false
	},
	basePath: {
		type: String,
		default: ''
	},
	defaultOpened: {
		type: Boolean,
		default: false
	}
});

const route = useRoute();
const onlyOneChild = ref<any>({});

const hasOneShowingChild = (parent: RouteRecordRaw, children?: RouteRecordRaw[]) => {
	if (!children) {
		children = [];
	}
	const showingChildren = children.filter(item => {
		if (item.hidden) {
			return false;
		}
		onlyOneChild.value = item;
		return true;
	});

	// 只有一个可见子路由时，直接显示该子路由
	if (showingChildren.length === 1) {
		return true;
	}

	// 没有可见子路由时，显示父级本身
	if (showingChildren.length === 0) {
		onlyOneChild.value = { ...parent, path: '', noShowingChildren: true };
		return true;
	}

	return false;
};

const resolvePath = (routePath: string, routeQuery?: string): any => {
	if (isExternal(routePath)) {
		return routePath;
	}
	if (isExternal(props.basePath as string)) {
		return props.basePath;
	}
	if (routeQuery) {
		const query = JSON.parse(routeQuery);
		return {
			path: getNormalPath(props.basePath + '/' + routePath),
			query
		};
	}
	return getNormalPath(props.basePath + '/' + routePath);
};

/** 当前激活项判断：支持 meta.activeMenu 指定高亮项 */
const isActive = (target: any) => {
	const activePath = route.meta?.activeMenu || route.path;
	const targetPath = typeof target === 'string' ? target : target?.path;
	return targetPath && activePath === targetPath;
};
</script>

<style scoped>
.menu-item {
	min-height: 42px;
	border-radius: 8px;
	margin: 2px 8px;
	color: inherit;
}

.menu-item--active {
	background: color-mix(in srgb, var(--q-primary) 14%, transparent);
	color: var(--q-primary);
	font-weight: 500;
}

.menu-icon {
	min-width: 32px;
	color: inherit;
}

.menu-group {
	margin: 2px 0;
}

:deep(.menu-group__header) {
	min-height: 42px;
	border-radius: 8px;
	margin: 0 8px;
}

:deep(.menu-group__header--nest) {
	padding-left: 40px;
}
</style>

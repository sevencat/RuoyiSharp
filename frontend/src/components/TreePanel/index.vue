<template>
	<aside class="tree-panel" :class="{ 'tree-panel--collapsed': modelCollapsed }">
		<!-- 头部：标题 + 折叠按钮 -->
		<div class="tree-panel__header" @click="toggleCollapsed">
			<q-icon name="account_tree" size="18px" />
			<span v-show="!modelCollapsed" class="tree-panel__title ellipsis">{{ title }}</span>
			<q-icon
				v-show="!modelCollapsed"
				class="tree-panel__caret"
				:name="modelCollapsed ? 'chevron_left' : 'chevron_right'"
				size="18px"
			/>
		</div>

		<template v-if="!modelCollapsed">
			<div class="tree-panel__search">
				<q-input v-model="filterText" :placeholder="placeholder" dense outlined clearable>
					<template #prepend><q-icon name="search" size="18px" /></template>
				</q-input>
			</div>

			<q-scroll-area class="tree-panel__body">
				<q-tree
					ref="treeRef"
					:nodes="treeNodes"
					node-key="__key"
					label-key="__label"
					children-key="__children"
					:selected="selectedKey"
					:filter="filterText"
					:filter-method="internalFilterNode"
					default-expand-all
					no-selection-unset
					class="tree-panel__tree"
					@update:selected="onSelected"
				>
					<!-- 用 default-header 替换默认标签，避免 QTree 再渲染一遍 node.label -->
					<template #default-header="scope">
						<span class="tree-node" :class="{ 'tree-node--disabled': scope.node.__disabled }">
							<span class="ellipsis">{{ scope.node.__label }}</span>
							<q-icon v-if="scope.node.__disabled" name="block" size="14px" class="tree-node__blocked">
								<q-tooltip>停用</q-tooltip>
							</q-icon>
						</span>
					</template>
				</q-tree>
			</q-scroll-area>
		</template>
	</aside>
</template>

<script setup lang="ts">
import { computed, ref, shallowRef, watch } from 'vue';

defineOptions({ name: 'TreePanel' });

const props = withDefaults(
	defineProps<{
		title: string;
		placeholder?: string;
		data: any[];
		nodeKey?: string;
		treeProps?: Record<string, string>;
		disabledField?: string;
		filterField?: string;
		filterNodeMethod?: (value: string, data: any) => boolean;
		collapsed?: boolean;
	}>(),
	{
		placeholder: '请输入名称',
		nodeKey: 'id',
		treeProps: () => ({ label: 'label', children: 'children' }),
		disabledField: 'disabled',
		filterField: 'label',
		collapsed: false
	}
);

const emit = defineEmits<{
	'update:collapsed': [value: boolean];
	'node-click': [data: any, node: any, component: any];
}>();

const treeRef = ref();
const filterText = ref('');
const selectedKey = ref<string | null>(null);

const modelCollapsed = computed({
	get: () => props.collapsed,
	set: (val: boolean) => emit('update:collapsed', val)
});

const labelField = computed(() => props.treeProps?.label ?? 'label');
const childrenField = computed(() => props.treeProps?.children ?? 'children');
const valueField = computed(() => props.treeProps?.value ?? props.nodeKey);

/** QTree 需要稳定的 key 与内部字段名，这里做一次轻量映射，同时保留原始数据引用 */
const rawByKey = new Map<string, any>();
const toQTreeNodes = (nodes: any[]): any[] => {
	return (nodes ?? []).map(node => {
		const key = String(node?.[valueField.value] ?? node?.[props.nodeKey]);
		rawByKey.set(key, node);
		const children = node?.[childrenField.value];
		return {
			__key: key,
			__label: node?.[labelField.value],
			__disabled: props.disabledField ? Boolean(node?.[props.disabledField]) : false,
			__children: Array.isArray(children) && children.length ? toQTreeNodes(children) : undefined
		};
	});
};

const treeNodes = shallowRef<any[]>([]);

watch(
	() => props.data,
	data => {
		rawByKey.clear();
		treeNodes.value = toQTreeNodes(data ?? []);
	},
	{ immediate: true, deep: false }
);

const internalFilterNode = (node: any, filter: string) => {
	const raw = rawByKey.get(node.__key) ?? {};
	if (props.filterNodeMethod) {
		return props.filterNodeMethod(filter, raw);
	}
	if (!filter) return true;
	return String(node.__label ?? '').indexOf(filter) !== -1;
};

const toggleCollapsed = () => {
	modelCollapsed.value = !modelCollapsed.value;
};

const onSelected = (key: string | null) => {
	if (!key) return;
	const raw = rawByKey.get(String(key));
	if (!raw) return;
	if (props.disabledField && raw[props.disabledField]) {
		selectedKey.value = null;
		return;
	}
	selectedKey.value = String(key);
	emit('node-click', raw, { key, label: raw[labelField.value] }, null);
};

const setCurrentKey = (key: any) => {
	selectedKey.value = key === undefined || key === null ? null : String(key);
};

/** 兼容原接口：调用方用它算剩余栅格数，这里保留但改为 flex 布局后不再使用 */
const contentSpan = computed(() => 24);

defineExpose({ treeRef, contentSpan, setCurrentKey });
</script>

<style scoped>
.tree-panel {
	display: flex;
	flex-direction: column;
	width: 260px;
	flex: 0 0 260px;
	height: 100%;
	min-height: 0;
	background: #fff;
	border-radius: 12px;
	border: 1px solid rgba(0, 0, 0, 0.07);
	overflow: hidden;
	transition: flex-basis 0.22s ease, width 0.22s ease;
}

.tree-panel--collapsed {
	width: 52px;
	flex: 0 0 52px;
}

.tree-panel__header {
	display: flex;
	align-items: center;
	gap: 8px;
	height: 48px;
	padding: 0 14px;
	flex-shrink: 0;
	cursor: pointer;
	user-select: none;
	border-bottom: 1px solid rgba(0, 0, 0, 0.06);
	color: #33445a;
}

.tree-panel--collapsed .tree-panel__header {
	justify-content: center;
	padding: 0;
}

.tree-panel__title {
	flex: 1;
	font-size: 14px;
	font-weight: 600;
}

.tree-panel__caret {
	color: #9aa7b4;
}

.tree-panel__search {
	padding: 10px 12px 6px;
	flex-shrink: 0;
}

.tree-panel__body {
	flex: 1;
	min-height: 0;
}

.tree-panel__tree {
	padding: 4px 8px 12px;
}

.tree-node {
	display: flex;
	align-items: center;
	gap: 6px;
	min-width: 0;
	font-size: 13px;
}

.tree-node--disabled {
	color: #c10015;
}

.tree-node__blocked {
	color: #c10015;
	flex: 0 0 auto;
}
</style>

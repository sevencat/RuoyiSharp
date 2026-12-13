<template>
	<div class="data-table" :class="{ 'data-table--fill': fill }">
		<vxe-table
			ref="tableRef"
			v-bind="$attrs"
			:data="data"
			:loading="loading"
			:height="resolvedHeight"
			:max-height="resolvedMaxHeight"
			border
			show-overflow
			:row-config="{ isHover: true, ...(rowConfig || {}) }"
		>
			<!-- 透传列定义与自定义插槽 -->
			<slot />
		</vxe-table>
	</div>
</template>

<script setup lang="ts">
import { computed, ref } from 'vue';
import type { VxeTableInstance } from 'vxe-table';

defineOptions({ name: 'DataTable', inheritAttrs: false });

/**
 * 通用数据表格
 *
 * 设计目标：替代原项目里 useFullHeightTable（298 行 DOM 补丁）的做法。
 * vxe-table 原生支持 `height="auto"`，只要父容器有确定高度就能自动撑满并内部滚动，
 * 因此这里只需要保证外层是 flex 容器即可。
 *
 * 用法与原 el-table 迁移成本最低：列用 <vxe-column field="x" title="y">，
 * 单元格插槽用 #default="scope"（scope.row 与原 EL 一致）。
 */
const props = withDefaults(
	defineProps<{
		data: any[];
		loading?: boolean;
		/** 撑满父容器高度并内部滚动 */
		fill?: boolean;
		height?: number | string;
		maxHeight?: number | string;
		rowConfig?: Record<string, any>;
	}>(),
	{
		loading: false,
		fill: false,
		height: undefined,
		maxHeight: undefined,
		rowConfig: undefined
	}
);

const tableRef = ref<VxeTableInstance>();

const resolvedHeight = computed(() => {
	if (props.height !== undefined) return props.height;
	return props.fill ? 'auto' : undefined;
});

const resolvedMaxHeight = computed(() => {
	if (props.fill) return undefined;
	return props.maxHeight;
});

defineExpose({ tableRef });
</script>

<style scoped>
.data-table {
	width: 100%;
}

.data-table--fill {
	flex: 1;
	min-height: 0;
	display: flex;
	flex-direction: column;
	/* flex 布局在极窄或未定高容器里会退化，这里给一个下限避免表格塌成一行 */
	min-height: 260px;
}

/* vxe 的 height="auto" 依赖父容器的确定高度 */
.data-table--fill :deep(.vxe-table) {
	flex: 1;
	min-height: 0;
}
</style>

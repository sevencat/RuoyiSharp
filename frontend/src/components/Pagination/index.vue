<template>
	<div v-show="!hidden" class="pagination-bar">
		<div class="pagination-bar__total">
			共 <span class="pagination-bar__num">{{ total }}</span> 条
		</div>

		<div class="pagination-bar__controls">
			<q-select
				:model-value="limit"
				:options="pageSizeOptions"
				dense
				outlined
				emit-value
				map-options
				class="pagination-bar__size"
				@update:model-value="handleSizeChange"
			/>

			<q-pagination
				:model-value="page"
				:max="maxPage"
				:max-pages="pagerCount"
				:boundary-numbers="false"
				:direction-links="true"
				:ellipses="true"
				color="primary"
				active-color="primary"
				active-design="unelevated"
				flat
				gutter="4px"
				size="sm"
				@update:model-value="handleCurrentChange"
			/>
		</div>
	</div>
</template>

<script setup lang="ts">
import { computed } from 'vue';
import { scrollTo } from '@/utils/scroll-to';

defineOptions({ name: 'Pagination' });

const props = withDefaults(
	defineProps<{
		total: number;
		page?: number;
		limit?: number;
		pageSizes?: number[];
		/** 移动端页码按钮数量 */
		pagerCount?: number;
		autoScroll?: boolean;
		hidden?: boolean;
	}>(),
	{
		page: 1,
		limit: 20,
		pageSizes: () => [10, 20, 30, 50],
		pagerCount: () => (window.innerWidth < 992 ? 5 : 7),
		autoScroll: true,
		hidden: false
	}
);

const emit = defineEmits(['update:page', 'update:limit', 'pagination']);

const pageSizeOptions = computed(() =>
	props.pageSizes.map(size => ({ label: `${size} 条/页`, value: size }))
);

const maxPage = computed(() => Math.max(1, Math.ceil((props.total || 0) / (props.limit || 20))));

const handleSizeChange = (val: number) => {
	const nextPage = props.page * val > props.total ? 1 : props.page;
	emit('update:limit', val);
	if (nextPage !== props.page) {
		emit('update:page', nextPage);
	}
	emit('pagination', { page: nextPage, limit: val });
	if (props.autoScroll) {
		scrollTo(0, 800);
	}
};

const handleCurrentChange = (val: number) => {
	emit('update:page', val);
	emit('pagination', { page: val, limit: props.limit });
	if (props.autoScroll) {
		scrollTo(0, 800);
	}
};
</script>

<style scoped>
.pagination-bar {
	display: flex;
	align-items: center;
	justify-content: space-between;
	gap: 16px;
	flex-wrap: wrap;
	padding-top: 12px;
	margin-top: 14px;
	border-top: 1px solid rgba(0, 0, 0, 0.07);
}

.pagination-bar__total {
	font-size: 13px;
	color: #6b7785;
}

.pagination-bar__num {
	font-weight: 600;
	color: var(--q-primary);
}

.pagination-bar__controls {
	display: flex;
	align-items: center;
	gap: 12px;
	margin-left: auto;
}

.pagination-bar__size {
	width: 110px;
}
</style>

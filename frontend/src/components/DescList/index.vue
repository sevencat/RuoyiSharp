<template>
	<div class="desc-list" :style="{ '--desc-cols': column }">
		<div
			v-for="item in items"
			:key="item.label"
			class="desc-list__item"
			:class="{ 'desc-list__item--span': (item.span ?? 1) >= column }"
		>
			<div class="desc-list__label">{{ item.label }}</div>
			<div class="desc-list__value">
				<slot :name="item.prop || item.label" :item="item">{{ item.value ?? '-' }}</slot>
			</div>
		</div>
	</div>
</template>

<script setup lang="ts">
defineOptions({ name: 'DescList' });

/**
 * 轻量描述列表（替代散落各处的 el-descriptions）
 *
 * 用法：
 *   <desc-list :items="[{label:'用户名称', value: info.nickName}]" :column="2" />
 * 需要自定义渲染时用插槽，插槽名取 item.prop（未提供则用 label）：
 *   <template #status> <q-badge .../> </template>
 */
withDefaults(
	defineProps<{
		items: Array<{ label: string; value?: any; prop?: string; span?: number }>;
		column?: number;
	}>(),
	{ column: 2 }
);
</script>

<style scoped>
.desc-list {
	display: grid;
	grid-template-columns: repeat(var(--desc-cols, 2), minmax(0, 1fr));
	border: 1px solid rgba(0, 0, 0, 0.07);
	border-radius: 10px;
	overflow: hidden;
	background: #fff;
}

.desc-list__item {
	display: flex;
	min-width: 0;
	border-bottom: 1px solid rgba(0, 0, 0, 0.06);
}

.desc-list__item--span {
	grid-column: 1 / -1;
}

.desc-list__label {
	display: flex;
	align-items: center;
	width: 110px;
	flex-shrink: 0;
	padding: 10px 14px;
	background: #f7f9fb;
	color: #5b6b7c;
	font-size: 13px;
	border-right: 1px solid rgba(0, 0, 0, 0.06);
}

.desc-list__value {
	display: flex;
	align-items: center;
	flex: 1;
	min-width: 0;
	padding: 10px 14px;
	font-size: 13px;
	color: #1a2332;
	word-break: break-word;
}
</style>

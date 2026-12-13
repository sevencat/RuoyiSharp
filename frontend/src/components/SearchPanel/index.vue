<template>
	<q-card flat bordered class="crud-search">
		<!-- 头部始终可见：折叠后仍能点这里展开回来 -->
		<div class="crud-search__head" :class="{ 'crud-search__head--clickable': collapsible }" @click="toggle">
			<span class="crud-search__title">{{ title }}</span>
			<q-icon v-if="collapsible" :name="show ? 'expand_less' : 'expand_more'" size="20px" class="crud-search__caret" />
		</div>

		<!-- 只折叠表单区域，头部保留，避免“折叠后再也点不开” -->
		<el-form v-show="show" ref="formRef" :model="model" :inline="true" class="crud-search__form">
			<slot />
		</el-form>
	</q-card>
</template>

<script setup lang="ts">
defineOptions({ name: 'SearchPanel' });

/**
 * 查询条件面板
 *
 * 统一各列表页的“筛选条件”卡片外观与折叠交互，内部仍使用 Element Plus 的 el-form，
 * 这样 rules / resetFields / 校验行为与原项目完全一致。
 *
 * 折叠用 v-show 而非 v-if：el-form 实例始终存在，折叠状态下 resetFields 依然有效。
 */
const props = withDefaults(
	defineProps<{
		model: Record<string, any>;
		title?: string;
		collapsible?: boolean;
	}>(),
	{
		title: '筛选条件',
		collapsible: true
	}
);

const show = defineModel<boolean>('show', { default: true });
const formRef = defineModel<ElFormInstance | undefined>('formRef', { default: undefined });

const toggle = () => {
	if (props.collapsible) {
		show.value = !show.value;
	}
};

defineExpose({ formRef });
</script>

<style scoped>
.crud-search {
	border-radius: 12px;
	background: #fff;
	padding: 4px 16px 4px;
	flex-shrink: 0;
}

.crud-search__head {
	display: flex;
	align-items: center;
	justify-content: space-between;
	min-height: 38px;
	padding: 6px 0;
	user-select: none;
}

.crud-search__head--clickable {
	cursor: pointer;
}

.crud-search__title {
	font-size: 14px;
	font-weight: 600;
	color: #1a2332;
}

.crud-search__caret {
	color: #9aa7b4;
}

.crud-search__form {
	display: flex;
	flex-wrap: wrap;
	gap: 0 8px;
	padding-bottom: 2px;
}
</style>

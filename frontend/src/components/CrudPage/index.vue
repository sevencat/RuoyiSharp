<template>
	<div class="crud-page">
		<!-- 可选左侧树 -->
		<slot name="tree" />

		<div class="crud-main">
			<slot name="search" />

			<q-card flat bordered class="crud-table-card">
				<div class="crud-toolbar">
					<div class="crud-toolbar__left">
						<slot name="toolbar" />
					</div>
					<div class="crud-toolbar__right">
						<slot name="toolbar-right" />
					</div>
				</div>

				<div class="crud-table-card__body">
					<slot name="table" />
				</div>

				<slot name="pagination" />
			</q-card>
		</div>
	</div>
</template>

<script setup lang="ts">
defineOptions({ name: 'CrudPage' });

/**
 * 列表页统一骨架
 *
 * 结构：可选左侧面板（部门树）+ 右侧「筛选条件 / 工具条 / 表格 / 分页」纵向布局。
 * 高度按视口铺满，表格区域 flex:1，配合 DataTable 的 fill 实现内部滚动。
 */
</script>

<style scoped>
.crud-page {
	display: flex;
	gap: 12px;
	height: calc(100vh - 56px);
	padding: 12px;
	box-sizing: border-box;
	overflow: hidden;
}

.crud-main {
	display: flex;
	flex-direction: column;
	gap: 12px;
	flex: 1;
	min-width: 0;
	min-height: 0;
}

.crud-table-card {
	display: flex;
	flex-direction: column;
	flex: 1;
	min-height: 0;
	padding: 12px 16px;
	border-radius: 12px;
	background: #fff;
}

.crud-toolbar {
	display: flex;
	align-items: center;
	justify-content: space-between;
	gap: 8px;
	padding-bottom: 10px;
	flex-wrap: wrap;
	flex-shrink: 0;
}

.crud-toolbar__left,
.crud-toolbar__right {
	display: flex;
	align-items: center;
	gap: 8px;
	flex-wrap: wrap;
}

.crud-table-card__body {
	flex: 1;
	min-height: 0;
	display: flex;
	flex-direction: column;
}

@media (max-width: 900px) {
	.crud-page {
		flex-direction: column;
		height: auto;
		min-height: calc(100vh - 56px);
		overflow: visible;
	}

	/* 移动端不再追求内部滚动，让表格按内容高度自然展开 */
	.crud-table-card {
		min-height: 420px;
	}

	.crud-table-card__body {
		min-height: 320px;
	}
}
</style>

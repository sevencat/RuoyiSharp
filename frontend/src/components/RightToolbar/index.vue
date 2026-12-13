<template>
	<div class="right-toolbar">
		<q-btn
			v-if="search"
			round
			flat
			dense
			:icon="showSearch ? 'visibility_off' : 'search'"
			class="right-toolbar__btn"
			@click="toggleSearch"
		>
			<q-tooltip>{{ showSearch ? '隐藏搜索' : '显示搜索' }}</q-tooltip>
		</q-btn>

		<q-btn round flat dense icon="refresh" class="right-toolbar__btn" @click="refresh">
			<q-tooltip>刷新</q-tooltip>
		</q-btn>

		<template v-if="columns">
			<q-btn round flat dense icon="view_column" class="right-toolbar__btn">
				<q-tooltip>显示/隐藏列</q-tooltip>
				<q-menu anchor="bottom right" self="top right" :offset="[0, 8]">
					<div class="column-menu">
						<div class="column-menu__title">显示/隐藏列</div>
						<q-separator />
						<div class="column-menu__list">
							<q-checkbox
								v-for="(col, index) in columns"
								:key="col.key ?? index"
								v-model="col.visible"
								dense
								:label="col.label"
								class="column-menu__item"
								@update:model-value="saveStorage"
							/>
						</div>
					</div>
				</q-menu>
			</q-btn>
		</template>
	</div>
</template>

<script setup lang="ts">
import { onMounted } from 'vue';
import cache from '@/plugins/cache';

defineOptions({ name: 'RightToolbar' });

const props = defineProps({
	showSearch: { type: Boolean, default: true },
	columns: { type: Array as PropType<FieldOption[]>, default: undefined },
	search: { type: Boolean, default: true },
	/** 列显隐状态记忆的 localStorage key（传入则启用记忆） */
	storageKey: { type: String, default: '' }
});

const emits = defineEmits(['update:showSearch', 'queryTable']);

const toggleSearch = () => {
	emits('update:showSearch', !props.showSearch);
};

const refresh = () => {
	emits('queryTable');
};

/** 将当前列显隐状态持久化到 localStorage */
const saveStorage = () => {
	if (!props.storageKey) return;
	try {
		const state: Record<string, boolean> = {};
		props.columns?.forEach((col, index) => {
			state[index] = col.visible;
		});
		cache.local.setJSON(props.storageKey, state);
	} catch {
		// 忽略存储异常（隐私模式等）
	}
};

onMounted(() => {
	if (props.storageKey) {
		try {
			const saved = cache.local.getJSON(props.storageKey);
			if (saved && typeof saved === 'object') {
				props.columns?.forEach((col, index) => {
					if (saved[index] !== undefined) col.visible = saved[index];
				});
			}
		} catch {
			// 忽略读取异常
		}
	}
});
</script>

<style scoped>
.right-toolbar {
	display: flex;
	align-items: center;
	gap: 4px;
	margin-left: 4px;
}

.right-toolbar__btn {
	color: #5b6b7c;
}

.column-menu {
	width: 200px;
}

.column-menu__title {
	padding: 10px 14px;
	font-weight: 600;
	font-size: 13px;
	color: #1a2332;
}

.column-menu__list {
	display: flex;
	flex-direction: column;
	padding: 6px 10px 10px;
	max-height: 320px;
	overflow: auto;
}

.column-menu__item {
	font-size: 13px;
}
</style>

<template>
	<div class="icon-select" :style="{ width }">
		<!-- 触发器：显示当前图标 + 名称 -->
		<div class="icon-select__trigger" @click="menuOpen = !menuOpen">
			<svg-icon :icon-class="modelValue || 'system'" class="icon-select__preview" />
			<span class="icon-select__name ellipsis">{{ modelValue || '点击选择图标' }}</span>
			<q-icon :name="menuOpen ? 'expand_less' : 'expand_more'" size="18px" />
		</div>

		<q-menu v-model="menuOpen" anchor="bottom left" self="top left" :offset="[0, 6]" class="icon-select__menu">
			<div class="icon-select__panel">
				<q-input v-model="filterValue" placeholder="搜索图标" dense outlined clearable autofocus>
					<template #prepend><q-icon name="search" size="18px" /></template>
				</q-input>

				<div class="icon-select__hint">也可以直接输入 Iconify 图标名（含冒号，如 mdi:account）</div>
				<div class="icon-select__custom">
					<q-input v-model="customIcon" placeholder="例如：mdi:account-circle-outline" dense outlined clearable />
					<q-btn color="primary" outline no-caps dense label="使用" @click="applyCustomIcon" />
				</div>

				<q-separator class="q-my-sm" />

				<q-scroll-area class="icon-select__scroll">
					<div class="icon-select__grid">
						<div
							v-for="iconName in iconNames"
							:key="iconName"
							class="icon-select__item"
							:class="{ 'icon-select__item--active': modelValue === iconName }"
							:title="iconName"
							@click="selectedIcon(iconName)"
						>
							<svg-icon :icon-class="iconName" />
						</div>
					</div>
					<div v-if="!iconNames.length" class="text-grey-6 text-caption q-pa-md text-center">
						没有匹配的图标
					</div>
				</q-scroll-area>
			</div>
		</q-menu>
	</div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import SvgIcon from '@/components/SvgIcon/index.vue';
import icons from './requireIcons';

defineOptions({ name: 'IconSelect' });

const props = withDefaults(
	defineProps<{
		modelValue: string;
		width?: string;
	}>(),
	{ width: '300px' }
);

const emit = defineEmits(['update:modelValue']);

const menuOpen = ref(false);
const filterValue = ref('');
const customIcon = ref('');

const iconNames = computed(() => {
	const keyword = filterValue.value.trim();
	return keyword ? icons.filter(name => name.includes(keyword)) : icons;
});

const selectedIcon = (iconName: string) => {
	emit('update:modelValue', iconName);
	menuOpen.value = false;
};

const applyCustomIcon = () => {
	const value = customIcon.value.trim();
	if (!value) return;
	emit('update:modelValue', value);
	menuOpen.value = false;
};

watch(
	() => props.modelValue,
	value => {
		customIcon.value = value?.includes(':') ? value : '';
	},
	{ immediate: true }
);
</script>

<style scoped>
.icon-select {
	position: relative;
}

.icon-select__trigger {
	display: flex;
	align-items: center;
	gap: 8px;
	height: 32px;
	padding: 0 10px;
	border: 1px solid #dcdfe6;
	border-radius: 4px;
	background: #fff;
	cursor: pointer;
	transition: border-color 0.2s;
}

.icon-select__trigger:hover {
	border-color: var(--q-primary);
}

.icon-select__preview {
	flex: 0 0 auto;
	font-size: 16px;
	color: #5b6b7c;
}

.icon-select__name {
	flex: 1;
	min-width: 0;
	font-size: 13px;
	color: #1a2332;
}

.icon-select__menu {
	max-width: 92vw;
}

.icon-select__panel {
	width: 440px;
	max-width: 92vw;
	padding: 12px;
}

.icon-select__hint {
	margin: 10px 0 6px;
	font-size: 12px;
	font-weight: 600;
	color: #9aa7b4;
}

.icon-select__custom {
	display: grid;
	grid-template-columns: minmax(0, 1fr) auto;
	gap: 8px;
}

.icon-select__scroll {
	height: 240px;
}

.icon-select__grid {
	display: grid;
	grid-template-columns: repeat(auto-fill, minmax(46px, 1fr));
	gap: 8px;
	padding: 2px;
}

.icon-select__item {
	display: flex;
	align-items: center;
	justify-content: center;
	height: 44px;
	border: 1px solid rgba(0, 0, 0, 0.08);
	border-radius: 10px;
	background: #fff;
	font-size: 18px;
	color: #5b6b7c;
	cursor: pointer;
	transition: all 0.18s ease;
}

.icon-select__item:hover {
	border-color: var(--q-primary);
	color: var(--q-primary);
	background: rgba(25, 118, 210, 0.06);
	transform: translateY(-1px);
}

.icon-select__item--active {
	border-color: var(--q-primary);
	color: var(--q-primary);
	background: rgba(25, 118, 210, 0.12);
}
</style>

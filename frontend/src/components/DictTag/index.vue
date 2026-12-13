<template>
	<div class="dict-tag">
		<template v-for="item in options" :key="item.value">
			<template v-if="isValueMatch(item.value)">
				<span v-if="!item.elTagType && !item.elTagClass" :class="item.elTagClass">{{ item.label }}</span>
				<q-chip
					v-else
					dense
					square
					:color="chipColor(item.elTagType)"
					:text-color="chipTextColor(item.elTagType)"
					:class="item.elTagClass"
					class="dict-tag__chip"
				>
					{{ item.label }}
				</q-chip>
			</template>
		</template>
		<template v-if="unmatch && showValue">{{ unmatchArray }}</template>
	</div>
</template>

<script setup lang="ts">
import { computed } from 'vue';

defineOptions({ name: 'DictTag' });

const props = withDefaults(
	defineProps<{
		options: Array<DictDataOption>;
		value: number | string | Array<number | string>;
		showValue?: boolean;
		separator?: string;
	}>(),
	{
		showValue: true,
		separator: ','
	}
);

const values = computed(() => {
	if (props.value === '' || props.value === null || typeof props.value === 'undefined') return [];
	if (typeof props.value === 'number' || typeof props.value === 'boolean') return [props.value];
	return Array.isArray(props.value) ? props.value.map(item => '' + item) : String(props.value).split(props.separator);
});

const isValueMatch = (itemValue: any) => values.value.some(val => val == itemValue);

const unmatch = computed(() => {
	if (!props.options?.length || props.value === '' || props.value === null || typeof props.value === 'undefined') {
		return false;
	}
	return values.value.some(item => !props.options.some(v => v.value == item));
});

const unmatchArray = computed(() => {
	const list: Array<string | number> = [];
	if (props.value !== '' && props.value !== null && typeof props.value !== 'undefined') {
		values.value.forEach(item => {
			if (!props.options.some(v => v.value === item)) list.push(item);
		});
	}
	return list.length ? list.reduce((pre, cur) => pre + ' ' + cur) : '';
});

/** Element Plus 的语义色 → Quasar 色 */
const chipColor = (type?: ElTagType) => {
	switch (type) {
		case 'success':
			return 'green-1';
		case 'info':
			return 'grey-3';
		case 'warning':
			return 'orange-1';
		case 'danger':
			return 'red-1';
		default:
			return 'blue-1';
	}
};

const chipTextColor = (type?: ElTagType) => {
	switch (type) {
		case 'success':
			return 'green-9';
		case 'info':
			return 'grey-8';
		case 'warning':
			return 'orange-9';
		case 'danger':
			return 'red-9';
		default:
			return 'blue-9';
	}
};
</script>

<style scoped>
.dict-tag {
	display: inline-flex;
	align-items: center;
	flex-wrap: wrap;
	gap: 4px;
}

.dict-tag__chip {
	margin: 0;
	font-size: 12px;
}
</style>

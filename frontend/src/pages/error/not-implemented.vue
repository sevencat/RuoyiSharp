<template>
	<q-page class="q-page--pad flex flex-center">
		<div class="text-center">
			<q-icon name="widgets" size="48px" color="grey-5" />
			<div class="text-h6 q-mt-md">页面未实现</div>
			<div class="text-body2 text-grey-7 q-mt-sm">
				路由 <code>{{ route.path }}</code> 已注册，但组件文件尚未创建。
			</div>
			<div class="text-caption text-grey-6 q-mt-md">
				请在
				<code>src/pages/{{ componentHint }}</code>
				下创建页面，目录层级必须与后端菜单表的 component 字段一致。
			</div>
		</div>
	</q-page>
</template>

<script setup lang="ts">
import { computed } from 'vue';
import { useRoute } from 'vue-router';

const route = useRoute();

/** 从 path 反推可能的文件位置，便于定位缺失的页面 */
const componentHint = computed(() => {
	const p = route.path.replace(/^\//, '');
	return p ? `${p}/index.vue` : 'index.vue';
});
</script>

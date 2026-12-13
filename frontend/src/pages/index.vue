<template>
	<q-page class="q-page--pad home-page">
		<!-- 欢迎条 -->
		<div class="row items-center q-gutter-md q-mb-md">
			<q-avatar size="52px" color="primary" text-color="white">
				<img v-if="userStore.avatar" :src="userStore.avatar" alt="avatar" />
				<q-icon v-else name="person" />
			</q-avatar>
			<div>
				<div class="text-h6">{{ greeting }}，{{ userStore.nickname || '访客' }}</div>
				<div class="text-caption text-grey-7">
					{{ userStore.roles.join(' / ') || '—' }} · 今天也很适合写代码
				</div>
			</div>
		</div>

		<!-- 统计卡 -->
		<div class="row q-col-gutter-md">
			<div v-for="stat in stats" :key="stat.label" class="col-12 col-sm-6 col-md-3">
				<q-card flat bordered class="q-pa-md home-stat">
					<q-icon :name="stat.icon" size="22px" :color="stat.color" />
					<div class="text-h5 q-mt-sm">{{ stat.value }}</div>
					<div class="text-caption text-grey-7">{{ stat.label }}</div>
				</q-card>
			</div>
		</div>

		<!-- 项目矩阵 -->
		<q-card flat bordered class="q-mt-md q-pa-lg">
			<div class="text-subtitle1 text-weight-medium q-mb-md">项目矩阵</div>
			<div class="row q-col-gutter-md">
				<div v-for="product in products" :key="product.name" class="col-12 col-md-6">
					<div class="home-product">
						<div class="row items-start justify-between">
							<div>
								<div class="text-subtitle2 text-weight-medium">{{ product.name }}</div>
								<div class="text-caption text-grey-7 q-mt-xs">{{ product.summary }}</div>
							</div>
							<q-badge color="grey-3" text-color="grey-9" :label="product.version" />
						</div>

						<div class="row q-gutter-xs q-mt-sm">
							<q-chip v-for="tag in product.tags" :key="tag" dense square size="sm" color="blue-1" text-color="blue-9">
								{{ tag }}
							</q-chip>
						</div>

						<div v-if="product.primaryUrl || product.secondaryUrl" class="row q-gutter-sm q-mt-md">
							<q-btn
								v-if="product.primaryUrl"
								color="primary"
								outline
								dense
								no-caps
								:label="product.primaryLabel"
								@click="goTarget(product.primaryUrl)"
							/>
							<q-btn
								v-if="product.secondaryUrl"
								flat
								dense
								no-caps
								color="grey-8"
								:label="product.secondaryLabel"
								@click="goTarget(product.secondaryUrl)"
							/>
						</div>
					</div>
				</div>
			</div>
		</q-card>

		<!-- 前端栈 -->
		<q-card flat bordered class="q-mt-md q-pa-lg">
			<div class="text-subtitle1 text-weight-medium q-mb-sm">当前前端栈</div>
			<div class="row q-gutter-sm">
				<q-chip v-for="tech in stack" :key="tech" dense square color="grey-3" text-color="grey-9">
					{{ tech }}
				</q-chip>
			</div>
		</q-card>
	</q-page>
</template>

<script setup lang="ts" name="Index">
import { computed } from 'vue';
import { usePermissionStore } from '@/store/modules/permission';
import { useUserStore } from '@/store/modules/user';

const userStore = useUserStore();
const permissionStore = usePermissionStore();

const greeting = computed(() => {
	const hour = new Date().getHours();
	if (hour < 6) return '夜深了';
	if (hour < 12) return '早上好';
	if (hour < 14) return '中午好';
	if (hour < 18) return '下午好';
	return '晚上好';
});

const stats = computed(() => [
	{ label: '可访问菜单', value: permissionStore.sidebarRouters.length, icon: 'menu', color: 'primary' },
	{ label: '用户角色', value: userStore.roles.length, icon: 'badge', color: 'teal' },
	{ label: '权限点', value: userStore.permissions.length, icon: 'key', color: 'orange' },
	{ label: '已注册路由', value: permissionStore.routes.length, icon: 'account_tree', color: 'purple' }
]);

const products = [
	{
		name: 'RuoyiSharp',
		version: 'C# / ASP.NET Core',
		summary: '本系统：前端 Quasar + vxe-table + Element Plus 混合栈，后端 C# 零改动直连，开箱即用。',
		tags: ['Quasar 2', 'vxe-table', 'Vite 8', 'FreeSql'],
		primaryLabel: '返回首页',
		primaryUrl: '',
		secondaryLabel: '',
		secondaryUrl: ''
	},
	{
		name: 'RuoYi-Vue-Plus（上游参考）',
		version: 'v6.0.0',
		summary: '上游开源项目，本系统保留其业务接口、权限模型与菜单结构，便于对照与后续合并。',
		tags: ['Vue 3', 'Element Plus', 'Spring Boot', 'Sa-Token'],
		primaryLabel: '访问 GitHub',
		primaryUrl: 'https://github.com/dromara/RuoYi-Vue-Plus',
		secondaryLabel: '查看文档',
		secondaryUrl: 'https://plus-doc.dromara.org/#/ruoyi-vue-plus/changlog'
	}
];

const stack = ['Quasar 2.36', 'Vue 3.5', 'vxe-table 4.20', 'Element Plus 2.14', 'Vite 8', 'Pinia 4'];

const goTarget = (url: string) => {
	if (!url) return;
	window.open(url, '_blank');
};
</script>

<style scoped>
.home-page {
	max-width: 1400px;
}

.home-stat {
	border-radius: 12px;
}

.home-product {
	display: flex;
	flex-direction: column;
	height: 100%;
	padding: 14px;
	border: 1px solid rgba(0, 0, 0, 0.07);
	border-radius: 10px;
	background: #fafbfc;
}
</style>

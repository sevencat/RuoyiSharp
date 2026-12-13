<template>
	<q-dialog v-model="visible" position="right" full-height @hide="info = null">
		<q-card class="user-view-card">
			<div class="user-view-card__header">
				<span class="text-subtitle1 text-weight-medium">用户信息详情</span>
				<q-btn flat dense round icon="close" v-close-popup />
			</div>

			<q-scroll-area class="user-view-card__body">
				<div v-if="loading" class="flex flex-center q-pa-xl">
					<q-spinner-dots color="primary" size="32px" />
				</div>

				<template v-else-if="info">
					<desc-list :items="baseItems" :column="2" class="q-mb-md">
						<template #status>
							<q-badge :color="info.status === '0' ? 'positive' : 'negative'" :label="statusLabel" />
						</template>
					</desc-list>

					<desc-list :items="extraItems" :column="2" />
				</template>

				<div v-else class="text-grey-6 q-pa-lg">暂无数据</div>
			</q-scroll-area>
		</q-card>
	</q-dialog>
</template>

<script setup lang="ts">
import type { PostVO } from '@/api/system/post/types';
import type { RoleVO } from '@/api/system/role/types';
import type { UserVO } from '@/api/system/user/types';
import api from '@/api/system/user';
import { useDict } from '@/utils/dict';
import { selectDictLabel } from '@/utils/ruoyi';

defineOptions({ name: 'UserViewDrawer' });

const { sys_normal_disable, sys_user_gender } = toRefs<any>(useDict('sys_normal_disable', 'sys_user_gender'));

const visible = ref(false);
const loading = ref(false);
const info = ref<UserVO | null>(null);
const postOptions = ref<PostVO[]>([]);
const roleOptions = ref<RoleVO[]>([]);
const postIds = ref<string[]>([]);
const roleIds = ref<string[]>([]);

const statusLabel = computed(() => selectDictLabel(sys_normal_disable.value, info.value?.status ?? ''));

const postNames = computed(() => {
	if (!postOptions.value.length || !postIds.value.length) return '';
	return postOptions.value
		.filter(p => postIds.value.includes(String(p.postId)))
		.map(p => p.postName)
		.join('、');
});

const roleNames = computed(() => {
	if (!roleOptions.value.length || !roleIds.value.length) return '';
	return roleOptions.value
		.filter(r => roleIds.value.includes(String(r.roleId)))
		.map(r => r.roleName)
		.join('、');
});

const baseItems = computed(() => [
	{ label: '用户名称', value: info.value?.nickName },
	{ label: '归属部门', value: info.value?.deptName || info.value?.dept?.deptName },
	{ label: '手机号码', value: info.value?.phoneNumber },
	{ label: '邮箱', value: info.value?.email },
	{ label: '登录账号', value: info.value?.userName },
	{ label: '用户状态', prop: 'status' },
	{ label: '岗位', value: postNames.value },
	{ label: '用户性别', value: selectDictLabel(sys_user_gender.value, info.value?.gender ?? '') },
	{ label: '角色', value: roleNames.value, span: 2 }
]);

const extraItems = computed(() => [
	{ label: '创建时间', value: info.value?.createTime },
	{ label: '更新时间', value: info.value?.updateTime },
	{ label: '最后登录IP', value: info.value?.loginIp },
	{ label: '最后登录时间', value: info.value?.loginDate },
	{ label: '备注', value: info.value?.remark, span: 2 }
]);

async function openDrawer(userId: string | number) {
	visible.value = true;
	loading.value = true;
	try {
		const { data } = await api.getUser(userId);
		info.value = data.user;
		postOptions.value = data.posts || [];
		roleOptions.value = data.roles || [];
		postIds.value = (data.postIds || []).map(String);
		roleIds.value = (data.roleIds || []).map(String);
	} catch (error) {
		console.error('获取用户信息失败:', error);
	} finally {
		loading.value = false;
	}
}

defineExpose({ openDrawer });
</script>

<style scoped>
.user-view-card {
	width: 680px;
	max-width: 92vw;
	display: flex;
	flex-direction: column;
}

.user-view-card__header {
	display: flex;
	align-items: center;
	justify-content: space-between;
	padding: 12px 16px;
	border-bottom: 1px solid rgba(0, 0, 0, 0.07);
	flex-shrink: 0;
}

.user-view-card__body {
	flex: 1;
	min-height: 0;
	padding: 16px;
}
</style>

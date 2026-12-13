<template>
	<div class="profile-page">
		<!-- 左侧概览 -->
		<q-card flat bordered class="profile-summary">
			<div class="profile-summary__title">个人信息</div>
			<div class="profile-avatar">
				<user-avatar />
			</div>
			<ul class="profile-list">
				<li v-for="item in summaryItems" :key="item.label" class="profile-list__item">
					<span class="profile-list__label">
						<svg-icon :icon-class="item.icon" />
						<span>{{ item.label }}</span>
					</span>
					<span class="profile-list__value">{{ item.value || '-' }}</span>
				</li>
			</ul>
		</q-card>

		<!-- 右侧设置 -->
		<q-card flat bordered class="profile-main">
			<div class="profile-main__title">个人设置</div>

			<q-tabs v-model="activeTab" dense align="left" no-caps class="profile-tabs">
				<q-tab name="userinfo" label="基本资料" />
				<q-tab name="resetPwd" label="修改密码" />
				<q-tab name="onlineDevice" label="在线设备" />
			</q-tabs>

			<q-tab-panels v-model="activeTab" animated class="profile-panels">
				<q-tab-panel name="userinfo" class="q-pa-none">
					<user-info :user="state.user" />
				</q-tab-panel>
				<q-tab-panel name="resetPwd" class="q-pa-none">
					<reset-pwd />
				</q-tab-panel>
				<q-tab-panel name="onlineDevice" class="q-pa-none">
					<online-device :devices="state.devices" @refresh="getOnlines" />
				</q-tab-panel>
			</q-tab-panels>
		</q-card>
	</div>
</template>

<script setup lang="ts" name="Profile">
import { computed, onMounted, ref } from 'vue';
import { getOnline } from '@/api/monitor/online';
import { getUserProfile } from '@/api/system/user';
import type { UserVO } from '@/api/system/user/types';
import { useUserStore } from '@/store/modules/user';
import OnlineDevice from './onlineDevice.vue';
import ResetPwd from './resetPwd.vue';
import UserAvatar from './userAvatar.vue';
import UserInfo from './userInfo.vue';

const userStore = useUserStore();
const activeTab = ref('userinfo');

interface State {
	user: Partial<UserVO>;
	roleGroup: string;
	postGroup: string;
	devices: any[];
}

const state = ref<State>({
	user: {},
	roleGroup: '',
	postGroup: '',
	devices: []
});

/** 左侧概览项 */
const summaryItems = computed(() => [
	{ label: '用户名称', icon: 'user', value: state.value.user.userName },
	{ label: '手机号码', icon: 'phone', value: state.value.user.phoneNumber },
	{ label: '用户邮箱', icon: 'email', value: state.value.user.email },
	{
		label: '所属部门',
		icon: 'tree',
		value: state.value.user.deptName ? `${state.value.user.deptName} / ${state.value.postGroup}` : ''
	},
	{ label: '所属角色', icon: 'peoples', value: state.value.roleGroup },
	{ label: '创建日期', icon: 'date', value: state.value.user.createTime }
]);

const getUser = async () => {
	const res = await getUserProfile();
	// 左侧概览与「基本资料」表单共用同一份 user，避免保存后左侧仍是旧值
	state.value.user = res.data.user;
	state.value.roleGroup = res.data.roleGroup;
	state.value.postGroup = res.data.postGroup;
	// 同步头像到 pinia：导航栏与头像裁剪弹窗都读 store
	userStore.setAvatar(res.data.user?.avatarUrl);
};

const getOnlines = async () => {
	const res = await getOnline();
	state.value.devices = res.data?.rows ?? [];
};

onMounted(() => {
	getUser();
	getOnlines();
});
</script>

<style scoped>
.profile-page {
	display: flex;
	gap: 12px;
	height: calc(100vh - 56px);
	padding: 12px;
	box-sizing: border-box;
	overflow: hidden;
}

.profile-summary {
	flex: 0 0 320px;
	display: flex;
	flex-direction: column;
	padding: 16px;
	border-radius: 12px;
	background: #fff;
	overflow-y: auto;
}

.profile-summary__title,
.profile-main__title {
	font-size: 14px;
	font-weight: 600;
	color: #1a2332;
	margin-bottom: 14px;
}

.profile-avatar {
	display: flex;
	justify-content: center;
	margin-bottom: 18px;
}

.profile-list {
	list-style: none;
	margin: 0;
	padding: 0;
}

.profile-list__item {
	display: flex;
	align-items: center;
	justify-content: space-between;
	gap: 12px;
	padding: 11px 0;
	font-size: 13px;
	border-bottom: 1px solid rgba(0, 0, 0, 0.06);
}

.profile-list__label {
	display: inline-flex;
	align-items: center;
	gap: 8px;
	font-weight: 600;
	color: #33445a;
	flex-shrink: 0;
}

.profile-list__value {
	max-width: 58%;
	text-align: right;
	color: #6b7785;
	word-break: break-word;
}

.profile-main {
	flex: 1;
	min-width: 0;
	display: flex;
	flex-direction: column;
	padding: 16px;
	border-radius: 12px;
	background: #fff;
	min-height: 0;
}

.profile-tabs {
	flex-shrink: 0;
	border-bottom: 1px solid rgba(0, 0, 0, 0.06);
}

.profile-panels {
	flex: 1;
	min-height: 0;
	overflow: auto;
	padding-top: 16px;
	background: transparent;
}

@media (max-width: 1100px) {
	.profile-page {
		flex-direction: column;
		height: auto;
		overflow: visible;
	}

	.profile-summary {
		flex: 0 0 auto;
	}
}
</style>

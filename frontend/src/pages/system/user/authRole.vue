<template>
	<div class="auth-role-page">
		<!-- 基本信息 -->
		<q-card flat bordered class="auth-role-info">
			<div class="auth-role-info__title">基本信息</div>
			<el-form :model="form" :inline="true" class="auth-role-form">
				<el-form-item label="用户昵称">
					<el-input v-model="form.nickName" disabled style="width: 220px" />
				</el-form-item>
				<el-form-item label="登录账号">
					<el-input v-model="form.userName" disabled style="width: 220px" />
				</el-form-item>
			</el-form>
		</q-card>

		<!-- 角色信息 -->
		<q-card flat bordered class="auth-role-table">
			<div class="auth-role-table__head">
				<span class="auth-role-table__title">角色信息</span>
				<div class="auth-role-table__actions">
					<q-btn color="primary" unelevated dense no-caps label="提交" @click="submitForm()" />
					<q-btn flat dense no-caps label="返回" @click="close()" />
				</div>
			</div>

			<div class="auth-role-table__body">
				<data-table
					:data="pagedRoles"
					:loading="loading"
					fill
					:row-config="{ keyField: 'roleId' }"
					:checkbox-config="{ reserve: true, highlight: true }"
					@checkbox-change="onCheckboxChange"
					@checkbox-all="onCheckboxChange"
					@cell-click="onCellClick"
				>
					<vxe-column type="seq" title="序号" width="70" align="center" />
					<vxe-column type="checkbox" width="50" align="center" :visible="true" />
					<vxe-column field="roleId" title="角色编号" align="center" min-width="170" />
					<vxe-column field="roleName" title="角色名称" align="center" min-width="130" />
					<vxe-column field="roleKey" title="权限字符" align="center" min-width="130" />
					<vxe-column title="创建时间" align="center" width="180">
						<template #default="scope">{{ parseTime(scope.row.createTime) }}</template>
					</vxe-column>
				</data-table>
			</div>

			<pagination
				v-show="total > 0"
				v-model:page="pageNum"
				v-model:limit="pageSize"
				:total="total"
			/>
		</q-card>
	</div>
</template>

<script setup lang="ts" name="AuthRole">
import { computed, onMounted, ref } from 'vue';
import { useRoute } from 'vue-router';
import type { RoleVO } from '@/api/system/role/types';
import { getAuthRole, updateAuthRole } from '@/api/system/user';
import type { UserForm } from '@/api/system/user/types';
import modal from '@/plugins/modal';
import { parseTime } from '@/utils/ruoyi';

const route = useRoute();

const loading = ref(true);
const total = ref(0);
const pageNum = ref(1);
const pageSize = ref(10);
const roleIds = ref<Array<string | number>>([]);
const roles = ref<RoleVO[]>([]);
const form = ref<Partial<UserForm>>({
	nickName: undefined,
	userName: '',
	userId: undefined
});

/** 前端分页（后端一次返回该用户全部角色） */
const pagedRoles = computed(() => {
	const start = (pageNum.value - 1) * pageSize.value;
	return roles.value.slice(start, start + pageSize.value);
});

/** 角色状态为正常才允许分配 */
const checkSelectable = (row: RoleVO) => row.status === '0';

const onCheckboxChange = ({ records }: { records: RoleVO[] }) => {
	roleIds.value = (records ?? []).map(item => item.roleId);
};

/** 单击行切换勾选（与 el-table 的 row-click 行为保持一致） */
const onCellClick = ({ row, column }: any) => {
	if (column?.type === 'checkbox' || column?.type === 'seq') return;
	if (!checkSelectable(row)) return;
	const exists = roleIds.value.includes(row.roleId);
	roleIds.value = exists ? roleIds.value.filter(id => id !== row.roleId) : [...roleIds.value, row.roleId];
};

const close = () => {
	// 返回用户管理列表
	window.location.hash = '#/system/user';
};

const submitForm = async () => {
	const userId = form.value.userId;
	const rIds = roleIds.value.join(',');
	await updateAuthRole({ userId: userId as string, roleIds: rIds });
	modal.msgSuccess('授权成功');
	close();
};

const getList = async () => {
	const userId = route.params && route.params.userId;
	if (!userId) {
		loading.value = false;
		return;
	}
	loading.value = true;
	try {
		const res = await getAuthRole(userId as string);
		Object.assign(form.value, res.data.user);
		roles.value = res.data.roles ?? [];
		total.value = roles.value.length;
		// 预置已勾选的角色
		roleIds.value = roles.value.filter(row => row?.flag).map(row => row.roleId);
	} finally {
		loading.value = false;
	}
};

onMounted(() => {
	getList();
});
</script>

<style scoped>
.auth-role-page {
	display: flex;
	flex-direction: column;
	gap: 12px;
	height: calc(100vh - 56px);
	padding: 12px;
	box-sizing: border-box;
	overflow: hidden;
}

.auth-role-info {
	flex-shrink: 0;
	padding: 12px 16px;
	border-radius: 12px;
	background: #fff;
}

.auth-role-info__title {
	margin-bottom: 10px;
	font-size: 14px;
	font-weight: 600;
	color: #1a2332;
}

.auth-role-form :deep(.el-form-item) {
	margin-bottom: 0;
}

.auth-role-table {
	display: flex;
	flex-direction: column;
	flex: 1;
	min-height: 0;
	padding: 12px 16px;
	border-radius: 12px;
	background: #fff;
}

.auth-role-table__head {
	display: flex;
	align-items: center;
	justify-content: space-between;
	gap: 12px;
	padding-bottom: 10px;
	flex-shrink: 0;
}

.auth-role-table__title {
	font-size: 14px;
	font-weight: 600;
	color: #1a2332;
}

.auth-role-table__actions {
	display: flex;
	align-items: center;
	gap: 8px;
}

.auth-role-table__body {
	flex: 1;
	min-height: 0;
	display: flex;
	flex-direction: column;
	min-height: 260px;
}

@media (max-width: 900px) {
	.auth-role-page {
		height: auto;
		overflow: visible;
	}
}
</style>

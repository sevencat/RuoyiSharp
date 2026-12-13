<template>
	<q-dialog v-model="visible" class="select-user-dialog">
		<q-card class="select-user-card">
			<div class="select-user-card__head">
				<span class="text-subtitle1 text-weight-medium">选择用户</span>
				<q-btn flat dense round icon="close" v-close-popup />
			</div>

			<div class="select-user-card__body">
				<!-- 查询条件 -->
				<el-form ref="queryFormRef" :model="queryParams" :inline="true" class="select-user-form">
					<el-form-item label="用户名称" prop="userName">
						<el-input
							v-model="queryParams.userName"
							placeholder="请输入用户名称"
							clearable
							@keyup.enter="handleQuery"
						/>
					</el-form-item>
					<el-form-item label="手机号码" prop="phoneNumber">
						<el-input
							v-model="queryParams.phoneNumber"
							placeholder="请输入手机号码"
							clearable
							@keyup.enter="handleQuery"
						/>
					</el-form-item>
					<el-form-item>
						<q-btn color="primary" unelevated dense no-caps icon="search" label="搜索" @click="handleQuery" />
						<q-btn flat dense no-caps icon="refresh" label="重置" class="q-ml-sm" @click="resetQuery" />
					</el-form-item>
				</el-form>

				<div class="select-user-table">
					<data-table
						:data="userList"
						:loading="loading"
						fill
						height="300px"
						:row-config="{ keyField: 'userId' }"
						:checkbox-config="{ reserve: false, highlight: true }"
						@checkbox-change="onCheckboxChange"
						@checkbox-all="onCheckboxChange"
					>
						<vxe-column type="checkbox" width="48" align="center" />
						<vxe-column field="userName" title="用户名称" min-width="120" show-overflow />
						<vxe-column field="nickName" title="用户昵称" min-width="120" show-overflow />
						<vxe-column field="email" title="邮箱" min-width="160" show-overflow />
						<vxe-column field="phoneNumber" title="手机" min-width="120" />
						<vxe-column title="状态" align="center" width="90">
							<template #default="scope">
								<dict-tag :options="sys_normal_disable" :value="scope.row.status" />
							</template>
						</vxe-column>
						<vxe-column title="创建时间" align="center" width="170">
							<template #default="scope">{{ parseTime(scope.row.createTime) }}</template>
						</vxe-column>
					</data-table>

					<pagination
						v-show="total > 0"
						v-model:page="queryParams.pageNum"
						v-model:limit="queryParams.pageSize"
						:total="total"
						@pagination="getList"
					/>
				</div>
			</div>

			<div class="select-user-card__footer">
				<q-btn flat no-caps label="取 消" v-close-popup />
				<q-btn color="primary" unelevated no-caps label="确 定" @click="handleSelectUser" />
			</div>
		</q-card>
	</q-dialog>
</template>

<script setup lang="ts" name="SelectUser">
import { reactive, ref, toRefs } from 'vue';
import { authUserSelectAll, unallocatedUserList } from '@/api/system/role';
import type { UserQuery, UserVO } from '@/api/system/user/types';
import modal from '@/plugins/modal';
import { useDict } from '@/utils/dict';
import { parseTime } from '@/utils/ruoyi';

defineOptions({ name: 'SelectUser' });

const props = defineProps<{
	roleId: number | string;
}>();

const { sys_normal_disable } = toRefs<any>(useDict('sys_normal_disable'));

const userList = ref<UserVO[]>([]);
const visible = ref(false);
const loading = ref(false);
const total = ref(0);
const userIds = ref<Array<string | number>>([]);

const queryParams = reactive<UserQuery>({
	pageNum: 1,
	pageSize: 10,
	roleId: undefined,
	userName: undefined,
	phoneNumber: undefined
});

const queryFormRef = ref<ElFormInstance>();

const onCheckboxChange = ({ records }: { records: UserVO[] }) => {
	userIds.value = (records ?? []).map(item => item.userId);
};

const getList = async () => {
	loading.value = true;
	try {
		const res = await unallocatedUserList(queryParams);
		userList.value = res.data?.rows ?? [];
		total.value = res.data?.total ?? 0;
	} finally {
		loading.value = false;
	}
};

const handleQuery = () => {
	queryParams.pageNum = 1;
	getList();
};

const resetQuery = () => {
	queryFormRef.value?.resetFields();
	handleQuery();
};

const emit = defineEmits(['ok']);

const handleSelectUser = async () => {
	const roleId = queryParams.roleId;
	const ids = userIds.value.join(',');
	if (ids === '') {
		modal.msgError('请选择要分配的用户');
		return;
	}
	await authUserSelectAll({ roleId, userIds: ids });
	modal.msgSuccess('分配成功');
	emit('ok');
	visible.value = false;
};

const show = () => {
	queryParams.roleId = props.roleId;
	userIds.value = [];
	getList();
	visible.value = true;
};

defineExpose({ show });
</script>

<style scoped>
.select-user-card {
	width: 860px;
	max-width: 94vw;
	display: flex;
	flex-direction: column;
	max-height: 86vh;
}

.select-user-card__head {
	display: flex;
	align-items: center;
	justify-content: space-between;
	padding: 12px 16px;
	border-bottom: 1px solid rgba(0, 0, 0, 0.07);
	flex-shrink: 0;
}

.select-user-card__body {
	flex: 1;
	min-height: 0;
	display: flex;
	flex-direction: column;
	gap: 8px;
	padding: 12px 16px;
}

.select-user-form {
	display: flex;
	flex-wrap: wrap;
	gap: 0 8px;
	flex-shrink: 0;
}

.select-user-table {
	flex: 1;
	min-height: 0;
	display: flex;
	flex-direction: column;
}

.select-user-card__footer {
	display: flex;
	align-items: center;
	justify-content: flex-end;
	gap: 8px;
	padding: 10px 16px;
	border-top: 1px solid rgba(0, 0, 0, 0.07);
	flex-shrink: 0;
}
</style>

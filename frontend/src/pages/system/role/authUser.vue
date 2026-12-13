<template>
	<crud-page>
		<template #search>
			<search-panel v-model:show="showSearch" v-model:form-ref="queryFormRef" :model="queryParams">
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
					<q-btn color="primary" unelevated no-caps icon="search" label="搜索" @click="handleQuery" />
					<q-btn flat no-caps icon="refresh" label="重置" class="q-ml-sm" @click="resetQuery" />
				</el-form-item>
			</search-panel>
		</template>

		<template #toolbar>
			<span class="page-title">已授权用户</span>
			<q-btn
				v-hasPermi="['system:role:add']"
				color="primary"
				unelevated
				dense
				no-caps
				icon="person_add"
				label="添加用户"
				@click="openSelectUser"
			/>
			<q-btn
				v-hasPermi="['system:role:remove']"
				color="negative"
				unelevated
				dense
				no-caps
				icon="person_remove"
				label="批量取消授权"
				:disable="multiple"
				@click="cancelAuthUserAll"
			/>
			<q-btn color="warning" unelevated dense no-caps icon="close" label="关闭" @click="handleClose" />
		</template>

		<template #toolbar-right>
			<right-toolbar v-model:show-search="showSearch" :search="false" @query-table="getList" />
		</template>

		<template #table>
			<data-table
				:data="userList"
				:loading="loading"
				fill
				:row-config="{ keyField: 'userId' }"
				:checkbox-config="{ reserve: true, highlight: true }"
				@checkbox-change="onCheckboxChange"
				@checkbox-all="onCheckboxChange"
			>
				<vxe-column type="checkbox" width="48" align="center" />
				<vxe-column field="userName" title="用户名称" min-width="120" show-overflow />
				<vxe-column field="nickName" title="用户昵称" min-width="120" show-overflow />
				<vxe-column field="email" title="邮箱" min-width="170" show-overflow />
				<vxe-column field="phoneNumber" title="手机" min-width="120" />
				<vxe-column title="状态" align="center" width="90">
					<template #default="scope">
						<dict-tag :options="sys_normal_disable" :value="scope.row.status" />
					</template>
				</vxe-column>
				<vxe-column field="createTime" title="创建时间" align="center" width="180" />
				<vxe-column title="操作" align="center" width="100" fixed="right">
					<template #default="scope">
						<q-btn
							v-hasPermi="['system:role:remove']"
							flat
							dense
							round
							size="sm"
							icon="person_remove"
							color="negative"
							@click="cancelAuthUser(scope.row)"
						>
							<q-tooltip>取消授权</q-tooltip>
						</q-btn>
					</template>
				</vxe-column>
			</data-table>
		</template>

		<template #pagination>
			<pagination
				v-show="total > 0"
				v-model:page="queryParams.pageNum"
				v-model:limit="queryParams.pageSize"
				:total="total"
				@pagination="getList"
			/>
		</template>
	</crud-page>

	<select-user ref="selectRef" :role-id="queryParams.roleId" @ok="handleQuery" />
</template>

<script setup lang="ts" name="AuthUser">
import { onMounted, reactive, ref, toRefs } from 'vue';
import { useRoute } from 'vue-router';
import { allocatedUserList, authUserCancel, authUserCancelAll } from '@/api/system/role';
import type { UserQuery, UserVO } from '@/api/system/user/types';
import { useLoading } from '@/hooks/async/useLoading';
import { useSearchReset } from '@/hooks/form/useSearchReset';
import { useSearchToggle } from '@/hooks/form/useSearchToggle';
import { useTableSelection } from '@/hooks/table/useTableSelection';
import modal from '@/plugins/modal';
import { useDict } from '@/utils/dict';
import SelectUser from './selectUser.vue';

const route = useRoute();
const { sys_normal_disable } = toRefs<any>(useDict('sys_normal_disable'));

const userList = ref<UserVO[]>([]);
const { loading, withLoading } = useLoading(true);
const { showSearch } = useSearchToggle();
const total = ref(0);

const queryFormRef = ref<ElFormInstance>();
const selectRef = ref<InstanceType<typeof SelectUser>>();

const queryParams = reactive<UserQuery>({
	pageNum: 1,
	pageSize: 10,
	roleId: route.params.roleId as string,
	userName: undefined,
	phoneNumber: undefined
});

const { ids: userIds, multiple, handleSelectionChange } = useTableSelection<UserVO>(item => item.userId);

const onCheckboxChange = ({ records }: { records: UserVO[] }) => {
	handleSelectionChange(records ?? []);
};

const getList = async () => {
	await withLoading(async () => {
		const res = await allocatedUserList(queryParams);
		userList.value = res.data?.rows ?? [];
		total.value = res.data?.total ?? 0;
	});
};

/** 返回角色管理 */
const handleClose = () => {
	window.location.hash = '#/system/role';
};

const handleQuery = () => {
	queryParams.pageNum = 1;
	getList();
};

const { resetQuery } = useSearchReset({
	queryFormRef,
	afterReset: () => handleQuery()
});

const openSelectUser = () => {
	selectRef.value?.show();
};

const cancelAuthUser = async (row: Partial<UserVO>) => {
	try {
		await modal.confirm('确认要取消该用户"' + row.userName + '"角色吗？');
	} catch {
		return;
	}
	await authUserCancel({ userId: row.userId, roleId: queryParams.roleId });
	await getList();
	modal.msgSuccess('取消授权成功');
};

const cancelAuthUserAll = async () => {
	const roleId = queryParams.roleId;
	const uIds = userIds.value.join(',');
	try {
		await modal.confirm('是否取消选中用户授权数据项?');
	} catch {
		return;
	}
	await authUserCancelAll({ roleId, userIds: uIds });
	await getList();
	modal.msgSuccess('取消授权成功');
};

onMounted(() => {
	getList();
});
</script>

<style scoped>
.page-title {
	font-size: 14px;
	font-weight: 600;
	color: #1a2332;
	margin-right: 8px;
}
</style>

<template>
	<crud-page>
		<template #search>
			<search-panel v-model:show="showSearch" v-model:form-ref="queryFormRef" :model="queryParams">
				<el-form-item label="登录名称" prop="userName">
					<el-input
						v-model="queryParams.userName"
						placeholder="请输入登录名称"
						clearable
						@keyup.enter="handleQuery"
					/>
				</el-form-item>
				<el-form-item label="主机" prop="ipaddr">
					<el-input v-model="queryParams.ipaddr" placeholder="请输入主机" clearable @keyup.enter="handleQuery" />
				</el-form-item>
				<el-form-item>
					<q-btn color="primary" unelevated no-caps icon="search" label="搜索" @click="handleQuery" />
					<q-btn flat no-caps icon="refresh" label="重置" class="q-ml-sm" @click="resetQuery" />
				</el-form-item>
			</search-panel>
		</template>

		<template #toolbar>
			<q-btn
				v-hasPermi="['monitor:online:forceLogout']"
				color="negative"
				unelevated
				dense
				no-caps
				icon="logout"
				label="强退"
				:disable="multiple"
				@click="handleBatchForceLogout"
			/>
		</template>

		<template #toolbar-right>
			<right-toolbar v-model:show-search="showSearch" :search="false" @query-table="getList" />
		</template>

		<template #table>
			<data-table
				:data="onlineList"
				:loading="loading"
				fill
				:row-config="{ keyField: 'tokenId' }"
				:checkbox-config="{ reserve: true, highlight: true }"
				@checkbox-change="onCheckboxChange"
				@checkbox-all="onCheckboxChange"
			>
				<vxe-column type="seq" title="序号" width="70" align="center" />
				<vxe-column type="checkbox" width="48" align="center" />
				<vxe-column field="tokenId" title="会话编号" align="center" min-width="200" show-overflow />
				<vxe-column field="userName" title="登录名称" align="center" min-width="110" show-overflow />
				<vxe-column field="clientKey" title="客户端" align="center" min-width="110" show-overflow />
				<vxe-column title="设备类型" align="center" width="100">
					<template #default="scope">
						<dict-tag :options="sys_device_type" :value="scope.row.deviceType" />
					</template>
				</vxe-column>
				<vxe-column field="deptName" title="所属部门" align="center" min-width="110" show-overflow />
				<vxe-column field="ipaddr" title="主机" align="center" width="130" show-overflow />
				<vxe-column field="loginLocation" title="登录地点" align="center" min-width="120" show-overflow />
				<vxe-column field="os" title="操作系统" align="center" min-width="110" show-overflow />
				<vxe-column field="browser" title="浏览器" align="center" min-width="110" show-overflow />
				<vxe-column title="登录时间" align="center" width="180">
					<template #default="scope">{{ parseTime(scope.row.loginTime) }}</template>
				</vxe-column>
				<vxe-column title="操作" align="center" width="90" fixed="right">
					<template #default="scope">
						<q-btn
							v-hasPermi="['monitor:online:forceLogout']"
							flat
							dense
							round
							size="sm"
							icon="logout"
							color="negative"
							@click="handleForceLogout(scope.row)"
						>
							<q-tooltip>强退</q-tooltip>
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
</template>

<script setup lang="ts" name="Online">
import { onMounted, reactive, ref, toRefs } from 'vue';
import { to } from 'await-to-js';
import { forceLogout, list as initData } from '@/api/monitor/online';
import type { OnlineQuery, OnlineVO } from '@/api/monitor/online/types';
import { useLoading } from '@/hooks/async/useLoading';
import { useSearchReset } from '@/hooks/form/useSearchReset';
import { useSearchToggle } from '@/hooks/form/useSearchToggle';
import { useTableSelection } from '@/hooks/table/useTableSelection';
import modal from '@/plugins/modal';
import { useDict } from '@/utils/dict';
import { parseTime } from '@/utils/ruoyi';

const { sys_device_type } = toRefs<any>(useDict('sys_device_type'));

const onlineList = ref<OnlineVO[]>([]);
const { loading, withLoading } = useLoading(true);
const { showSearch } = useSearchToggle();
const total = ref(0);

const queryFormRef = ref<ElFormInstance>();

const queryParams = ref<OnlineQuery>({
	pageNum: 1,
	pageSize: 10,
	ipaddr: '',
	userName: ''
});

const { ids, multiple, handleSelectionChange } = useTableSelection<OnlineVO>(item => item.tokenId);

const onCheckboxChange = ({ records }: { records: OnlineVO[] }) => {
	handleSelectionChange(records ?? []);
};

const getList = async () => {
	await withLoading(async () => {
		const [err, res] = await to(initData(queryParams.value));
		if (err) return;
		onlineList.value = res.data?.rows ?? [];
		total.value = res.data?.total ?? 0;
	});
};

const handleQuery = () => {
	queryParams.value.pageNum = 1;
	getList();
};

const { resetQuery } = useSearchReset({
	queryFormRef,
	queryParams,
	pageNumKey: 'pageNum',
	afterReset: () => handleQuery()
});

const handleForceLogout = async (row: Partial<OnlineVO>) => {
	try {
		await modal.confirm('是否确认强退名称为"' + row.userName + '"的用户？');
	} catch {
		return;
	}
	await forceLogout(row.tokenId as string);
	await getList();
	modal.msgSuccess('强退成功');
};

const handleBatchForceLogout = async () => {
	try {
		await modal.confirm('是否确认强退选中的 ' + ids.value.length + ' 个会话？');
	} catch {
		return;
	}
	for (const tokenId of ids.value) {
		await forceLogout(String(tokenId));
	}
	await getList();
	modal.msgSuccess('强退成功');
};

onMounted(() => {
	getList();
});
</script>

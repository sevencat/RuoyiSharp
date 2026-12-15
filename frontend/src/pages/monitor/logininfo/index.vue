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
				<el-form-item label="地址" prop="ipaddr">
					<el-input v-model="queryParams.ipaddr" placeholder="请输入地址" clearable @keyup.enter="handleQuery" />
				</el-form-item>
				<el-form-item label="状态" prop="status">
					<el-select v-model="queryParams.status" placeholder="登录状态" clearable style="width: 140px">
						<el-option v-for="dict in sys_common_status" :key="dict.value" :label="dict.label" :value="dict.value" />
					</el-select>
				</el-form-item>
				<el-form-item label="登录时间">
					<el-date-picker
						v-model="dateRange"
						value-format="YYYY-MM-DD HH:mm:ss"
						:default-time="[new Date(2000, 1, 1, 0, 0, 0), new Date(2000, 1, 1, 23, 59, 59)]"
						type="daterange"
						range-separator="-"
						start-placeholder="开始日期"
						end-placeholder="结束日期"
						style="width: 260px"
					/>
				</el-form-item>
				<el-form-item>
					<q-btn color="primary" unelevated no-caps icon="search" label="搜索" @click="handleQuery" />
					<q-btn flat no-caps icon="refresh" label="重置" class="q-ml-sm" @click="resetQuery" />
				</el-form-item>
			</search-panel>
		</template>

		<template #toolbar>
			<q-btn
				v-hasPermi="['monitor:logininfo:remove']"
				color="negative"
				unelevated
				dense
				no-caps
				icon="delete"
				label="删除"
				:disable="multiple"
				@click="handleDelete()"
			/>
			<q-btn
				v-hasPermi="['monitor:logininfo:remove']"
				color="warning"
				unelevated
				dense
				no-caps
				icon="delete_sweep"
				label="清空"
				@click="handleClean"
			/>
			<q-btn
				v-hasPermi="['monitor:logininfo:unlock']"
				color="secondary"
				unelevated
				dense
				no-caps
				icon="lock_open"
				label="解锁"
				:disable="single"
				@click="handleUnlock"
			/>
			<q-btn
				v-hasPermi="['monitor:logininfo:export']"
				color="grey-7"
				outline
				dense
				no-caps
				icon="download"
				label="导出"
				@click="handleExport"
			/>
		</template>

		<template #toolbar-right>
			<right-toolbar v-model:show-search="showSearch" :search="false" @query-table="getList" />
		</template>

		<template #table>
			<data-table
				:data="loginInfoList"
				:loading="loading"
				fill
				:row-config="{ keyField: 'infoId' }"
				:checkbox-config="{ reserve: true, highlight: true }"
				@checkbox-change="onCheckboxChange"
				@checkbox-all="onCheckboxChange"
			>
				<vxe-column type="checkbox" width="48" align="center" />
				<vxe-column field="infoId" title="访问编号" align="center" width="170" />
				<vxe-column field="userName" title="用户名称" align="center" min-width="110" show-overflow />
				<vxe-column field="clientKey" title="客户端" align="center" min-width="110" show-overflow />
				<vxe-column title="设备类型" align="center" width="100">
					<template #default="scope">
						<dict-tag :options="sys_device_type" :value="scope.row.deviceType" />
					</template>
				</vxe-column>
				<vxe-column field="ipaddr" title="地址" align="center" width="130" show-overflow />
				<vxe-column field="loginLocation" title="登录地点" align="center" min-width="120" show-overflow />
				<vxe-column field="os" title="操作系统" align="center" min-width="110" show-overflow />
				<vxe-column field="browser" title="浏览器" align="center" min-width="110" show-overflow />
				<vxe-column title="登录状态" align="center" width="100">
					<template #default="scope">
						<dict-tag :options="sys_common_status" :value="scope.row.status" />
					</template>
				</vxe-column>
				<vxe-column field="msg" title="描述" align="center" min-width="120" show-overflow />
				<vxe-column title="访问时间" align="center" width="180">
					<template #default="scope">{{ parseTime(scope.row.loginTime) }}</template>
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

<script setup lang="ts" name="LoginInfo">
import { computed, onMounted, ref, toRefs } from 'vue';
import { cleanLoginInfo, delLoginInfo, list, unlockLoginInfo } from '@/api/monitor/logininfo';
import type { LoginInfoQuery, LoginInfoVO } from '@/api/monitor/logininfo/types';
import { useLoading } from '@/hooks/async/useLoading';
import { useDateRangeQuery } from '@/hooks/form/useDateRangeQuery';
import { useSearchReset } from '@/hooks/form/useSearchReset';
import { useSearchToggle } from '@/hooks/form/useSearchToggle';
import { useTableSelection } from '@/hooks/table/useTableSelection';
import modal from '@/plugins/modal';
import { useDict } from '@/utils/dict';
import { download as requestDownload } from '@/utils/request';
import { parseTime } from '@/utils/ruoyi';

const { sys_device_type, sys_common_status } = toRefs<any>(useDict('sys_device_type', 'sys_common_status'));

const loginInfoList = ref<LoginInfoVO[]>([]);
const { loading, withLoading } = useLoading(true);
const { showSearch } = useSearchToggle();
const total = ref(0);
const { dateRange, applyDateRange, resetDateRange } = useDateRangeQuery();

const queryFormRef = ref<ElFormInstance>();

const queryParams = ref<LoginInfoQuery>({
	pageNum: 1,
	pageSize: 10,
	ipaddr: '',
	userName: '',
	status: '',
	orderByColumn: 'loginTime',
	isAsc: 'descending'
});

const { ids, selectedRows, single, multiple, handleSelectionChange } = useTableSelection<LoginInfoVO>(item => item.infoId);
const selectName = computed(() => selectedRows.value.map(item => item.userName));

const onCheckboxChange = ({ records }: { records: LoginInfoVO[] }) => {
	handleSelectionChange(records ?? []);
};

const getList = async () => {
	await withLoading(async () => {
		const res = await list(applyDateRange(queryParams.value));
		loginInfoList.value = res.data?.rows ?? [];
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
	resetExtras: () => resetDateRange(),
	afterReset: () => handleQuery()
});

const handleDelete = async (row?: Partial<LoginInfoVO>) => {
	const infoIds = row?.infoId || ids.value;
	try {
		await modal.confirm('是否确认删除访问编号为"' + infoIds + '"的数据项?');
	} catch {
		return;
	}
	await delLoginInfo(infoIds);
	await getList();
	modal.msgSuccess('删除成功');
};

const handleClean = async () => {
	try {
		await modal.confirm('是否确认清空所有登录日志数据项?');
	} catch {
		return;
	}
	await cleanLoginInfo();
	await getList();
	modal.msgSuccess('清空成功');
};

const handleUnlock = async () => {
	const names = selectName.value.join(',');
	try {
		await modal.confirm('是否确认解锁用户"' + names + '"数据项?');
	} catch {
		return;
	}
	await unlockLoginInfo(names);
	modal.msgSuccess('用户"' + names + '"解锁成功');
};

const handleExport = () => {
	requestDownload('monitor/logininfo/export', { ...queryParams.value }, `logininfo_${new Date().getTime()}.xlsx`);
};

onMounted(() => {
	getList();
});
</script>

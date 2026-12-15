<template>
	<crud-page>
		<template #search>
			<search-panel v-model:show="showSearch" v-model:form-ref="queryFormRef" :model="queryParams">
				<el-form-item label="系统模块" prop="title">
					<el-input v-model="queryParams.title" placeholder="请输入系统模块" clearable @keyup.enter="handleQuery" />
				</el-form-item>
				<el-form-item label="操作人员" prop="operName">
					<el-input
						v-model="queryParams.operName"
						placeholder="请输入操作人员"
						clearable
						@keyup.enter="handleQuery"
					/>
				</el-form-item>
				<el-form-item label="类型" prop="businessType">
					<el-select v-model="queryParams.businessType" placeholder="操作类型" clearable style="width: 150px">
						<el-option v-for="dict in sys_oper_type" :key="dict.value" :label="dict.label" :value="dict.value" />
					</el-select>
				</el-form-item>
				<el-form-item label="状态" prop="status">
					<el-select v-model="queryParams.status" placeholder="操作状态" clearable style="width: 140px">
						<el-option v-for="dict in sys_common_status" :key="dict.value" :label="dict.label" :value="dict.value" />
					</el-select>
				</el-form-item>
				<el-form-item label="操作系统" prop="os">
					<el-input v-model="queryParams.os" placeholder="请输入操作系统" clearable @keyup.enter="handleQuery" />
				</el-form-item>
				<el-form-item label="操作时间">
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
				v-hasPermi="['monitor:operlog:remove']"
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
				v-hasPermi="['monitor:operlog:remove']"
				color="warning"
				unelevated
				dense
				no-caps
				icon="delete_sweep"
				label="清空"
				@click="handleClean"
			/>
			<q-btn
				v-hasPermi="['monitor:operlog:export']"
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
				:data="operlogList"
				:loading="loading"
				fill
				:row-config="{ keyField: 'operId' }"
				:checkbox-config="{ reserve: true, highlight: true }"
				@checkbox-change="onCheckboxChange"
				@checkbox-all="onCheckboxChange"
			>
				<vxe-column type="checkbox" width="48" align="center" />
				<vxe-column field="operId" title="日志编号" align="center" width="170" />
				<vxe-column field="title" title="系统模块" min-width="110" show-overflow />
				<vxe-column title="操作类型" align="center" width="100">
					<template #default="scope">
						<dict-tag :options="sys_oper_type" :value="scope.row.businessType" />
					</template>
				</vxe-column>
				<vxe-column field="operName" title="操作人员" align="center" width="110" show-overflow />
				<vxe-column field="deptName" title="部门" align="center" width="120" show-overflow />
				<vxe-column field="clientKey" title="客户端" align="center" width="110" show-overflow />
				<vxe-column title="设备类型" align="center" width="100">
					<template #default="scope">
						<dict-tag :options="sys_device_type" :value="scope.row.deviceType" />
					</template>
				</vxe-column>
				<vxe-column field="browser" title="浏览器" align="center" width="100" show-overflow />
				<vxe-column field="os" title="操作系统" align="center" width="110" show-overflow />
				<vxe-column field="operIp" title="操作地址" align="center" width="120" show-overflow />
				<vxe-column title="操作状态" align="center" width="100">
					<template #default="scope">
						<dict-tag :options="sys_common_status" :value="scope.row.status" />
					</template>
				</vxe-column>
				<vxe-column field="operTime" title="操作日期" align="center" width="180" />
				<vxe-column title="操作" align="center" width="90" fixed="right">
					<template #default="scope">
						<q-btn flat dense round size="sm" icon="visibility" color="primary" @click="handleView(scope.row)">
							<q-tooltip>详细</q-tooltip>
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

	<oper-info-dialog ref="operInfoDialogRef" />
</template>

<script setup lang="ts" name="Operlog">
import { onMounted, reactive, ref, toRefs } from 'vue';
import { cleanOperlog, delOperlog, list } from '@/api/monitor/operlog';import type { OperLogForm, OperLogQuery, OperLogVO } from '@/api/monitor/operlog/types';
import { useLoading } from '@/hooks/async/useLoading';
import { useDateRangeQuery } from '@/hooks/form/useDateRangeQuery';
import { useSearchReset } from '@/hooks/form/useSearchReset';
import { useSearchToggle } from '@/hooks/form/useSearchToggle';
import { useTableSelection } from '@/hooks/table/useTableSelection';
import modal from '@/plugins/modal';
import { useDict } from '@/utils/dict';
import { download as requestDownload } from '@/utils/request';
import OperInfoDialog from './operInfoDialog.vue';

const { sys_oper_type, sys_common_status, sys_device_type } = toRefs<any>(
	useDict('sys_oper_type', 'sys_common_status', 'sys_device_type')
);

const operlogList = ref<OperLogVO[]>([]);
const { loading, withLoading } = useLoading(true);
const { showSearch } = useSearchToggle();
const total = ref(0);
const { dateRange, applyDateRange, resetDateRange } = useDateRangeQuery();

const queryFormRef = ref<ElFormInstance>();
const operInfoDialogRef = ref<InstanceType<typeof OperInfoDialog>>();

const data = reactive<PageData<OperLogForm, OperLogQuery>>({
	form: {} as OperLogForm,
	queryParams: {
		pageNum: 1,
		pageSize: 10,
		operIp: '',
		title: '',
		operName: '',
		userId: '',
		deptId: '',
		clientKey: '',
		deviceType: '',
		browser: '',
		os: '',
		businessType: '',
		status: '',
		orderByColumn: 'operTime',
		isAsc: 'descending'
	},
	rules: {}
});

const { queryParams } = toRefs(data);
const { ids, multiple, handleSelectionChange } = useTableSelection<OperLogVO>(item => item.operId);

const onCheckboxChange = ({ records }: { records: OperLogVO[] }) => {
	handleSelectionChange(records ?? []);
};

const getList = async () => {
	await withLoading(async () => {
		const res = await list(applyDateRange(queryParams.value));
		operlogList.value = res.data?.rows ?? [];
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

const handleView = (row: Partial<OperLogVO>) => {
	operInfoDialogRef.value?.openDialog(row as OperLogForm);
};

const handleDelete = async (row?: Partial<OperLogVO>) => {
	const operIds = row?.operId || ids.value;
	try {
		await modal.confirm('是否确认删除日志编号为"' + operIds + '"的数据项?');
	} catch {
		return;
	}
	await delOperlog(operIds);
	await getList();
	modal.msgSuccess('删除成功');
};

const handleClean = async () => {
	try {
		await modal.confirm('是否确认清空所有操作日志数据项?');
	} catch {
		return;
	}
	await cleanOperlog();
	await getList();
	modal.msgSuccess('清空成功');
};

const handleExport = () => {
	requestDownload('monitor/operlog/export', { ...queryParams.value }, `operlog_${new Date().getTime()}.xlsx`);
};

onMounted(() => {
	getList();
});
</script>

<template>
	<crud-page>
		<template #search>
			<search-panel v-model:show="showSearch" v-model:form-ref="queryFormRef" :model="queryParams">
				<el-form-item label="参数名称" prop="configName">
					<el-input
						v-model="queryParams.configName"
						placeholder="请输入参数名称"
						clearable
						@keyup.enter="handleQuery"
					/>
				</el-form-item>
				<el-form-item label="参数键名" prop="configKey">
					<el-input
						v-model="queryParams.configKey"
						placeholder="请输入参数键名"
						clearable
						@keyup.enter="handleQuery"
					/>
				</el-form-item>
				<el-form-item label="系统内置" prop="configType">
					<el-select v-model="queryParams.configType" placeholder="请选择" clearable style="width: 160px">
						<el-option v-for="dict in sys_yes_no" :key="dict.value" :label="dict.label" :value="dict.value" />
					</el-select>
				</el-form-item>
				<el-form-item label="创建时间">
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
				v-hasPermi="['system:config:add']"
				color="primary"
				unelevated
				dense
				no-caps
				icon="add"
				label="新增"
				@click="handleAdd"
			/>
			<q-btn
				v-hasPermi="['system:config:export']"
				color="warning"
				unelevated
				dense
				no-caps
				icon="download"
				label="导出"
				@click="handleExport"
			/>
			<q-btn
				v-hasPermi="['system:config:remove']"
				color="grey-7"
				outline
				dense
				no-caps
				icon="cached"
				label="刷新缓存"
				@click="handleRefreshCache"
			/>
		</template>

		<template #toolbar-right>
			<right-toolbar v-model:show-search="showSearch" :search="false" @query-table="getList" />
		</template>

		<template #table>
			<div class="config-body">
				<!-- 左侧分类 -->
				<q-tabs v-model="activeTab" vertical dense class="config-tabs" @update:model-value="handleTabChange">
					<q-tab name="" label="全部" no-caps />
					<q-tab name="Y" label="系统内置" no-caps />
					<q-tab name="N" label="自定义配置" no-caps />
				</q-tabs>

				<div class="config-content">
					<data-table :data="configList" :loading="loading" fill :row-config="{ keyField: 'configId' }">
						<vxe-column field="configName" title="参数名称" min-width="160" show-overflow />
						<vxe-column field="configKey" title="参数键名" min-width="160" show-overflow />
						<vxe-column field="configValue" title="参数键值" min-width="200">
							<template #default="scope">
								<!-- 行内编辑：失焦或回车保存 -->
								<q-input
									v-model="scope.row.configValue"
									dense
									outlined
									placeholder="请输入参数键值"
									@blur="handleInlineSave(scope.row)"
									@keyup.enter="handleInlineSave(scope.row)"
								/>
							</template>
						</vxe-column>
						<vxe-column field="remark" title="备注" min-width="180" show-overflow>
							<template #default="scope">{{ scope.row.remark || '-' }}</template>
						</vxe-column>
						<vxe-column title="操作" align="center" width="100" fixed="right">
							<template #default="scope">
								<q-btn
									v-hasPermi="['system:config:edit']"
									flat
									dense
									round
									size="sm"
									icon="edit"
									color="primary"
									@click="handleUpdate(scope.row)"
								>
									<q-tooltip>修改</q-tooltip>
								</q-btn>
								<q-btn
									v-hasPermi="['system:config:remove']"
									flat
									dense
									round
									size="sm"
									icon="delete"
									color="negative"
									@click="handleDelete(scope.row)"
								>
									<q-tooltip>删除</q-tooltip>
								</q-btn>
							</template>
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
		</template>
	</crud-page>

	<!-- 新增 / 修改参数 -->
	<el-dialog v-model="dialog.visible" :title="dialog.title" width="520px" append-to-body>
		<el-form ref="configFormRef" :model="form" :rules="rules" label-width="82px">
			<el-form-item label="参数名称" prop="configName">
				<el-input v-model="form.configName" placeholder="请输入参数名称" />
			</el-form-item>
			<el-form-item label="参数键名" prop="configKey">
				<el-input v-model="form.configKey" placeholder="请输入参数键名" />
			</el-form-item>
			<el-form-item label="参数键值" prop="configValue">
				<el-input v-model="form.configValue" type="textarea" placeholder="请输入参数键值" />
			</el-form-item>
			<el-form-item label="系统内置" prop="configType">
				<el-radio-group v-model="form.configType">
					<el-radio v-for="dict in sys_yes_no" :key="dict.value" :value="dict.value">
						{{ dict.label }}
					</el-radio>
				</el-radio-group>
			</el-form-item>
			<el-form-item label="备注" prop="remark">
				<el-input v-model="form.remark" type="textarea" placeholder="请输入内容" />
			</el-form-item>
		</el-form>
		<template #footer>
			<div class="dialog-footer">
				<el-button type="primary" @click="submitForm">确 定</el-button>
				<el-button @click="cancel">取 消</el-button>
			</div>
		</template>
	</el-dialog>
</template>

<script setup lang="ts" name="Config">
import { onMounted, reactive, ref, toRefs } from 'vue';
import {
	addConfig,
	delConfig,
	getConfig,
	listConfig,
	refreshCache,
	updateConfig
} from '@/api/system/config';
import type { ConfigForm, ConfigQuery, ConfigVO } from '@/api/system/config/types';
import { useLoading } from '@/hooks/async/useLoading';
import { useDialogState } from '@/hooks/dialog/useDialogState';
import { useDateRangeQuery } from '@/hooks/form/useDateRangeQuery';
import { useSearchReset } from '@/hooks/form/useSearchReset';
import { useSearchToggle } from '@/hooks/form/useSearchToggle';
import modal from '@/plugins/modal';
import { useDict } from '@/utils/dict';
import { download as requestDownload } from '@/utils/request';

const { sys_yes_no } = toRefs<any>(useDict('sys_yes_no'));

const configList = ref<ConfigVO[]>([]);
const { loading, withLoading } = useLoading(true);
const { showSearch } = useSearchToggle();
const total = ref(0);
const { dateRange, applyDateRange, resetDateRange } = useDateRangeQuery();

const activeTab = ref('');

const queryFormRef = ref<ElFormInstance>();
const configFormRef = ref<ElFormInstance>();
const { dialog, openDialog, closeDialog, setTitle } = useDialogState();

const initFormData: ConfigForm = {
	configId: undefined,
	configName: '',
	configKey: '',
	configValue: '',
	configType: 'Y',
	remark: ''
};

const data = reactive<PageData<ConfigForm, ConfigQuery>>({
	form: { ...initFormData },
	queryParams: {
		pageNum: 1,
		pageSize: 10,
		configName: '',
		configKey: '',
		configType: ''
	},
	rules: {
		configName: [{ required: true, message: '参数名称不能为空', trigger: 'blur' }],
		configKey: [{ required: true, message: '参数键名不能为空', trigger: 'blur' }],
		configValue: [{ required: true, message: '参数键值不能为空', trigger: 'blur' }]
	}
});

const { queryParams, form, rules } = toRefs<PageData<ConfigForm, ConfigQuery>>(data);

const getList = async () => {
	await withLoading(async () => {
		const res = await listConfig(applyDateRange(queryParams.value));
		configList.value = res.data?.rows ?? [];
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
	resetExtras: () => {
		resetDateRange();
		activeTab.value = '';
	},
	afterReset: () => handleQuery()
});

/** 左侧分类切换 */
const handleTabChange = (value: string) => {
	queryParams.value.configType = value;
	handleQuery();
};

const reset = () => {
	form.value = { ...initFormData };
	configFormRef.value?.resetFields();
	configFormRef.value?.clearValidate();
};

const cancel = () => {
	closeDialog();
	reset();
};

const handleAdd = () => {
	reset();
	setTitle('添加参数');
	openDialog();
};

const handleUpdate = async (row: Partial<ConfigVO>) => {
	reset();
	const res = await getConfig(row.configId);
	Object.assign(form.value, res.data);
	setTitle('修改参数');
	openDialog();
};

const submitForm = () => {
	configFormRef.value?.validate(async (valid: boolean) => {
		if (!valid) return;
		form.value.configId ? await updateConfig(form.value) : await addConfig(form.value);
		modal.msgSuccess('操作成功');
		closeDialog();
		await getList();
	});
};

/** 键值行内编辑保存 */
const handleInlineSave = async (row: ConfigVO) => {
	await updateConfig(row);
	modal.msgSuccess('修改成功');
};

const handleDelete = async (row: Partial<ConfigVO>) => {
	try {
		await modal.confirm('是否确认删除参数编号为"' + row.configId + '"的数据项？');
	} catch {
		return;
	}
	await delConfig(row.configId);
	await getList();
	modal.msgSuccess('删除成功');
};

const handleExport = () => {
	requestDownload('system/config/export', { ...queryParams.value }, `config_${new Date().getTime()}.xlsx`);
};

const handleRefreshCache = async () => {
	await refreshCache();
	modal.msgSuccess('刷新成功');
};

onMounted(() => {
	getList();
});
</script>

<style scoped>
.config-body {
	display: flex;
	flex: 1;
	min-height: 0;
	gap: 12px;
}

.config-tabs {
	flex: 0 0 120px;
	border-right: 1px solid rgba(0, 0, 0, 0.07);
}

.config-content {
	display: flex;
	flex-direction: column;
	flex: 1;
	min-width: 0;
	min-height: 0;
}

@media (max-width: 900px) {
	.config-body {
		flex-direction: column;
	}

	.config-tabs {
		flex: 0 0 auto;
		border-right: none;
		border-bottom: 1px solid rgba(0, 0, 0, 0.07);
	}
}
</style>

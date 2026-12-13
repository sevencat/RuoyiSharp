<template>
	<crud-page>
		<template #search>
			<search-panel v-model:show="showSearch" v-model:form-ref="queryFormRef" :model="queryParams">
				<el-form-item label="客户端key" prop="clientKey">
					<el-input
						v-model="queryParams.clientKey"
						placeholder="请输入客户端key"
						clearable
						@keyup.enter="handleQuery"
					/>
				</el-form-item>
				<el-form-item label="客户端秘钥" prop="clientSecret">
					<el-input
						v-model="queryParams.clientSecret"
						placeholder="请输入客户端秘钥"
						clearable
						@keyup.enter="handleQuery"
					/>
				</el-form-item>
				<el-form-item label="状态" prop="status">
					<el-select v-model="queryParams.status" placeholder="客户端状态" clearable style="width: 160px">
						<el-option v-for="dict in sys_normal_disable" :key="dict.value" :label="dict.label" :value="dict.value" />
					</el-select>
				</el-form-item>
				<el-form-item>
					<q-btn color="primary" unelevated no-caps icon="search" label="搜索" @click="handleQuery" />
					<q-btn flat no-caps icon="refresh" label="重置" class="q-ml-sm" @click="resetQuery" />
				</el-form-item>
			</search-panel>
		</template>

		<template #toolbar>
			<q-btn color="primary" unelevated dense no-caps icon="add" label="新增" @click="handleAdd" />
			<q-btn
				color="secondary"
				unelevated
				dense
				no-caps
				icon="edit"
				label="修改"
				:disable="single"
				@click="handleUpdate()"
			/>
			<q-btn
				color="negative"
				unelevated
				dense
				no-caps
				icon="delete"
				label="删除"
				:disable="multiple"
				@click="handleDelete()"
			/>
			<q-btn color="warning" unelevated dense no-caps icon="download" label="导出" @click="handleExport" />
		</template>

		<template #toolbar-right>
			<right-toolbar v-model:show-search="showSearch" :search="false" @query-table="getList" />
		</template>

		<template #table>
			<data-table
				:data="clientList"
				:loading="loading"
				fill
				:row-config="{ keyField: 'id' }"
				:checkbox-config="{ reserve: true, highlight: true }"
				@checkbox-change="onCheckboxChange"
				@checkbox-all="onCheckboxChange"
			>
				<vxe-column type="checkbox" width="48" align="center" />
				<vxe-column field="clientId" title="客户端id" min-width="150" show-overflow>
					<template #default="scope">
						<span class="mono-text">{{ scope.row.clientId }}</span>
						<q-btn
							flat
							dense
							round
							size="xs"
							icon="content_copy"
							color="grey-6"
							@click="copyText(String(scope.row.clientId))"
						>
							<q-tooltip>复制</q-tooltip>
						</q-btn>
					</template>
				</vxe-column>
				<vxe-column field="clientKey" title="客户端key" min-width="130" show-overflow />
				<vxe-column field="clientSecret" title="客户端秘钥" min-width="140" show-overflow>
					<template #default="scope">
						<span class="mono-text">{{ maskSecret(scope.row.clientSecret) }}</span>
					</template>
				</vxe-column>
				<vxe-column title="授权类型" align="center" min-width="130">
					<template #default="scope">
						<dict-tag :options="sys_grant_type" :value="scope.row.grantTypeList" />
					</template>
				</vxe-column>
				<vxe-column title="设备类型" align="center" width="110">
					<template #default="scope">
						<dict-tag :options="sys_device_type" :value="scope.row.deviceType" />
					</template>
				</vxe-column>
				<vxe-column title="白名单路径" min-width="140" show-overflow>
					<template #default="scope">
						<span class="text-caption text-grey-7">
							{{ getRuleList(scope.row.accessPathList, scope.row.accessPath).join('，') || '全部' }}
						</span>
					</template>
				</vxe-column>
				<vxe-column title="白名单IP" min-width="140" show-overflow>
					<template #default="scope">
						<span class="text-caption text-grey-7">
							{{ getRuleList(scope.row.ipWhitelistList, scope.row.ipWhitelist).join('，') || '全部' }}
						</span>
					</template>
				</vxe-column>
				<vxe-column field="activeTimeout" title="活跃超时(s)" align="center" width="110" />
				<vxe-column field="timeout" title="固定超时(s)" align="center" width="110" />
				<vxe-column field="status" title="状态" align="center" width="90">
					<template #default="scope">
						<q-toggle
							v-model="scope.row.status"
							true-value="0"
							false-value="1"
							dense
							color="positive"
							@update:model-value="handleStatusChange(scope.row)"
						/>
					</template>
				</vxe-column>
				<vxe-column title="操作" align="center" width="100" fixed="right">
					<template #default="scope">
						<q-btn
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

	<!-- 新增 / 修改客户端 -->
	<el-dialog v-model="dialog.visible" :title="dialog.title" width="640px" append-to-body>
		<el-form ref="clientFormRef" :model="form" :rules="rules" label-width="130px">
			<el-form-item label="客户端key" prop="clientKey">
				<el-input v-model="form.clientKey" :disabled="form.id != null" placeholder="请输入客户端key" />
			</el-form-item>
			<el-form-item label="客户端秘钥" prop="clientSecret">
				<el-input v-model="form.clientSecret" :disabled="form.id != null" placeholder="请输入客户端秘钥" />
			</el-form-item>
			<el-form-item label="授权类型" prop="grantTypeList">
				<el-select v-model="form.grantTypeList" multiple placeholder="请选择授权类型" style="width: 100%">
					<el-option v-for="dict in sys_grant_type" :key="dict.value" :label="dict.label" :value="dict.value" />
				</el-select>
			</el-form-item>
			<el-form-item label="设备类型" prop="deviceType">
				<el-select v-model="form.deviceType" placeholder="请选择设备类型" style="width: 100%">
					<el-option v-for="dict in sys_device_type" :key="dict.value" :label="dict.label" :value="dict.value" />
				</el-select>
			</el-form-item>
			<el-form-item label="允许访问路径">
				<el-input v-model="form.accessPath" type="textarea" :rows="3" placeholder="示例：/app/**" />
				<div class="field-hint">多个路径可按换行、逗号或分号分隔；为空表示允许访问所有接口路径</div>
			</el-form-item>
			<el-form-item label="IP白名单">
				<el-input
					v-model="form.ipWhitelist"
					type="textarea"
					:rows="3"
					placeholder="示例：127.0.0.1 192.168.*.* 10.0.0.0/24"
				/>
				<div class="field-hint">支持精确IP、通配符和CIDR；为空表示允许所有IP</div>
			</el-form-item>
			<el-form-item label="Token活跃超时(s)">
				<el-input v-model="form.activeTimeout" placeholder="默认 1800 秒（30 分钟）" />
			</el-form-item>
			<el-form-item label="Token固定超时(s)">
				<el-input v-model="form.timeout" placeholder="默认 604800 秒（7 天）" />
			</el-form-item>
			<el-form-item label="状态">
				<el-radio-group v-model="form.status">
					<el-radio v-for="dict in sys_normal_disable" :key="dict.value" :value="dict.value">
						{{ dict.label }}
					</el-radio>
				</el-radio-group>
			</el-form-item>
		</el-form>
		<template #footer>
			<div class="dialog-footer">
				<el-button :loading="buttonLoading" type="primary" @click="submitForm">确 定</el-button>
				<el-button @click="cancel">取 消</el-button>
			</div>
		</template>
	</el-dialog>
</template>

<script setup lang="ts" name="Client">
import { onMounted, reactive, ref, toRefs } from 'vue';
import { copyToClipboard, useQuasar } from 'quasar';
import { addClient, changeStatus, delClient, getClient, listClient, updateClient } from '@/api/system/client';
import type { ClientForm, ClientQuery, ClientVO } from '@/api/system/client/types';
import { useLoading } from '@/hooks/async/useLoading';
import { useFormDialog } from '@/hooks/dialog/useFormDialog';
import { useSearchReset } from '@/hooks/form/useSearchReset';
import { useSearchToggle } from '@/hooks/form/useSearchToggle';
import { useTableSelection } from '@/hooks/table/useTableSelection';
import modal from '@/plugins/modal';
import { useDict } from '@/utils/dict';
import { download as requestDownload } from '@/utils/request';

const $q = useQuasar();
const { sys_normal_disable, sys_grant_type, sys_device_type } = toRefs<any>(
	useDict('sys_normal_disable', 'sys_grant_type', 'sys_device_type')
);

const clientList = ref<ClientVO[]>([]);
const { loading, withLoading } = useLoading(true);
const { loading: buttonLoading, withLoading: withButtonLoading } = useLoading();
const { showSearch } = useSearchToggle();
const { ids, single, multiple, handleSelectionChange } = useTableSelection<ClientVO>(item => item.id);
const total = ref(0);

const queryFormRef = ref<ElFormInstance>();
const clientFormRef = ref<ElFormInstance>();

const initFormData: ClientForm = {
	id: undefined,
	clientId: undefined,
	clientKey: undefined,
	clientSecret: undefined,
	grantTypeList: undefined,
	deviceType: undefined,
	accessPath: undefined,
	accessPathList: undefined,
	ipWhitelist: undefined,
	ipWhitelistList: undefined,
	activeTimeout: undefined,
	timeout: undefined,
	status: '0'
};

const data = reactive<PageData<ClientForm, ClientQuery>>({
	form: { ...initFormData },
	queryParams: {
		pageNum: 1,
		pageSize: 10,
		clientId: undefined,
		clientKey: undefined,
		clientSecret: undefined,
		grantType: undefined,
		deviceType: undefined,
		accessPath: undefined,
		ipWhitelist: undefined,
		activeTimeout: undefined,
		timeout: undefined,
		status: undefined
	},
	rules: {
		clientKey: [{ required: true, message: '客户端key不能为空', trigger: 'blur' }],
		clientSecret: [{ required: true, message: '客户端秘钥不能为空', trigger: 'blur' }],
		grantTypeList: [{ required: true, message: '授权类型不能为空', trigger: 'change' }],
		deviceType: [{ required: true, message: '设备类型不能为空', trigger: 'change' }]
	}
});

const { queryParams, form, rules } = toRefs(data);
const { dialog, resetForm, openDialog, showDialog, closeDialog } = useFormDialog({
	form,
	formRef: clientFormRef,
	initialFormData: initFormData
});

const onCheckboxChange = ({ records }: { records: ClientVO[] }) => {
	handleSelectionChange(records ?? []);
};

const { resetQuery } = useSearchReset({
	queryFormRef,
	queryParams,
	pageNumKey: 'pageNum',
	afterReset: () => handleQuery()
});

const getRuleList = (ruleList?: string[], ruleValue?: string) => {
	if (Array.isArray(ruleList) && ruleList.length) {
		return ruleList;
	}
	if (!ruleValue) {
		return [];
	}
	return ruleValue
		.split(/[\n,;]+/)
		.map(item => item.trim())
		.filter(Boolean);
};

/** 秘钥脱敏展示（列表里不直接暴露完整秘钥） */
const maskSecret = (secret?: string) => {
	if (!secret) return '-';
	if (secret.length <= 8) return '****';
	return `${secret.slice(0, 4)}****${secret.slice(-4)}`;
};

const copyText = (value: string) => {
	copyToClipboard(value)
		.then(() => $q.notify({ type: 'positive', message: '已复制到剪贴板', timeout: 1500 }))
		.catch(() => $q.notify({ type: 'negative', message: '复制失败', timeout: 2000 }));
};

const getList = async () => {
	await withLoading(async () => {
		const res = await listClient(queryParams.value);
		clientList.value = res.data?.rows ?? [];
		total.value = res.data?.total ?? 0;
	});
};

const cancel = () => {
	closeDialog();
	resetForm();
};

const handleQuery = () => {
	queryParams.value.pageNum = 1;
	getList();
};

const handleAdd = () => {
	openDialog('添加客户端管理');
};

const handleUpdate = async (row?: Partial<ClientVO>) => {
	resetForm();
	const clientId = row?.id || ids.value[0];
	const res = await getClient(clientId);
	Object.assign(form.value, res.data);
	showDialog('修改客户端管理');
};

const submitForm = () => {
	clientFormRef.value?.validate(async (valid: boolean) => {
		if (!valid) return;
		await withButtonLoading(async () => {
			form.value.id ? await updateClient(form.value) : await addClient(form.value);
		});
		modal.msgSuccess('操作成功');
		closeDialog();
		await getList();
	});
};

const handleDelete = async (row?: Partial<ClientVO>) => {
	const clientIds = row?.id || ids.value;
	try {
		await modal.confirm('是否确认删除客户端编号为"' + clientIds + '"的数据项？');
	} catch {
		return;
	}
	await delClient(clientIds);
	await getList();
	modal.msgSuccess('删除成功');
};

const handleStatusChange = async (row: Partial<ClientVO>) => {
	const text = row.status === '0' ? '启用' : '停用';
	try {
		await modal.confirm('确认要"' + text + '""' + row.clientKey + '"客户端吗?');
		await changeStatus(row.id as string, row.status);
		modal.msgSuccess(text + '成功');
	} catch {
		row.status = row.status === '0' ? '1' : '0';
	}
};

const handleExport = () => {
	requestDownload('system/client/export', { ...queryParams.value }, `client_${new Date().getTime()}.xlsx`);
};

onMounted(() => {
	getList();
});
</script>

<style scoped>
.mono-text {
	font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
	font-size: 12px;
}

.field-hint {
	width: 100%;
	margin-top: 4px;
	font-size: 12px;
	line-height: 1.5;
	color: #9aa7b4;
}
</style>

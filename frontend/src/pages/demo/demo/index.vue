<template>
	<crud-page>
		<template #search>
			<search-panel v-model:show="showSearch" v-model:form-ref="queryFormRef" :model="queryParams">
				<el-form-item label="key键" prop="testKey">
					<el-input v-model="queryParams.testKey" placeholder="请输入key键" clearable @keyup.enter="handleQuery" />
				</el-form-item>
				<el-form-item label="值" prop="value">
					<el-input v-model="queryParams.value" placeholder="请输入值" clearable @keyup.enter="handleQuery" />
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
				:data="demoList"
				:loading="loading"
				fill
				:row-config="{ keyField: 'id' }"
				:checkbox-config="{ reserve: true, highlight: true }"
				@checkbox-change="onCheckboxChange"
				@checkbox-all="onCheckboxChange"
			>
				<vxe-column type="checkbox" width="48" align="center" />
				<vxe-column field="deptId" title="部门id" align="center" min-width="160" show-overflow />
				<vxe-column field="userId" title="用户id" align="center" min-width="160" show-overflow />
				<vxe-column field="orderNum" title="排序号" align="center" width="100" />
				<vxe-column field="testKey" title="key键" align="center" min-width="140" show-overflow />
				<vxe-column field="value" title="值" align="center" min-width="140" show-overflow />
				<vxe-column title="操作" align="center" width="100" fixed="right">
					<template #default="scope">
						<q-btn flat dense round size="sm" icon="edit" color="primary" @click="handleUpdate(scope.row)">
							<q-tooltip>修改</q-tooltip>
						</q-btn>
						<q-btn flat dense round size="sm" icon="delete" color="negative" @click="handleDelete(scope.row)">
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

	<el-dialog v-model="dialog.visible" :title="dialog.title" width="600px" append-to-body>
		<el-form ref="demoFormRef" :model="form" :rules="rules" label-width="82px">
			<el-row :gutter="12">
				<el-col :span="12">
					<el-form-item label="部门id" prop="deptId">
						<el-input v-model="form.deptId" placeholder="请输入部门id" />
					</el-form-item>
				</el-col>
				<el-col :span="12">
					<el-form-item label="用户id" prop="userId">
						<el-input v-model="form.userId" placeholder="请输入用户id" />
					</el-form-item>
				</el-col>
				<el-col :span="12">
					<el-form-item label="排序号" prop="orderNum">
						<el-input v-model="form.orderNum" placeholder="请输入排序号" />
					</el-form-item>
				</el-col>
				<el-col :span="12">
					<el-form-item label="key键" prop="testKey">
						<el-input v-model="form.testKey" placeholder="请输入key键" />
					</el-form-item>
				</el-col>
				<el-col :span="24">
					<el-form-item label="值" prop="value">
						<el-input v-model="form.value" placeholder="请输入值" />
					</el-form-item>
				</el-col>
			</el-row>
		</el-form>
		<template #footer>
			<div class="dialog-footer">
				<el-button :loading="buttonLoading" type="primary" @click="submitForm">确 定</el-button>
				<el-button @click="cancel">取 消</el-button>
			</div>
		</template>
	</el-dialog>
</template>

<script setup lang="ts" name="Demo">
import { onMounted, reactive, ref, toRefs } from 'vue';
import { addDemo, delDemo, getDemo, listDemo, updateDemo } from '@/api/demo/demo';
import type { DemoForm, DemoQuery, DemoVO } from '@/api/demo/demo/types';
import { useLoading } from '@/hooks/async/useLoading';
import { useFormDialog } from '@/hooks/dialog/useFormDialog';
import { useSearchReset } from '@/hooks/form/useSearchReset';
import { useSearchToggle } from '@/hooks/form/useSearchToggle';
import { useTableSelection } from '@/hooks/table/useTableSelection';
import modal from '@/plugins/modal';
import { download as requestDownload } from '@/utils/request';

const demoList = ref<DemoVO[]>([]);
const buttonLoading = ref(false);
const { loading, withLoading } = useLoading(true);
const { showSearch } = useSearchToggle();
const total = ref(0);

const queryFormRef = ref<ElFormInstance>();
const demoFormRef = ref<ElFormInstance>();

const initFormData: DemoForm = {
	id: undefined,
	deptId: undefined,
	userId: undefined,
	orderNum: undefined,
	testKey: undefined,
	value: undefined
};

const data = reactive<PageData<DemoForm, DemoQuery>>({
	form: { ...initFormData },
	queryParams: {
		pageNum: 1,
		pageSize: 10,
		deptId: undefined,
		userId: undefined,
		orderNum: undefined,
		testKey: undefined,
		value: undefined
	},
	rules: {
		deptId: [{ required: true, message: '部门id不能为空', trigger: 'blur' }],
		userId: [{ required: true, message: '用户id不能为空', trigger: 'blur' }],
		orderNum: [{ required: true, message: '排序号不能为空', trigger: 'blur' }],
		testKey: [{ required: true, message: 'key键不能为空', trigger: 'blur' }],
		value: [{ required: true, message: '值不能为空', trigger: 'blur' }]
	}
});

const { queryParams, form, rules } = toRefs(data);
const { ids, single, multiple, handleSelectionChange } = useTableSelection<DemoVO>(item => item.id);
const { dialog, resetForm, openDialog, showDialog, closeDialog } = useFormDialog({
	form,
	formRef: demoFormRef,
	initialFormData: initFormData
});

const onCheckboxChange = ({ records }: { records: DemoVO[] }) => {
	handleSelectionChange(records ?? []);
};

const getList = async () => {
	await withLoading(async () => {
		const res = await listDemo(queryParams.value);
		demoList.value = res.data?.rows ?? [];
		total.value = res.data?.total ?? 0;
	});
};

const cancel = () => {
	resetForm();
	closeDialog();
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

const handleAdd = () => {
	openDialog('添加测试单');
};

const handleUpdate = async (row?: Partial<DemoVO>) => {
	resetForm();
	const demoId = row?.id || ids.value[0];
	const res = await getDemo(demoId);
	Object.assign(form.value, res.data);
	showDialog('修改测试单');
};

const submitForm = () => {
	demoFormRef.value?.validate(async (valid: boolean) => {
		if (!valid) return;
		buttonLoading.value = true;
		try {
			if (form.value.id) {
				await updateDemo(form.value);
			} else {
				await addDemo(form.value);
			}
		} finally {
			buttonLoading.value = false;
		}
		modal.msgSuccess('操作成功');
		closeDialog();
		await getList();
	});
};

const handleDelete = async (row?: Partial<DemoVO>) => {
	const demoIds = row?.id || ids.value;
	try {
		await modal.confirm('是否确认删除测试单编号为"' + demoIds + '"的数据项？');
	} catch {
		return;
	}
	await delDemo(demoIds);
	modal.msgSuccess('删除成功');
	await getList();
};

const handleExport = () => {
	requestDownload('demo/demo/export', { ...queryParams.value }, `demo_${new Date().getTime()}.xlsx`);
};

onMounted(() => {
	getList();
});
</script>

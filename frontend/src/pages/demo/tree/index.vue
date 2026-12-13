<template>
	<crud-page>
		<template #search>
			<search-panel v-model:show="showSearch" v-model:form-ref="queryFormRef" :model="queryParams">
				<el-form-item label="树节点名" prop="treeName">
					<el-input
						v-model="queryParams.treeName"
						placeholder="请输入树节点名"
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
			<q-btn color="primary" unelevated dense no-caps icon="add" label="新增" @click="handleAdd()" />
			<q-btn
				color="grey-7"
				outline
				dense
				no-caps
				icon="unfold_more"
				label="展开/折叠"
				@click="handleToggleExpandAll"
			/>
		</template>

		<template #toolbar-right>
			<right-toolbar v-model:show-search="showSearch" :search="false" @query-table="getList" />
		</template>

		<template #table>
			<data-table
				ref="tableRef"
				:data="treeList"
				:loading="loading"
				fill
				:row-config="{ keyField: 'id' }"
				:tree-config="{ childrenField: 'children', expandAll: isExpandAll }"
			>
				<vxe-column field="treeName" title="树节点名" tree-node min-width="220" />
				<vxe-column field="parentId" title="父id" align="center" min-width="160" show-overflow />
				<vxe-column field="deptId" title="部门id" align="center" min-width="160" show-overflow />
				<vxe-column field="userId" title="用户id" align="center" min-width="160" show-overflow />
				<vxe-column title="操作" align="center" width="150" fixed="right">
					<template #default="scope">
						<q-btn flat dense round size="sm" icon="edit" color="primary" @click="handleUpdate(scope.row)">
							<q-tooltip>修改</q-tooltip>
						</q-btn>
						<q-btn flat dense round size="sm" icon="add" color="secondary" @click="handleAdd(scope.row)">
							<q-tooltip>新增子节点</q-tooltip>
						</q-btn>
						<q-btn flat dense round size="sm" icon="delete" color="negative" @click="handleDelete(scope.row)">
							<q-tooltip>删除</q-tooltip>
						</q-btn>
					</template>
				</vxe-column>
			</data-table>
		</template>
	</crud-page>

	<el-dialog v-model="dialog.visible" :title="dialog.title" width="600px" append-to-body>
		<el-form ref="treeFormRef" :model="form" :rules="rules" label-width="82px">
			<el-form-item label="父id" prop="parentId">
				<el-tree-select
					v-model="form.parentId"
					:data="treeOptions"
					:props="{ value: 'id', label: 'treeName', children: 'children' } as any"
					value-key="id"
					placeholder="选择上级节点"
					check-strictly
					style="width: 100%"
				/>
			</el-form-item>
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
			</el-row>
			<el-form-item label="树节点名" prop="treeName">
				<el-input v-model="form.treeName" placeholder="请输入树节点名" />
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

<script setup lang="ts" name="Tree">
import { onMounted, reactive, ref, toRefs } from 'vue';
import { addTree, delTree, getTree, listTree, updateTree } from '@/api/demo/tree';
import type { TreeForm, TreeQuery, TreeVO } from '@/api/demo/tree/types';
import { useLoading } from '@/hooks/async/useLoading';
import { useFormDialog } from '@/hooks/dialog/useFormDialog';
import { useSearchReset } from '@/hooks/form/useSearchReset';
import { useSearchToggle } from '@/hooks/form/useSearchToggle';
import modal from '@/plugins/modal';
import { handleTree } from '@/utils/ruoyi';

interface TreeOption {
	id: number | string;
	treeName: string;
	children?: TreeOption[];
}

const treeList = ref<TreeVO[]>([]);
const treeOptions = ref<TreeOption[]>([]);
const buttonLoading = ref(false);
const { loading, withLoading } = useLoading(true);
const { showSearch } = useSearchToggle();

const queryFormRef = ref<ElFormInstance>();
const treeFormRef = ref<ElFormInstance>();
const tableRef = ref();

/** 树表展开状态 */
const isExpandAll = ref(true);
const handleToggleExpandAll = () => {
	isExpandAll.value = !isExpandAll.value;
	tableRef.value?.tableRef?.setAllTreeExpand(isExpandAll.value);
};

const initFormData: TreeForm = {
	id: undefined,
	parentId: undefined,
	deptId: undefined,
	userId: undefined,
	treeName: undefined
};

const data = reactive<PageData<TreeForm, TreeQuery>>({
	form: { ...initFormData },
	queryParams: {
		parentId: undefined,
		deptId: undefined,
		userId: undefined,
		treeName: undefined
	},
	rules: {
		parentId: [{ required: true, message: '父id不能为空', trigger: 'blur' }],
		deptId: [{ required: true, message: '部门id不能为空', trigger: 'blur' }],
		userId: [{ required: true, message: '用户id不能为空', trigger: 'blur' }],
		treeName: [{ required: true, message: '树节点名不能为空', trigger: 'blur' }]
	}
});

const { queryParams, form, rules } = toRefs(data);
const { dialog, resetForm, openDialog, showDialog, closeDialog } = useFormDialog({
	form,
	formRef: treeFormRef,
	initialFormData: initFormData
});

const getList = async () => {
	await withLoading(async () => {
		const res = await listTree(queryParams.value);
		const tree = handleTree<TreeVO>(res.data ?? [], 'id', 'parentId');
		if (tree) {
			treeList.value = tree;
		}
	});
};

const getTreeselect = async () => {
	const res = await listTree();
	const root: TreeOption = { id: 0, treeName: '顶级节点', children: [] };
	root.children = handleTree<TreeOption>(res.data, 'id', 'parentId');
	treeOptions.value = [root];
};

const cancel = () => {
	resetForm();
	closeDialog();
};

const handleQuery = () => {
	getList();
};

const { resetQuery } = useSearchReset({
	queryFormRef,
	queryParams,
	afterReset: () => handleQuery()
});

const handleAdd = async (row?: Partial<TreeVO>) => {
	openDialog('添加测试树');
	await getTreeselect();
	form.value.parentId = row && row.id ? row.id : 0;
};

const handleUpdate = async (row: Partial<TreeVO>) => {
	resetForm();
	await getTreeselect();
	if (row) {
		form.value.parentId = row.id;
	}
	const res = await getTree(row.id);
	Object.assign(form.value, res.data);
	showDialog('修改测试树');
};

const submitForm = () => {
	treeFormRef.value?.validate(async (valid: boolean) => {
		if (!valid) return;
		buttonLoading.value = true;
		try {
			if (form.value.id) {
				await updateTree(form.value);
			} else {
				await addTree(form.value);
			}
		} finally {
			buttonLoading.value = false;
		}
		modal.msgSuccess('操作成功');
		closeDialog();
		await getList();
	});
};

const handleDelete = async (row: Partial<TreeVO>) => {
	try {
		await modal.confirm('是否确认删除测试树编号为"' + row.id + '"的数据项？');
	} catch {
		return;
	}
	await delTree(row.id);
	await getList();
	modal.msgSuccess('删除成功');
};

onMounted(() => {
	getList();
});
</script>

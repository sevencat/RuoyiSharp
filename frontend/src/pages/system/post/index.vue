<template>
	<crud-page>
		<template #tree>
			<tree-panel
				ref="treePanelRef"
				v-model:collapsed="treeCollapsed"
				title="部门结构"
				placeholder="请输入部门名称"
				:data="deptOptions"
				@node-click="handleNodeClick"
			/>
		</template>

		<template #search>
			<search-panel v-model:show="showSearch" v-model:form-ref="queryFormRef" :model="queryParams">
				<el-form-item label="岗位编码" prop="postCode">
					<el-input
						v-model="queryParams.postCode"
						placeholder="请输入岗位编码"
						clearable
						@keyup.enter="handleQuery"
					/>
				</el-form-item>
				<el-form-item label="岗位名称" prop="postName">
					<el-input
						v-model="queryParams.postName"
						placeholder="请输入岗位名称"
						clearable
						@keyup.enter="handleQuery"
					/>
				</el-form-item>
				<el-form-item label="类别编码" prop="postCategory">
					<el-input
						v-model="queryParams.postCategory"
						placeholder="请输入类别编码"
						clearable
						@keyup.enter="handleQuery"
					/>
				</el-form-item>
				<el-form-item label="部门" prop="deptId">
					<el-tree-select
						v-model="queryParams.deptId"
						:data="deptOptions"
						:props="{ value: 'id', label: 'label', children: 'children' } as any"
						value-key="id"
						placeholder="请选择部门"
						check-strictly
						clearable
						style="width: 200px"
					/>
				</el-form-item>
				<el-form-item label="状态" prop="status">
					<el-select v-model="queryParams.status" placeholder="岗位状态" clearable style="width: 160px">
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
			<q-btn
				v-hasPermi="['system:post:add']"
				color="primary"
				unelevated
				dense
				no-caps
				icon="add"
				label="新增"
				@click="handleAdd"
			/>
			<q-btn
				v-hasPermi="['system:post:edit']"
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
				v-hasPermi="['system:post:remove']"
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
				v-hasPermi="['system:post:export']"
				color="warning"
				unelevated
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
				:data="postList"
				:loading="loading"
				fill
				:row-config="{ keyField: 'postId' }"
				:checkbox-config="{ reserve: true, highlight: true }"
				@checkbox-change="onCheckboxChange"
				@checkbox-all="onCheckboxChange"
			>
				<vxe-column type="checkbox" width="48" align="center" />
				<vxe-column field="postCode" title="岗位编码" align="center" min-width="120" />
				<vxe-column field="postCategory" title="类别编码" align="center" min-width="120" />
				<vxe-column field="postName" title="岗位名称" align="center" min-width="120" />
				<vxe-column field="deptName" title="部门" align="center" min-width="120" />
				<vxe-column field="postSort" title="排序" align="center" width="80" />
				<vxe-column field="status" title="状态" align="center" width="90">
					<template #default="scope">
						<dict-tag :options="sys_normal_disable" :value="scope.row.status" />
					</template>
				</vxe-column>
				<vxe-column field="createTime" title="创建时间" align="center" width="180">
					<template #default="scope">{{ parseTime(scope.row.createTime) }}</template>
				</vxe-column>
				<vxe-column title="操作" align="center" width="140" fixed="right">
					<template #default="scope">
						<q-btn
							v-hasPermi="['system:post:edit']"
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
							v-hasPermi="['system:post:remove']"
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

	<!-- 新增 / 修改岗位 -->
	<el-dialog v-model="dialog.visible" :title="dialog.title" width="520px" append-to-body>
		<el-form ref="postFormRef" :model="form" :rules="rules" label-width="82px">
			<el-form-item label="岗位名称" prop="postName">
				<el-input v-model="form.postName" placeholder="请输入岗位名称" />
			</el-form-item>
			<el-form-item label="部门" prop="deptId">
				<el-tree-select
					v-model="form.deptId"
					:data="deptOptions"
					:props="{ value: 'id', label: 'label', children: 'children' } as any"
					value-key="id"
					placeholder="请选择部门"
					check-strictly
					style="width: 100%"
				/>
			</el-form-item>
			<el-form-item label="岗位编码" prop="postCode">
				<el-input v-model="form.postCode" placeholder="请输入编码名称" />
			</el-form-item>
			<el-form-item label="类别编码" prop="postCategory">
				<el-input v-model="form.postCategory" placeholder="请输入类别编码" />
			</el-form-item>
			<el-form-item label="岗位顺序" prop="postSort">
				<el-input-number v-model="form.postSort" controls-position="right" :min="0" />
			</el-form-item>
			<el-form-item label="岗位状态" prop="status">
				<el-radio-group v-model="form.status">
					<el-radio v-for="dict in sys_normal_disable" :key="dict.value" :value="dict.value">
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

<script setup lang="ts" name="Post">
import { onMounted, reactive, ref, toRefs } from 'vue';
import type { DeptTreeVO, DeptVO } from '@/api/system/dept/types';
import { addPost, delPost, deptTreeSelect, getPost, listPost, updatePost } from '@/api/system/post';
import type { PostForm, PostQuery, PostVO } from '@/api/system/post/types';
import { useFormDialog } from '@/hooks/dialog/useFormDialog';
import { useLoading } from '@/hooks/async/useLoading';
import { useSearchReset } from '@/hooks/form/useSearchReset';
import { useSearchToggle } from '@/hooks/form/useSearchToggle';
import { useTableSelection } from '@/hooks/table/useTableSelection';
import { useTreeCollapsed } from '@/hooks/tree/useTreeCollapsed';
import modal from '@/plugins/modal';
import { useDict } from '@/utils/dict';
import { download as requestDownload } from '@/utils/request';
import { parseTime } from '@/utils/ruoyi';

const { sys_normal_disable } = toRefs<any>(useDict('sys_normal_disable'));

const postList = ref<PostVO[]>([]);
const { loading, withLoading } = useLoading(true);
const { showSearch } = useSearchToggle();
const { ids, single, multiple, handleSelectionChange } = useTableSelection<PostVO>(item => item.postId);
const total = ref(0);
const { treeCollapsed } = useTreeCollapsed();
const deptOptions = ref<DeptTreeVO[]>([]);
const treePanelRef = ref();
const postFormRef = ref<ElFormInstance>();
const queryFormRef = ref<ElFormInstance>();

const initFormData: PostForm = {
	postId: undefined,
	deptId: undefined,
	postCode: '',
	postName: '',
	postCategory: '',
	postSort: 0,
	status: '0',
	remark: ''
};

const data = reactive<PageData<PostForm, PostQuery>>({
	form: { ...initFormData },
	queryParams: {
		pageNum: 1,
		pageSize: 10,
		deptId: undefined,
		belongDeptId: undefined,
		postCode: '',
		postName: '',
		postCategory: '',
		status: ''
	},
	rules: {
		postName: [{ required: true, message: '岗位名称不能为空', trigger: 'blur' }],
		postCode: [{ required: true, message: '岗位编码不能为空', trigger: 'blur' }],
		deptId: [{ required: true, message: '部门不能为空', trigger: 'blur' }],
		postSort: [{ required: true, message: '岗位顺序不能为空', trigger: 'blur' }]
	}
});

const { queryParams, form, rules } = toRefs<PageData<PostForm, PostQuery>>(data);
const { dialog, resetForm, openDialog, showDialog, closeDialog } = useFormDialog({
	form,
	formRef: postFormRef,
	initialFormData: initFormData
});

const { resetQuery } = useSearchReset({
	queryFormRef,
	queryParams,
	pageNumKey: 'pageNum',
	resetExtras: () => {
		queryParams.value.deptId = undefined;
		queryParams.value.belongDeptId = undefined;
		treePanelRef.value?.setCurrentKey(null);
	},
	afterReset: () => handleQuery()
});

const onCheckboxChange = ({ records }: { records: PostVO[] }) => {
	handleSelectionChange(records ?? []);
};

const getTreeSelect = async () => {
	const res = await deptTreeSelect();
	deptOptions.value = res.data;
};

const handleNodeClick = (nodeData: DeptVO) => {
	queryParams.value.belongDeptId = nodeData.id;
	queryParams.value.deptId = undefined;
	handleQuery();
};

const getList = async () => {
	await withLoading(async () => {
		const res = await listPost(queryParams.value);
		postList.value = res.data?.rows ?? [];
		total.value = res.data?.total ?? 0;
	});
};

const cancel = () => {
	closeDialog();
	resetForm();
};

const handleQuery = () => {
	queryParams.value.pageNum = 1;
	if (queryParams.value.deptId) {
		queryParams.value.belongDeptId = undefined;
	}
	getList();
};

const handleAdd = () => {
	openDialog('添加岗位');
};

const handleUpdate = async (row?: Partial<PostVO>) => {
	resetForm();
	const postId = row?.postId || ids.value[0];
	const res = await getPost(postId);
	Object.assign(form.value, res.data);
	showDialog('修改岗位');
};

const submitForm = () => {
	postFormRef.value?.validate(async (valid: boolean) => {
		if (!valid) return;
		form.value.postId ? await updatePost(form.value) : await addPost(form.value);
		modal.msgSuccess('操作成功');
		closeDialog();
		await getList();
	});
};

const handleDelete = async (row?: Partial<PostVO>) => {
	const postIds = row?.postId || ids.value;
	try {
		await modal.confirm('是否确认删除岗位编号为"' + postIds + '"的数据项？');
	} catch {
		return;
	}
	await delPost(postIds);
	await getList();
	modal.msgSuccess('删除成功');
};

const handleExport = () => {
	requestDownload('system/post/export', { ...queryParams.value }, `post_${new Date().getTime()}.xlsx`);
};

onMounted(() => {
	getTreeSelect();
	getList();
});
</script>

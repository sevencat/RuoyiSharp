<template>
	<crud-page>
		<template #search>
			<search-panel v-model:show="showSearch" v-model:form-ref="queryFormRef" :model="queryParams">
				<el-form-item label="部门名称" prop="deptName">
					<el-input
						v-model="queryParams.deptName"
						placeholder="请输入部门名称"
						clearable
						@keyup.enter="handleQuery"
					/>
				</el-form-item>
				<el-form-item label="类别编码" prop="deptCategory">
					<el-input
						v-model="queryParams.deptCategory"
						placeholder="请输入类别编码"
						clearable
						@keyup.enter="handleQuery"
					/>
				</el-form-item>
				<el-form-item label="状态" prop="status">
					<el-select v-model="queryParams.status" placeholder="部门状态" clearable style="width: 160px">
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
				v-hasPermi="['system:dept:add']"
				color="primary"
				unelevated
				dense
				no-caps
				icon="add"
				label="新增"
				@click="handleAdd()"
			/>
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
				:data="deptList"
				:loading="loading"
				fill
				:row-config="{ keyField: 'deptId' }"
				:tree-config="{ childrenField: 'children', expandAll: isExpandAll }"
			>
				<vxe-column field="deptName" title="部门名称" tree-node min-width="220" />
				<vxe-column field="deptCategory" title="类别编码" align="center" min-width="140" />
				<vxe-column field="orderNum" title="排序" align="center" width="100" />
				<vxe-column field="status" title="状态" align="center" width="100">
					<template #default="scope">
						<dict-tag :options="sys_normal_disable" :value="scope.row.status" />
					</template>
				</vxe-column>
				<vxe-column field="createTime" title="创建时间" align="center" width="180">
					<template #default="scope">{{ parseTime(scope.row.createTime) }}</template>
				</vxe-column>
				<vxe-column title="操作" align="center" width="160" fixed="right">
					<template #default="scope">
						<q-btn
							v-hasPermi="['system:dept:edit']"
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
							v-hasPermi="['system:dept:add']"
							flat
							dense
							round
							size="sm"
							icon="add"
							color="secondary"
							@click="handleAdd(scope.row)"
						>
							<q-tooltip>新增子部门</q-tooltip>
						</q-btn>
						<q-btn
							v-hasPermi="['system:dept:remove']"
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
	</crud-page>

	<!-- 新增 / 修改部门 -->
	<el-dialog v-model="dialog.visible" :title="dialog.title" width="620px" append-to-body destroy-on-close>
		<el-form ref="deptFormRef" :model="form" :rules="rules" label-width="82px">
			<el-row :gutter="12">
				<el-col v-if="form.parentId !== 0" :span="24">
					<el-form-item label="上级部门" prop="parentId">
						<el-tree-select
							v-model="form.parentId"
							:data="deptOptions"
							:props="{ value: 'deptId', label: 'deptName', children: 'children' } as any"
							value-key="deptId"
							placeholder="选择上级部门"
							check-strictly
							style="width: 100%"
						/>
					</el-form-item>
				</el-col>
				<el-col :span="12">
					<el-form-item label="部门名称" prop="deptName">
						<el-input v-model="form.deptName" placeholder="请输入部门名称" />
					</el-form-item>
				</el-col>
				<el-col :span="12">
					<el-form-item label="类别编码" prop="deptCategory">
						<el-input v-model="form.deptCategory" placeholder="请输入类别编码" />
					</el-form-item>
				</el-col>
				<el-col :span="12">
					<el-form-item label="显示排序" prop="orderNum">
						<el-input-number v-model="form.orderNum" controls-position="right" :min="0" />
					</el-form-item>
				</el-col>
				<el-col :span="12">
					<el-form-item label="负责人" prop="leader">
						<el-select v-model="form.leader" placeholder="请选择负责人" style="width: 100%">
							<el-option
								v-for="item in deptUserList"
								:key="item.userId"
								:label="item.userName"
								:value="item.userId"
							/>
						</el-select>
					</el-form-item>
				</el-col>
				<el-col :span="12">
					<el-form-item label="联系电话" prop="phone">
						<el-input v-model="form.phone" placeholder="请输入联系电话" maxlength="11" />
					</el-form-item>
				</el-col>
				<el-col :span="12">
					<el-form-item label="邮箱" prop="email">
						<el-input v-model="form.email" placeholder="请输入邮箱" maxlength="50" />
					</el-form-item>
				</el-col>
				<el-col :span="24">
					<el-form-item label="部门状态">
						<el-radio-group v-model="form.status">
							<el-radio v-for="dict in sys_normal_disable" :key="dict.value" :value="dict.value">
								{{ dict.label }}
							</el-radio>
						</el-radio-group>
					</el-form-item>
				</el-col>
			</el-row>
		</el-form>
		<template #footer>
			<div class="dialog-footer">
				<el-button type="primary" @click="submitForm">确 定</el-button>
				<el-button @click="cancel">取 消</el-button>
			</div>
		</template>
	</el-dialog>
</template>

<script setup lang="ts" name="Dept">
import { computed, onMounted, reactive, ref, toRefs } from 'vue';
import { addDept, delDept, getDept, listDept, listDeptExcludeChild, updateDept } from '@/api/system/dept';
import type { DeptForm, DeptQuery, DeptVO } from '@/api/system/dept/types';
import { listUserByDeptId } from '@/api/system/user';
import type { UserVO } from '@/api/system/user/types';
import { useLoading } from '@/hooks/async/useLoading';
import { useDialogState } from '@/hooks/dialog/useDialogState';
import { useSearchReset } from '@/hooks/form/useSearchReset';
import { useSearchToggle } from '@/hooks/form/useSearchToggle';
import modal from '@/plugins/modal';
import { useDict } from '@/utils/dict';
import { handleTree, parseTime } from '@/utils/ruoyi';

interface DeptOptionsType {
	deptId: number | string;
	deptName: string;
	children: DeptOptionsType[];
}

const { sys_normal_disable } = toRefs<any>(useDict('sys_normal_disable'));

const deptList = ref<DeptVO[]>([]);
const { loading, withLoading } = useLoading(true);
const { showSearch } = useSearchToggle();
const deptOptions = ref<DeptOptionsType[]>([]);
const deptUserList = ref<UserVO[]>([]);

const tableRef = ref();
const queryFormRef = ref<ElFormInstance>();
const deptFormRef = ref<ElFormInstance>();

/** vxe 的 expandAll 绑定值，展开/折叠切换即可 */
const isExpandAll = ref(true);

const handleToggleExpandAll = () => {
	isExpandAll.value = !isExpandAll.value;
	// vxe 需要在数据或配置变化后重设，直接操作实例最稳
	tableRef.value?.tableRef?.setAllTreeExpand(isExpandAll.value);
};

const initFormData: DeptForm = {
	deptId: undefined,
	parentId: undefined,
	deptName: undefined,
	deptCategory: undefined,
	orderNum: 0,
	leader: undefined,
	phone: undefined,
	email: undefined,
	status: '0'
};

const initData: PageData<DeptForm, DeptQuery> = {
	form: { ...initFormData },
	queryParams: {
		pageNum: 1,
		pageSize: 10,
		deptName: undefined,
		deptCategory: undefined,
		status: undefined
	},
	rules: {
		parentId: [{ required: true, message: '上级部门不能为空', trigger: 'blur' }],
		deptName: [{ required: true, message: '部门名称不能为空', trigger: 'blur' }],
		orderNum: [{ required: true, message: '显示排序不能为空', trigger: 'blur' }],
		email: [{ type: 'email', message: '请输入正确的邮箱地址', trigger: ['blur', 'change'] }],
		phone: [{ pattern: /^1[3456789][0-9]\d{8}$/, message: '请输入正确的手机号码', trigger: 'blur' }]
	}
};

const data = reactive<PageData<DeptForm, DeptQuery>>(initData);
const { queryParams, form, rules } = toRefs<PageData<DeptForm, DeptQuery>>(data);
const { dialog, openDialog, closeDialog, setTitle } = useDialogState();

const getList = async () => {
	await withLoading(async () => {
		const res = await listDept(queryParams.value);
		const tree = handleTree<DeptVO>(res.data, 'deptId');
		if (tree) {
			deptList.value = tree;
		}
	});
};

async function getDeptAllUser(deptId: any) {
	if (deptId !== null && deptId !== '' && deptId !== undefined) {
		const res = await listUserByDeptId(deptId);
		deptUserList.value = res.data;
	}
}

const cancel = () => {
	reset();
	closeDialog();
};

const reset = () => {
	form.value = { ...initFormData };
	deptFormRef.value?.resetFields();
};

const handleQuery = () => {
	getList();
};

const { resetQuery } = useSearchReset({
	queryFormRef,
	queryParams,
	afterReset: () => handleQuery()
});

const handleAdd = async (row?: Partial<DeptVO>) => {
	reset();
	const res = await listDept();
	const tree = handleTree<DeptOptionsType>(res.data, 'deptId');
	if (tree) {
		deptOptions.value = tree;
		if (row && row.deptId) {
			form.value.parentId = row?.deptId;
		}
		setTitle('添加部门');
		openDialog();
	}
};

const handleUpdate = async (row: Partial<DeptVO>) => {
	reset();
	getDeptAllUser(row.deptId);
	const res = await getDept(row.deptId);
	form.value = res.data;
	const response = await listDeptExcludeChild(row.deptId);
	const tree = handleTree<DeptOptionsType>(response.data, 'deptId');
	if (tree) {
		deptOptions.value = tree;
		if (tree.length === 0) {
			deptOptions.value.push({
				deptId: res.data.parentId,
				deptName: res.data.parentName,
				children: []
			});
		}
	}
	setTitle('修改部门');
	openDialog();
};

const submitForm = () => {
	deptFormRef.value?.validate(async (valid: boolean) => {
		if (!valid) return;
		form.value.deptId ? await updateDept(form.value) : await addDept(form.value);
		modal.msgSuccess('操作成功');
		closeDialog();
		await getList();
	});
};

const handleDelete = async (row: Partial<DeptVO>) => {
	try {
		await modal.confirm('是否确认删除名称为"' + row.deptName + '"的数据项?');
	} catch {
		return;
	}
	await delDept(row.deptId);
	await getList();
	modal.msgSuccess('删除成功');
};

onMounted(() => {
	getList();
});
</script>

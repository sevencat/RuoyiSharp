<template>
	<crud-page>
		<template #search>
			<search-panel v-model:show="showSearch" v-model:form-ref="queryFormRef" :model="queryParams">
				<el-form-item label="角色名称" prop="roleName">
					<el-input
						v-model="queryParams.roleName"
						placeholder="请输入角色名称"
						clearable
						@keyup.enter="handleQuery"
					/>
				</el-form-item>
				<el-form-item label="权限字符" prop="roleKey">
					<el-input
						v-model="queryParams.roleKey"
						placeholder="请输入权限字符"
						clearable
						@keyup.enter="handleQuery"
					/>
				</el-form-item>
				<el-form-item label="状态" prop="status">
					<el-select v-model="queryParams.status" placeholder="角色状态" clearable style="width: 160px">
						<el-option v-for="dict in sys_normal_disable" :key="dict.value" :label="dict.label" :value="dict.value" />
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
				v-hasPermi="['system:role:add']"
				color="primary"
				unelevated
				dense
				no-caps
				icon="add"
				label="新增"
				@click="handleAdd()"
			/>
			<q-btn
				v-hasPermi="['system:role:edit']"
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
				v-hasPermi="['system:role:remove']"
				color="negative"
				unelevated
				dense
				no-caps
				icon="delete"
				label="删除"
				:disable="ids.length === 0"
				@click="handleDelete()"
			/>
			<q-btn
				v-hasPermi="['system:role:export']"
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
				:data="roleList"
				:loading="loading"
				fill
				:row-config="{ keyField: 'roleId' }"
				:checkbox-config="{ reserve: true, highlight: true }"
				@checkbox-change="onCheckboxChange"
				@checkbox-all="onCheckboxChange"
			>
				<vxe-column type="checkbox" width="48" align="center" />
				<vxe-column field="roleName" title="角色名称" min-width="150" show-overflow />
				<vxe-column field="roleKey" title="权限字符" min-width="160" show-overflow />
				<vxe-column field="roleSort" title="显示顺序" align="center" width="100" />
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
				<vxe-column field="createTime" title="创建时间" align="center" width="180">
					<template #default="scope">{{ parseTime(scope.row.createTime) }}</template>
				</vxe-column>
				<vxe-column title="操作" align="center" width="170" fixed="right">
					<template #default="scope">
						<template v-if="!isAdminRole(scope.row)">
							<q-btn
								v-hasPermi="['system:role:edit']"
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
								v-hasPermi="['system:role:edit']"
								flat
								dense
								round
								size="sm"
								icon="verified_user"
								color="teal"
								@click="handleDataScope(scope.row)"
							>
								<q-tooltip>分配权限</q-tooltip>
							</q-btn>
							<q-btn
								v-hasPermi="['system:role:edit']"
								flat
								dense
								round
								size="sm"
								icon="people"
								color="indigo"
								@click="handleAuthUser(scope.row)"
							>
								<q-tooltip>分配用户</q-tooltip>
							</q-btn>
							<q-btn
								v-hasPermi="['system:role:remove']"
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
						<span v-else class="text-grey-5 text-caption">内置角色</span>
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

	<!-- 新增 / 修改角色 -->
	<el-dialog v-model="dialog.visible" :title="dialog.title" width="700px" append-to-body>
		<el-form ref="roleFormRef" :model="form" :rules="rules" label-width="96px">
			<el-row :gutter="16">
				<el-col :span="12">
					<el-form-item label="角色名称" prop="roleName">
						<el-input v-model="form.roleName" placeholder="请输入角色名称" />
					</el-form-item>
				</el-col>
				<el-col :span="12">
					<el-form-item label="权限字符" prop="roleKey">
						<el-input v-model="form.roleKey" placeholder="请输入权限字符" />
					</el-form-item>
				</el-col>
				<el-col :span="12">
					<el-form-item label="角色顺序" prop="roleSort">
						<el-input-number v-model="form.roleSort" controls-position="right" :min="0" />
					</el-form-item>
				</el-col>
				<el-col :span="12">
					<el-form-item label="状态">
						<el-radio-group v-model="form.status">
							<el-radio v-for="dict in sys_normal_disable" :key="dict.value" :value="dict.value">
								{{ dict.label }}
							</el-radio>
						</el-radio-group>
					</el-form-item>
				</el-col>
				<el-col :span="24">
					<el-form-item label="备注">
						<el-input v-model="form.remark" type="textarea" :rows="3" placeholder="请输入内容" />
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

	<!-- 分配权限（菜单 + 数据） -->
	<el-dialog v-model="openDataScope" :title="dialog.title" width="780px" append-to-body>
		<q-tabs v-model="permissionTab" dense align="left" class="q-mb-sm">
			<q-tab name="menu" label="菜单权限" no-caps />
			<q-tab name="data" label="数据权限" no-caps />
		</q-tabs>

		<q-tab-panels v-model="permissionTab" animated class="perm-panels">
			<!-- 菜单权限 -->
			<q-tab-panel name="menu" class="q-pa-none">
				<div class="perm-toolbar">
					<q-toggle v-model="menuExpand" dense label="展开/折叠" @update:model-value="toggleMenuExpand" />
					<q-toggle v-model="menuNodeAll" dense label="全选/全不选" @update:model-value="toggleMenuAll" />
					<q-toggle
						v-model="form.menuCheckStrictly"
						dense
						label="父子联动"
						@update:model-value="onLinkageChange"
					/>
				</div>

				<q-scroll-area class="perm-tree">
					<q-tree
						ref="menuTreeRef"
						:nodes="menuTreeNodes"
						node-key="id"
						label-key="label"
						children-key="children"
						:tick-strategy="form.menuCheckStrictly ? 'strict' : 'none'"
						:expanded="expandedKeys"
						no-selection-unset
						v-model:ticked="tickedMenuKeys"
						class="q-pa-sm"
					>
						<template #default-header="scope">
							<span class="perm-node" :class="{ 'perm-node--disabled': scope.node.disabled }">
								<span class="ellipsis">{{ scope.node.label }}</span>
								<q-badge v-if="scope.node.menuType === 'F'" color="orange" label="按钮" class="q-ml-xs" />
								<q-icon v-if="scope.node.visible === '1'" name="visibility_off" size="14px" class="q-ml-xs">
									<q-tooltip>菜单隐藏</q-tooltip>
								</q-icon>
								<q-icon v-if="scope.node.disabled" name="block" size="14px" class="perm-node__blocked">
									<q-tooltip>停用</q-tooltip>
								</q-icon>
							</span>
						</template>
					</q-tree>
				</q-scroll-area>
			</q-tab-panel>

			<!-- 数据权限 -->
			<q-tab-panel name="data" class="q-pa-none">
				<el-form label-width="90px">
					<el-form-item label="权限范围">
						<el-select v-model="form.dataScope" style="width: 220px" @change="dataScopeSelectChange">
							<el-option
								v-for="item in dataScopeOptions"
								:key="item.value"
								:label="item.label"
								:value="item.value"
							/>
						</el-select>
					</el-form-item>
				</el-form>

				<template v-if="form.dataScope === '2'">
					<div class="perm-toolbar">
						<q-toggle v-model="deptExpand" dense label="展开/折叠" @update:model-value="toggleDeptExpand" />
						<q-toggle v-model="deptNodeAll" dense label="全选/全不选" @update:model-value="toggleDeptAll" />
						<q-toggle
							v-model="form.deptCheckStrictly"
							dense
							label="父子联动"
							@update:model-value="onLinkageChange"
						/>
					</div>
					<q-scroll-area class="perm-tree">
						<q-tree
							ref="deptTreeRef"
							:nodes="deptTreeNodes"
							node-key="id"
							label-key="label"
							children-key="children"
							:tick-strategy="form.deptCheckStrictly ? 'strict' : 'none'"
							:expanded="deptExpandedKeys"
							v-model:ticked="tickedDeptKeys"
							class="q-pa-sm"
						/>
					</q-scroll-area>
				</template>
			</q-tab-panel>
		</q-tab-panels>

		<template #footer>
			<div class="dialog-footer">
				<el-button type="primary" @click="submitDataScope">确 定</el-button>
				<el-button @click="cancelDataScope">取 消</el-button>
			</div>
		</template>
	</el-dialog>
</template>

<script setup lang="ts" name="Role">
import { onMounted, reactive, ref, toRefs } from 'vue';
import { useRouter } from 'vue-router';
import { roleMenuTreeselect } from '@/api/system/menu';
import type { MenuTreeOption, RoleMenuTree } from '@/api/system/menu/types';
import {
	addRole,
	changeRoleStatus,
	deptTreeSelect,
	delRole,
	getRole,
	listRole,
	updateRole,
	updateRolePermission
} from '@/api/system/role';
import type { DeptTreeOption, RoleDeptTree, RoleForm, RoleQuery, RoleVO } from '@/api/system/role/types';
import { useLoading } from '@/hooks/async/useLoading';
import { useDateRangeQuery } from '@/hooks/form/useDateRangeQuery';
import { useSearchReset } from '@/hooks/form/useSearchReset';
import { useSearchToggle } from '@/hooks/form/useSearchToggle';
import { useTableSelection } from '@/hooks/table/useTableSelection';
import modal from '@/plugins/modal';
import { useDict } from '@/utils/dict';
import { download as requestDownload } from '@/utils/request';
import { parseTime } from '@/utils/ruoyi';

const router = useRouter();
const { sys_normal_disable } = toRefs<any>(useDict('sys_normal_disable'));

const roleList = ref<RoleVO[]>([]);
const { loading, withLoading } = useLoading(true);
const { showSearch } = useSearchToggle();
const total = ref(0);
const { dateRange, applyDateRange, resetDateRange } = useDateRangeQuery();

const queryFormRef = ref<ElFormInstance>();
const roleFormRef = ref<ElFormInstance>();
const menuTreeRef = ref();
const deptTreeRef = ref();

/** 内置超级管理员角色，不允许编辑权限/删除 */
const ADMIN_ROLE_ID = '1761300000000000001';
const isAdminRole = (row: Partial<RoleVO>) => String(row.roleId) === ADMIN_ROLE_ID;

const dataScopeOptions = [
	{ value: '1', label: '全部数据权限' },
	{ value: '2', label: '自定数据权限' },
	{ value: '3', label: '本部门数据权限' },
	{ value: '4', label: '本部门及以下数据权限' },
	{ value: '5', label: '仅本人数据权限' }
];

const initForm: RoleForm = {
	roleId: undefined,
	roleName: '',
	roleKey: '',
	roleSort: 1,
	status: '0',
	menuCheckStrictly: true,
	deptCheckStrictly: true,
	remark: '',
	dataScope: '1',
	menuIds: [],
	deptIds: []
};

const data = reactive<PageData<RoleForm, RoleQuery>>({
	form: { ...initForm },
	queryParams: {
		pageNum: 1,
		pageSize: 10,
		roleName: '',
		roleKey: '',
		status: ''
	},
	rules: {
		roleName: [{ required: true, message: '角色名称不能为空', trigger: 'blur' }],
		roleKey: [{ required: true, message: '权限字符不能为空', trigger: 'blur' }],
		roleSort: [{ required: true, message: '角色顺序不能为空', trigger: 'blur' }]
	}
});

const { queryParams, form, rules } = toRefs<PageData<RoleForm, RoleQuery>>(data);
const { ids, single, handleSelectionChange } = useTableSelection<RoleVO>(item => item.roleId);

const dialog = reactive<DialogOption>({ visible: false, title: '' });
const openDataScope = ref(false);
const permissionTab = ref<'menu' | 'data'>('menu');

/* ---------------- 权限树状态 ---------------- */

const menuTreeNodes = ref<any[]>([]);
const deptTreeNodes = ref<any[]>([]);
const tickedMenuKeys = ref<string[]>([]);
const tickedDeptKeys = ref<string[]>([]);
const expandedKeys = ref<string[]>([]);
const deptExpandedKeys = ref<string[]>([]);
const menuExpand = ref(false);
const menuNodeAll = ref(false);
const deptExpand = ref(true);
const deptNodeAll = ref(false);

/** 菜单/部门原始树索引，用于推导半选父节点与全选 */
const menuIndex = new Map<string, any>();
const menuChildrenMap = new Map<string, string[]>();
const deptIndex = new Map<string, any>();
const deptChildrenMap = new Map<string, string[]>();

const toMenuNodes = (nodes: MenuTreeOption[]): any[] => {
	return (nodes ?? []).map(node => ({
		id: String(node.id),
		label: node.label,
		menuType: node.menuType,
		visible: node.visible,
		disabled: node.disabled,
		children: node.children?.length ? toMenuNodes(node.children) : undefined
	}));
};

const toDeptNodes = (nodes: DeptTreeOption[]): any[] => {
	return (nodes ?? []).map(node => ({
		id: String(node.id),
		label: node.label,
		children: node.children?.length ? toDeptNodes(node.children) : undefined
	}));
};

/** 建立索引：id → 节点、id → 子 id 列表 */
const buildIndex = (nodes: any[], index: Map<string, any>, childMap: Map<string, string[]>) => {
	nodes.forEach(node => {
		const children = node.children ?? [];
		index.set(node.id, node);
		childMap.set(
			node.id,
			children.map((c: any) => c.id)
		);
		if (children.length) buildIndex(children, index, childMap);
	});
};

/** 收集全部节点 id */
const collectAllIds = (childMap: Map<string, string[]>) => {
	const result: string[] = [];
	childMap.forEach((_, id) => result.push(id));
	return result;
};

/**
 * 推导半选父节点
 *
 * QTree 的 v-model:ticked 只给完全勾选的节点，半选父节点不会出现；
 * 而后端需要父级菜单 id 才能挂上子权限，因此这里补上「有勾选子孙但自身未勾选」的节点。
 */
const withHalfCheckedParents = (ticked: string[], childMap: Map<string, string[]>) => {
	const tickedSet = new Set(ticked);
	const result = new Set(ticked);

	const hasTickedDescendant = (id: string): boolean => {
		const children = childMap.get(id) ?? [];
		return children.some(child => tickedSet.has(child) || hasTickedDescendant(child));
	};

	childMap.forEach((_, id) => {
		if (!tickedSet.has(id) && hasTickedDescendant(id)) {
			result.add(id);
		}
	});
	return Array.from(result);
};

/* ---------------- 查询 ---------------- */

const onCheckboxChange = ({ records }: { records: RoleVO[] }) => {
	handleSelectionChange(records ?? []);
};

const getList = async () => {
	await withLoading(async () => {
		const res = await listRole(applyDateRange(queryParams.value));
		roleList.value = res.data?.rows ?? [];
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

/* ---------------- CRUD ---------------- */

const reset = () => {
	form.value = { ...initForm, menuIds: [], deptIds: [] };
	roleFormRef.value?.resetFields();
	roleFormRef.value?.clearValidate();
};

const cancel = () => {
	reset();
	dialog.visible = false;
};

const handleAdd = () => {
	reset();
	dialog.title = '添加角色';
	dialog.visible = true;
};

const handleUpdate = async (row?: Partial<RoleVO>) => {
	reset();
	const roleId = row?.roleId || ids.value[0];
	const { data: roleData } = await getRole(roleId);
	Object.assign(form.value, roleData);
	form.value.roleSort = Number(form.value.roleSort);
	// 菜单分配在「分配权限」弹窗里做，这里预置已有菜单避免基础信息保存时误清空
	const { checkedKeys } = await getRoleMenuTreeselect(roleId);
	form.value.menuIds = checkedKeys ?? [];
	dialog.title = '修改角色';
	dialog.visible = true;
};

const submitForm = () => {
	roleFormRef.value?.validate(async (valid: boolean) => {
		if (!valid) return;
		form.value.roleId ? await updateRole(form.value) : await addRole(form.value);
		modal.msgSuccess('操作成功');
		dialog.visible = false;
		await getList();
	});
};

const handleDelete = async (row?: Partial<RoleVO>) => {
	const roleIds = row?.roleId || ids.value;
	try {
		await modal.confirm('是否确认删除角色编号为"' + roleIds + '"的数据项?');
	} catch {
		return;
	}
	await delRole(roleIds);
	await getList();
	modal.msgSuccess('删除成功');
};

const handleStatusChange = async (row: Partial<RoleVO>) => {
	const text = row.status === '0' ? '启用' : '停用';
	try {
		await modal.confirm('确认要"' + text + '""' + row.roleName + '"角色吗?');
		await changeRoleStatus(row.roleId, row.status);
		modal.msgSuccess(text + '成功');
	} catch {
		row.status = row.status === '0' ? '1' : '0';
	}
};

const handleExport = () => {
	requestDownload('system/role/export', { ...queryParams.value }, `role_${new Date().getTime()}.xlsx`);
};

const handleAuthUser = (row: Partial<RoleVO>) => {
	router.push('/system/role-auth/user/' + row.roleId);
};

/* ---------------- 权限分配 ---------------- */

const getRoleMenuTreeselect = (roleId: string | number) => {
	return roleMenuTreeselect(roleId).then((res): RoleMenuTree => {
		menuTreeNodes.value = toMenuNodes(res.data.menus ?? []);
		menuIndex.clear();
		menuChildrenMap.clear();
		buildIndex(menuTreeNodes.value, menuIndex, menuChildrenMap);
		return res.data;
	});
};

const getRoleDeptTreeSelect = async (roleId: string | number) => {
	const res = await deptTreeSelect(roleId);
	deptTreeNodes.value = toDeptNodes(res.data.depts ?? []);
	deptIndex.clear();
	deptChildrenMap.clear();
	buildIndex(deptTreeNodes.value, deptIndex, deptChildrenMap);
	return res.data as RoleDeptTree;
};

const handleDataScope = async (row: Partial<RoleVO>) => {
	permissionTab.value = 'menu';
	const { data: roleData } = await getRole(row.roleId);
	Object.assign(form.value, roleData);
	const menuRes = await getRoleMenuTreeselect(row.roleId);
	const deptRes = await getRoleDeptTreeSelect(row.roleId);

	tickedMenuKeys.value = (menuRes.checkedKeys ?? []).map(String);
	tickedDeptKeys.value = (deptRes.checkedKeys ?? []).map(String);
	menuNodeAll.value = false;
	deptNodeAll.value = false;
	expandedKeys.value = menuExpand.value ? collectAllIds(menuChildrenMap) : [];
	deptExpandedKeys.value = deptExpand.value ? collectAllIds(deptChildrenMap) : [];

	dialog.title = '分配权限';
	openDataScope.value = true;
};

/** 展开/折叠 */
const toggleMenuExpand = (value: boolean) => {
	expandedKeys.value = value ? collectAllIds(menuChildrenMap) : [];
};
const toggleDeptExpand = (value: boolean) => {
	deptExpandedKeys.value = value ? collectAllIds(deptChildrenMap) : [];
};

/** 全选/全不选（跳过停用节点） */
const toggleMenuAll = (value: boolean) => {
	if (!value) {
		tickedMenuKeys.value = [];
		return;
	}
	tickedMenuKeys.value = collectAllIds(menuChildrenMap).filter(id => !menuIndex.get(id)?.disabled);
};

const toggleDeptAll = (value: boolean) => {
	tickedDeptKeys.value = value ? collectAllIds(deptChildrenMap) : [];
};

/** 父子联动切换：QTree 的 tick-strategy 变化后需要重设勾选，避免残留不一致状态 */
const onLinkageChange = () => {
	// tick-strategy 由 form 字段驱动，Vue 会在下一帧重新渲染；
	// 这里保留已勾选集合，仅做一次浅拷贝触发更新
	menuNodeAll.value = false;
	deptNodeAll.value = false;
};

const dataScopeSelectChange = (value: string) => {
	if (value !== '2') {
		tickedDeptKeys.value = [];
	}
};

const submitDataScope = async () => {
	if (!form.value.roleId) return;
	// 提交菜单权限（含半选父级）+ 数据权限
	form.value.menuIds = withHalfCheckedParents(tickedMenuKeys.value, menuChildrenMap);
	form.value.deptIds = form.value.dataScope === '2' ? tickedDeptKeys.value : [];
	await updateRolePermission(form.value);
	modal.msgSuccess('修改成功');
	openDataScope.value = false;
	await getList();
};

const cancelDataScope = () => {
	tickedMenuKeys.value = [];
	tickedDeptKeys.value = [];
	openDataScope.value = false;
	form.value = { ...initForm, menuIds: [], deptIds: [] };
};

onMounted(() => {
	getList();
});
</script>

<style scoped>
.perm-toolbar {
	display: flex;
	align-items: center;
	gap: 18px;
	padding: 2px 4px 8px;
	flex-wrap: wrap;
}

.perm-tree {
	height: 380px;
	border: 1px solid rgba(0, 0, 0, 0.07);
	border-radius: 8px;
}

.perm-panels {
	background: transparent;
}

.perm-node {
	display: inline-flex;
	align-items: center;
	min-width: 0;
	font-size: 13px;
}

.perm-node--disabled {
	color: #c10015;
}

.perm-node__blocked {
	color: #c10015;
}
</style>

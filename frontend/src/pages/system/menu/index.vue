<template>
	<crud-page>
		<template #search>
			<search-panel v-model:show="showSearch" v-model:form-ref="queryFormRef" :model="queryParams">
				<el-form-item label="菜单名称" prop="menuName">
					<el-input
						v-model="queryParams.menuName"
						placeholder="请输入菜单名称"
						clearable
						@keyup.enter="handleQuery"
					/>
				</el-form-item>
				<el-form-item label="状态" prop="status">
					<el-select v-model="queryParams.status" placeholder="菜单状态" clearable style="width: 160px">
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
				v-hasPermi="['system:menu:add']"
				color="primary"
				unelevated
				dense
				no-caps
				icon="add"
				label="新增"
				@click="handleAdd()"
			/>
			<q-btn
				v-hasPermi="['system:menu:remove']"
				color="negative"
				unelevated
				dense
				no-caps
				icon="delete_sweep"
				label="级联删除"
				@click="handleCascadeDelete"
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
				:data="menuList"
				:loading="loading"
				fill
				:row-config="{ keyField: 'menuId' }"
				:tree-config="{ childrenField: 'children', expandAll: isExpandAll }"
			>
				<vxe-column field="menuName" title="菜单名称" tree-node min-width="220">
					<template #default="scope">
						<span class="menu-name-cell">
							<svg-icon v-if="isMenuIconVisible(scope.row.icon)" :icon-class="scope.row.icon" />
							<span class="ellipsis">{{ scope.row.menuName }}</span>
						</span>
					</template>
				</vxe-column>
				<vxe-column title="类型" align="center" width="90">
					<template #default="scope">
						<q-badge :color="menuTypeMeta(scope.row).color" :label="menuTypeMeta(scope.row).label" />
					</template>
				</vxe-column>
				<vxe-column field="orderNum" title="排序" align="center" width="70" />
				<vxe-column field="perms" title="权限标识" min-width="160" show-overflow />
				<vxe-column field="component" title="组件路径" min-width="160" show-overflow />
				<vxe-column field="status" title="状态" align="center" width="90">
					<template #default="scope">
						<dict-tag :options="sys_normal_disable" :value="scope.row.status" />
					</template>
				</vxe-column>
				<vxe-column title="操作" align="center" width="150" fixed="right">
					<template #default="scope">
						<q-btn
							v-hasPermi="['system:menu:edit']"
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
							v-hasPermi="['system:menu:add']"
							flat
							dense
							round
							size="sm"
							icon="add"
							color="secondary"
							@click="handleAdd(scope.row)"
						>
							<q-tooltip>新增子菜单</q-tooltip>
						</q-btn>
						<q-btn
							v-hasPermi="['system:menu:remove']"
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

	<!-- 新增 / 修改菜单 -->
	<el-dialog v-model="dialog.visible" :title="dialog.title" width="760px" append-to-body destroy-on-close>
		<el-form ref="menuFormRef" :model="form" :rules="rules" label-width="104px">
			<el-row :gutter="12">
				<el-col :span="24">
					<el-form-item label="上级菜单">
						<el-tree-select
							v-model="form.parentId"
							:data="menuOptions"
							:props="{ value: 'menuId', label: 'menuName', children: 'children' } as any"
							value-key="menuId"
							placeholder="选择上级菜单"
							check-strictly
							style="width: 100%"
						/>
					</el-form-item>
				</el-col>
				<el-col :span="24">
					<el-form-item label="菜单类型" prop="menuType">
						<el-radio-group v-model="form.menuType">
							<el-radio value="M">目录</el-radio>
							<el-radio value="C">菜单</el-radio>
							<el-radio value="F">按钮</el-radio>
						</el-radio-group>
					</el-form-item>
				</el-col>
				<el-col v-if="form.menuType !== 'F'" :span="24">
					<el-form-item label="菜单图标" prop="icon">
						<icon-select v-model="form.icon" />
					</el-form-item>
				</el-col>
				<el-col :span="12">
					<el-form-item label="菜单名称" prop="menuName">
						<el-input v-model="form.menuName" placeholder="请输入菜单名称" />
					</el-form-item>
				</el-col>
				<el-col :span="12">
					<el-form-item label="显示排序" prop="orderNum">
						<el-input-number v-model="form.orderNum" controls-position="right" :min="0" />
					</el-form-item>
				</el-col>
				<el-col v-if="form.menuType !== 'F'" :span="12">
					<el-form-item label="是否外链">
						<el-radio-group v-model="form.isFrame">
							<el-radio v-for="dict in sys_yes_no" :key="dict.value" :value="dict.value">
								{{ dict.label }}
							</el-radio>
						</el-radio-group>
					</el-form-item>
				</el-col>
				<el-col v-if="form.menuType !== 'F'" :span="12">
					<el-form-item label="路由地址" prop="path">
						<el-input v-model="form.path" placeholder="请输入路由地址" />
					</el-form-item>
				</el-col>
				<el-col v-if="form.menuType === 'C'" :span="12">
					<el-form-item label="组件路径" prop="component">
						<el-input v-model="form.component" placeholder="请输入组件路径" />
					</el-form-item>
				</el-col>
				<el-col v-if="form.menuType !== 'M'" :span="12">
					<el-form-item label="权限字符">
						<el-input v-model="form.perms" placeholder="请输入权限标识" maxlength="100" />
					</el-form-item>
				</el-col>
				<el-col v-if="form.menuType === 'C'" :span="12">
					<el-form-item label="路由参数">
						<el-input v-model="form.queryParam" placeholder="请输入路由参数" maxlength="255" />
					</el-form-item>
				</el-col>
				<el-col v-if="form.menuType === 'C'" :span="12">
					<el-form-item label="是否缓存">
						<el-radio-group v-model="form.isCache">
							<el-radio value="Y">缓存</el-radio>
							<el-radio value="N">不缓存</el-radio>
						</el-radio-group>
					</el-form-item>
				</el-col>
				<el-col v-if="form.menuType !== 'F'" :span="12">
					<el-form-item label="显示状态">
						<el-radio-group v-model="form.visible">
							<el-radio v-for="dict in sys_show_hide" :key="dict.value" :value="dict.value">
								{{ dict.label }}
							</el-radio>
						</el-radio-group>
					</el-form-item>
				</el-col>
				<el-col :span="12">
					<el-form-item label="菜单状态">
						<el-radio-group v-model="form.status">
							<el-radio v-for="dict in sys_normal_disable" :key="dict.value" :value="dict.value">
								{{ dict.label }}
							</el-radio>
						</el-radio-group>
					</el-form-item>
				</el-col>
				<el-col v-if="form.visible !== '0'" :span="12">
					<el-form-item label="激活路由">
						<el-input v-model="form.activeMenu" placeholder="请输入激活路径" />
					</el-form-item>
				</el-col>
				<el-col :span="12">
					<el-form-item label="备注" prop="remark">
						<el-input v-model="form.remark" placeholder="请输入备注" maxlength="500" />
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

	<!-- 级联删除 -->
	<el-dialog v-model="deleteDialog.visible" :title="deleteDialog.title" width="620px" append-to-body destroy-on-close>
		<div class="text-caption text-grey-7 q-mb-sm">
			勾选要删除的菜单。勾选目录会自动连带其全部子菜单一起删除。
		</div>
		<q-scroll-area class="cascade-tree">
			<q-tree
				ref="menuTreeRef"
				:nodes="menuTreeNodes"
				node-key="__key"
				label-key="label"
				children-key="children"
				tick-strategy="strict"
				default-expand-all
				v-model:ticked="tickedKeys"
				class="q-pa-sm"
			/>
		</q-scroll-area>
		<template #footer>
			<div class="dialog-footer">
				<el-button type="primary" :loading="deleteLoading" @click="submitDeleteForm">确 定</el-button>
				<el-button @click="cancelCascade">取 消</el-button>
			</div>
		</template>
	</el-dialog>
</template>

<script setup lang="ts" name="Menu">
import { onMounted, reactive, ref, toRefs } from 'vue';
import { addMenu, cascadeDelMenu, delMenu, getMenu, listMenu, updateMenu } from '@/api/system/menu';
import type { MenuForm, MenuQuery, MenuVO } from '@/api/system/menu/types';
import IconSelect from '@/components/IconSelect/index.vue';
import { MenuTypeEnum } from '@/enums/MenuTypeEnum';
import { useLoading } from '@/hooks/async/useLoading';
import { useDialogState } from '@/hooks/dialog/useDialogState';
import { useSearchReset } from '@/hooks/form/useSearchReset';
import { useSearchToggle } from '@/hooks/form/useSearchToggle';
import modal from '@/plugins/modal';
import { useDict } from '@/utils/dict';
import { handleTree } from '@/utils/ruoyi';

interface MenuOptionsType {
	menuId: number | string;
	menuName: string;
	children?: MenuOptionsType[];
}

const { sys_show_hide, sys_normal_disable, sys_yes_no } = toRefs<any>(
	useDict('sys_show_hide', 'sys_normal_disable', 'sys_yes_no')
);

const menuList = ref<MenuVO[]>([]);
const menuOptions = ref<MenuOptionsType[]>([]);
const { loading, withLoading } = useLoading(true);
const { showSearch } = useSearchToggle();

const queryFormRef = ref<ElFormInstance>();
const menuFormRef = ref<ElFormInstance>();
const menuTreeRef = ref();
const tableRef = ref();

/** 树表展开状态 */
const isExpandAll = ref(false);
const handleToggleExpandAll = () => {
	isExpandAll.value = !isExpandAll.value;
	tableRef.value?.tableRef?.setAllTreeExpand(isExpandAll.value);
};

const initFormData: MenuForm = {
	path: '',
	menuId: undefined,
	parentId: 0,
	menuName: '',
	icon: '',
	menuType: MenuTypeEnum.M,
	orderNum: 1,
	isFrame: 'N',
	isCache: 'Y',
	visible: '0',
	status: '0',
	activeMenu: '',
	remark: ''
};

const data = reactive<PageData<MenuForm, MenuQuery>>({
	form: { ...initFormData },
	queryParams: {
		menuName: undefined,
		status: undefined
	},
	rules: {
		menuName: [{ required: true, message: '菜单名称不能为空', trigger: 'blur' }],
		orderNum: [{ required: true, message: '菜单顺序不能为空', trigger: 'blur' }],
		path: [{ required: true, message: '路由地址不能为空', trigger: 'blur' }]
	}
});

const { queryParams, form, rules } = toRefs<PageData<MenuForm, MenuQuery>>(data);
const { dialog, openDialog, closeDialog, setTitle } = useDialogState();
const {
	dialog: deleteDialog,
	openDialog: openDeleteDialog,
	closeDialog: closeDeleteDialog
} = useDialogState('级联删除菜单');

const isMenuIconVisible = (icon?: string) => {
	const normalized = icon?.trim();
	return !!normalized && normalized !== '#';
};

/** 菜单类型徽标（原 el-tag type → Quasar color） */
const menuTypeMeta = (menu: Partial<MenuVO>) => {
	if (menu.menuType === MenuTypeEnum.F) {
		return { label: '按钮', color: 'orange' };
	}
	if (menu.isFrame === 'Y') {
		return { label: '外链', color: 'negative' };
	}
	if (menu.menuType === MenuTypeEnum.M) {
		return { label: '目录', color: 'primary' };
	}
	return { label: '菜单', color: 'positive' };
};

/**
 * 查询菜单列表
 *
 * 后端一次返回全量菜单（扁平结构），原实现为了 el-table 的懒加载绕了一大圈
 * （menuChildrenListMap / menuExpandMap / updateKeyChildren 共约 90 行），
 * 这里直接用 handleTree 本地建树交给 vxe 的 tree-config，行为一致且更可靠。
 */
const getList = async () => {
	await withLoading(async () => {
		const res = await listMenu(queryParams.value);
		menuList.value = handleTree<MenuVO>(res.data ?? [], 'menuId');
	});
};

/** 菜单下拉树：顶层补一个「主类目」虚拟节点 */
const getTreeselect = async () => {
	const response = await listMenu();
	const root: MenuOptionsType = { menuId: 0, menuName: '主类目', children: [] };
	root.children = handleTree<MenuOptionsType>(response.data, 'menuId');
	menuOptions.value = [root];
};

const cancel = () => {
	reset();
	closeDialog();
};

const reset = () => {
	form.value = { ...initFormData };
	menuFormRef.value?.resetFields();
};

const handleQuery = () => {
	getList();
};

const { resetQuery } = useSearchReset({
	queryFormRef,
	queryParams,
	afterReset: () => handleQuery()
});

const handleAdd = async (row?: Partial<MenuVO>) => {
	reset();
	await getTreeselect();
	form.value.parentId = row?.menuId ? row.menuId : 0;
	setTitle('添加菜单');
	openDialog();
};

const handleUpdate = async (row: Partial<MenuVO>) => {
	reset();
	await getTreeselect();
	if (row.menuId) {
		const { data } = await getMenu(row.menuId);
		form.value = data;
	}
	setTitle('修改菜单');
	openDialog();
};

const submitForm = () => {
	menuFormRef.value?.validate(async (valid: boolean) => {
		if (!valid) return;
		form.value.menuId ? await updateMenu(form.value) : await addMenu(form.value);
		modal.msgSuccess('操作成功');
		closeDialog();
		await getList();
	});
};

const handleDelete = async (row: Partial<MenuVO>) => {
	try {
		await modal.confirm('是否确认删除名称为"' + row.menuName + '"的数据项?');
	} catch {
		return;
	}
	await delMenu(row.menuId);
	await getList();
	modal.msgSuccess('删除成功');
};

/* ---------------- 级联删除 ---------------- */

const deleteLoading = ref(false);
const tickedKeys = ref<string[]>([]);
const menuTreeNodes = ref<any[]>([]);

/** QTree 需要稳定 key，转换后端菜单树为 QTree 节点结构（主类目为虚拟根，禁止勾选） */
const toTreeNodes = (nodes: MenuOptionsType[]): any[] => {
	return (nodes ?? []).map(node => ({
		__key: String(node.menuId),
		label: node.menuName,
		// q-tree 用 noTick 控制单节点是否显示勾选框
		noTick: String(node.menuId) === '0',
		children: node.children?.length ? toTreeNodes(node.children) : undefined
	}));
};

const menuNodeIndex = new Map<string, any>();

/** 在 QTree 节点树里索引 key → 节点，供子孙收集用 */
const indexTreeNodes = (nodes: any[]) => {
	nodes.forEach(node => {
		menuNodeIndex.set(node.__key, node);
		if (node.children?.length) indexTreeNodes(node.children);
	});
};

/** 收集勾选节点自身及全部子孙的 menuId */
const collectWithDescendants = (keys: string[]) => {
	const result = new Set<string>();
	const walk = (node: any) => {
		if (!node || node.__key === '0') return;
		result.add(node.__key);
		node.children?.forEach(walk);
	};
	keys.forEach(key => walk(menuNodeIndex.get(key)));
	return Array.from(result);
};

const handleCascadeDelete = async () => {
	tickedKeys.value = [];
	await getTreeselect();
	menuTreeNodes.value = toTreeNodes(menuOptions.value);
	menuNodeIndex.clear();
	indexTreeNodes(menuTreeNodes.value);
	openDeleteDialog();
};

const cancelCascade = () => {
	tickedKeys.value = [];
	closeDeleteDialog();
};

const submitDeleteForm = async () => {
	if (tickedKeys.value.length === 0) {
		modal.msgWarning('请选择要删除的菜单');
		return;
	}
	// 后端 cascadeDelMenu 只要其中任一菜单仍有子菜单就会拒绝（"存在子菜单,不允许删除"），
	// 因此这里必须把勾选节点的所有子孙一并提交，真正实现“勾一个目录删整棵子树”。
	const menuIds = collectWithDescendants(tickedKeys.value);
	if (menuIds.length === 0) {
		modal.msgWarning('请选择要删除的菜单');
		return;
	}
	deleteLoading.value = true;
	try {
		await cascadeDelMenu(menuIds);
		await getList();
		modal.msgSuccess('删除成功');
		closeDeleteDialog();
	} finally {
		deleteLoading.value = false;
	}
};

onMounted(() => {
	getList();
});
</script>

<style scoped>
.menu-name-cell {
	display: inline-flex;
	align-items: center;
	gap: 8px;
	min-width: 0;
}

.cascade-tree {
	height: 320px;
	border: 1px solid rgba(0, 0, 0, 0.07);
	border-radius: 8px;
}
</style>

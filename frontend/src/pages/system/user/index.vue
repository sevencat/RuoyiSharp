<template>
	<div class="user-page">
		<!-- 部门树 -->
		<tree-panel
			ref="treePanelRef"
			v-model:collapsed="treeCollapsed"
			title="部门结构"
			placeholder="请输入部门名称"
			:data="deptOptions"
			:node-key="'id'"
			@node-click="handleNodeClick"
		/>

		<div class="user-main">
			<!-- 查询条件 -->
			<q-card v-show="showSearch" flat bordered class="user-card user-card--search">
				<div class="user-card__head" @click="showSearch = !showSearch">
					<span class="user-card__title">筛选条件</span>
					<q-icon name="expand_less" size="18px" class="user-card__caret" />
				</div>
				<el-form ref="queryFormRef" :model="queryParams" :inline="true" class="query-form">
					<el-form-item label="用户名称" prop="userName">
						<el-input
							v-model="queryParams.userName"
							placeholder="请输入用户名称"
							clearable
							@keyup.enter="handleQuery"
						/>
					</el-form-item>
					<el-form-item label="手机号码" prop="phoneNumber">
						<el-input
							v-model="queryParams.phoneNumber"
							placeholder="请输入手机号码"
							clearable
							@keyup.enter="handleQuery"
						/>
					</el-form-item>
					<el-form-item label="状态" prop="status">
						<el-select v-model="queryParams.status" placeholder="用户状态" clearable style="width: 180px">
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
						<q-btn color="primary" unelevated no-caps label="搜索" icon="search" @click="handleQuery" />
						<q-btn flat no-caps label="重置" icon="refresh" class="q-ml-sm" @click="resetQuery" />
					</el-form-item>
				</el-form>
			</q-card>

			<!-- 列表 -->
			<q-card flat bordered class="user-card user-card--table">
				<div class="user-toolbar">
					<div class="user-toolbar__actions">
						<q-btn
							v-hasPermi="['system:user:add']"
							color="primary"
							unelevated
							dense
							no-caps
							icon="add"
							label="新增"
							@click="handleAdd()"
						/>
						<q-btn
							v-hasPermi="['system:user:edit']"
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
							v-hasPermi="['system:user:remove']"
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
							v-hasPermi="['system:user:edit']"
							color="warning"
							unelevated
							dense
							no-caps
							icon="lock_open"
							label="解锁"
							:disable="single"
							@click="handleUnlock()"
						/>

						<q-btn color="grey-7" outline dense no-caps label="更多" icon-right="arrow_drop_down">
							<q-menu>
								<q-list style="min-width: 160px">
									<q-item clickable v-close-popup @click="importTemplate">
										<q-item-section avatar><q-icon name="description" /></q-item-section>
										<q-item-section>下载模板</q-item-section>
									</q-item>
									<q-item
										v-if="checkPermi(['system:user:import'])"
										clickable
										v-close-popup
										@click="handleImport"
									>
										<q-item-section avatar><q-icon name="upload" /></q-item-section>
										<q-item-section>导入数据</q-item-section>
									</q-item>
									<q-item
										v-if="checkPermi(['system:user:export'])"
										clickable
										v-close-popup
										@click="handleExport"
									>
										<q-item-section avatar><q-icon name="download" /></q-item-section>
										<q-item-section>导出数据</q-item-section>
									</q-item>
								</q-list>
							</q-menu>
						</q-btn>
					</div>

					<right-toolbar
						v-model:show-search="showSearch"
						:columns="columns"
						:search="false"
						storage-key="sys_user_column_visible"
						@query-table="getList"
					/>
				</div>

				<data-table
					:data="userList ?? []"
					:loading="loading"
					fill
					:row-config="{ keyField: 'userId' }"
					:checkbox-config="{ reserve: true, highlight: true }"
					@checkbox-change="onCheckboxChange"
					@checkbox-all="onCheckboxChange"
				>
					<vxe-column type="checkbox" width="48" align="center" />
					<vxe-column
						v-if="columns[0].visible"
						field="userId"
						title="用户编号"
						align="center"
						width="150"
					/>
					<vxe-column
						v-if="columns[1].visible"
						field="userName"
						title="用户名称"
						align="center"
						min-width="110"
					>
						<template #default="scope">
							<a class="link-text" @click="handleViewDetail(scope.row)">{{ scope.row.userName }}</a>
						</template>
					</vxe-column>
					<vxe-column v-if="columns[2].visible" field="nickName" title="用户昵称" align="center" min-width="110" />
					<vxe-column v-if="columns[3].visible" field="deptName" title="部门" align="center" min-width="110" />
					<vxe-column
						v-if="columns[4].visible"
						field="phoneNumber"
						title="手机号码"
						align="center"
						width="130"
					/>
					<vxe-column v-if="columns[5].visible" field="status" title="状态" align="center" width="90">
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
					<vxe-column v-if="columns[6].visible" field="createTime" title="创建时间" align="center" width="170" />
					<vxe-column title="操作" align="center" width="200" fixed="right">
						<template #default="scope">
							<template v-if="!isAdminRow(scope.row)">
								<q-btn
									v-hasPermi="['system:user:edit']"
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
									v-hasPermi="['system:user:remove']"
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
								<q-btn
									v-hasPermi="['system:user:resetPwd']"
									flat
									dense
									round
									size="sm"
									icon="key"
									color="orange"
									@click="handleResetPwd(scope.row)"
								>
									<q-tooltip>重置密码</q-tooltip>
								</q-btn>
								<q-btn
									v-hasPermi="['system:user:edit']"
									flat
									dense
									round
									size="sm"
									icon="check_circle"
									color="teal"
									@click="handleAuthRole(scope.row)"
								>
									<q-tooltip>分配角色</q-tooltip>
								</q-btn>
							</template>
							<span v-else class="text-grey-5 text-caption">内置账号</span>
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
			</q-card>
		</div>

		<!-- 新增 / 修改用户 -->
		<el-dialog v-model="dialog.visible" :title="dialog.title" width="640px" append-to-body @close="closeDialog">
			<el-form ref="userFormRef" :model="form" :rules="rules" label-width="82px">
				<el-row :gutter="12">
					<el-col :span="12">
						<el-form-item label="用户昵称" prop="nickName">
							<el-input v-model="form.nickName" placeholder="请输入用户昵称" maxlength="30" />
						</el-form-item>
					</el-col>
					<el-col v-if="form.userId == null || form.userId != userStore.userId" :span="12">
						<el-form-item label="归属部门" prop="deptId">
							<el-tree-select
								v-model="form.deptId"
								:data="enabledDeptOptions"
								:props="{ value: 'id', label: 'label', children: 'children' } as any"
								value-key="id"
								placeholder="请选择归属部门"
								check-strictly
								style="width: 100%"
								@change="handleDeptChange"
							/>
						</el-form-item>
					</el-col>
				</el-row>
				<el-row :gutter="12">
					<el-col :span="12">
						<el-form-item label="手机号码" prop="phoneNumber">
							<el-input v-model="form.phoneNumber" placeholder="请输入手机号码" maxlength="11" />
						</el-form-item>
					</el-col>
					<el-col :span="12">
						<el-form-item label="邮箱" prop="email">
							<el-input v-model="form.email" placeholder="请输入邮箱" maxlength="50" />
						</el-form-item>
					</el-col>
				</el-row>
				<el-row v-if="form.userId == undefined" :gutter="12">
					<el-col :span="12">
						<el-form-item label="用户名称" prop="userName">
							<el-input v-model="form.userName" placeholder="请输入用户名称" maxlength="30" />
						</el-form-item>
					</el-col>
					<el-col :span="12">
						<el-form-item label="用户密码" prop="password">
							<el-input
								v-model="form.password"
								placeholder="请输入用户密码"
								type="password"
								maxlength="20"
								show-password
							/>
						</el-form-item>
					</el-col>
				</el-row>
				<el-row :gutter="12">
					<el-col :span="12">
						<el-form-item label="用户性别">
							<el-select v-model="form.gender" placeholder="请选择" style="width: 100%">
								<el-option v-for="dict in sys_user_gender" :key="dict.value" :label="dict.label" :value="dict.value" />
							</el-select>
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
				</el-row>
				<el-row :gutter="12">
					<el-col v-if="form.userId == null || form.userId != userStore.userId" :span="12">
						<el-form-item label="岗位">
							<el-select v-model="form.postIds" multiple placeholder="请选择" style="width: 100%">
								<el-option
									v-for="item in postOptions"
									:key="item.postId"
									:label="item.postName"
									:value="item.postId"
									:disabled="item.status == '1'"
								/>
							</el-select>
						</el-form-item>
					</el-col>
					<el-col v-if="form.userId == null || form.userId != userStore.userId" :span="12">
						<el-form-item label="角色" prop="roleIds">
							<el-select v-model="form.roleIds" filterable multiple placeholder="请选择" style="width: 100%">
								<el-option
									v-for="item in roleOptions"
									:key="item.roleId"
									:label="item.roleName"
									:value="item.roleId"
									:disabled="item.status == '1'"
								/>
							</el-select>
						</el-form-item>
					</el-col>
				</el-row>
				<el-form-item label="备注">
					<el-input v-model="form.remark" type="textarea" placeholder="请输入内容" />
				</el-form-item>
			</el-form>

			<template #footer>
				<div class="dialog-footer">
					<el-button type="primary" @click="submitForm">确 定</el-button>
					<el-button @click="cancel()">取 消</el-button>
				</div>
			</template>
		</el-dialog>

		<!-- 导入 -->
		<el-dialog v-model="upload.open" :title="upload.title" width="420px" append-to-body>
			<el-upload
				ref="uploadRef"
				:limit="1"
				accept=".xlsx, .xls"
				:headers="upload.headers"
				:action="upload.url + '?updateSupport=' + upload.updateSupport"
				:disabled="upload.isUploading"
				:on-progress="handleFileUploadProgress"
				:on-success="handleFileSuccess"
				:auto-upload="false"
				drag
			>
				<el-icon class="el-icon--upload"><upload-filled /></el-icon>
				<div class="el-upload__text">将文件拖到此处，或<em>点击上传</em></div>
				<template #tip>
					<div class="text-center">
						<el-checkbox v-model="upload.updateSupport" />
						是否更新已经存在的用户数据
						<div class="q-mt-xs">仅允许导入 xls、xlsx 格式文件。</div>
						<a class="link-text" @click="importTemplate">下载模板</a>
					</div>
				</template>
			</el-upload>
			<template #footer>
				<div class="dialog-footer">
					<el-button type="primary" @click="submitFileForm">确 定</el-button>
					<el-button @click="upload.open = false">取 消</el-button>
				</div>
			</template>
		</el-dialog>

		<user-view-drawer ref="userViewRef" />
	</div>
</template>

<script setup lang="ts" name="User">
import { to } from 'await-to-js';
import { computed, onMounted, reactive, ref, toRefs } from 'vue';
import { useRouter } from 'vue-router';
import type { UploadFile } from 'element-plus';
import { getConfigKey } from '@/api/system/config';
import type { DeptTreeVO, DeptVO } from '@/api/system/dept/types';
import { optionselect } from '@/api/system/post';
import type { PostVO } from '@/api/system/post/types';
import type { RoleVO } from '@/api/system/role/types';
import api from '@/api/system/user';
import type { UserForm, UserQuery, UserVO } from '@/api/system/user/types';
import { useDialogState } from '@/hooks/dialog/useDialogState';
import { useDateRangeQuery } from '@/hooks/form/useDateRangeQuery';
import { useSearchReset } from '@/hooks/form/useSearchReset';
import { useSearchToggle } from '@/hooks/form/useSearchToggle';
import { useTableSelection } from '@/hooks/table/useTableSelection';
import { useTreeCollapsed } from '@/hooks/tree/useTreeCollapsed';
import modal from '@/plugins/modal';
import { useUserStore } from '@/store/modules/user';
import { useDict } from '@/utils/dict';
import { checkPermi } from '@/utils/permission';
import { download as requestDownload, globalHeaders } from '@/utils/request';
import UserViewDrawer from './view.vue';

const router = useRouter();
const userStore = useUserStore();
const { sys_normal_disable, sys_user_gender } = toRefs<any>(useDict('sys_normal_disable', 'sys_user_gender'));

const userList = ref<UserVO[]>([]);
const loading = ref(true);
const { showSearch } = useSearchToggle();
const total = ref(0);
const { dateRange, applyDateRange, resetDateRange } = useDateRangeQuery();
const { treeCollapsed } = useTreeCollapsed();
const deptOptions = ref<DeptTreeVO[]>([]);
const enabledDeptOptions = ref<DeptTreeVO[]>([]);
const initPassword = ref<string>('');
const postOptions = ref<PostVO[]>([]);
const roleOptions = ref<RoleVO[]>([]);

const upload = reactive<ImportOption>({
	open: false,
	title: '',
	isUploading: false,
	updateSupport: 0,
	headers: globalHeaders(),
	url: import.meta.env.VITE_APP_BASE_API + '/system/user/importData'
});

const columns = ref<FieldOption[]>([
	{ key: 0, label: '用户编号', visible: false, children: [] },
	{ key: 1, label: '用户名称', visible: true, children: [] },
	{ key: 2, label: '用户昵称', visible: true, children: [] },
	{ key: 3, label: '部门', visible: true, children: [] },
	{ key: 4, label: '手机号码', visible: true, children: [] },
	{ key: 5, label: '状态', visible: true, children: [] },
	{ key: 6, label: '创建时间', visible: true, children: [] }
]);

const treePanelRef = ref();
const queryFormRef = ref<ElFormInstance>();
const userFormRef = ref<ElFormInstance>();
const uploadRef = ref<ElUploadInstance>();
const userViewRef = ref<InstanceType<typeof UserViewDrawer>>();

const initFormData: UserForm = {
	userId: undefined,
	deptId: undefined,
	userName: '',
	nickName: undefined,
	password: '',
	phoneNumber: undefined,
	email: undefined,
	gender: undefined,
	status: '0',
	remark: '',
	postIds: [],
	roleIds: []
};

const initData: PageData<UserForm, UserQuery> = {
	form: { ...initFormData },
	queryParams: {
		pageNum: 1,
		pageSize: 10,
		userName: '',
		phoneNumber: '',
		status: '',
		deptId: '',
		roleId: ''
	},
	rules: {
		userName: [
			{ required: true, message: '用户名称不能为空', trigger: 'blur' },
			{ min: 2, max: 20, message: '用户名称长度必须介于 2 和 20 之间', trigger: 'blur' }
		],
		nickName: [{ required: true, message: '用户昵称不能为空', trigger: 'blur' }],
		password: [
			{ required: true, message: '用户密码不能为空', trigger: 'blur' },
			{ min: 5, max: 20, message: '用户密码长度必须介于 5 和 20 之间', trigger: 'blur' },
			{ pattern: /^[^<>"'|\\]+$/, message: '不能包含非法字符：< > " \' \\ |', trigger: 'blur' }
		],
		email: [{ type: 'email', message: '请输入正确的邮箱地址', trigger: ['blur', 'change'] }],
		phoneNumber: [{ pattern: /^1[3456789][0-9]\d{8}$/, message: '请输入正确的手机号码', trigger: 'blur' }],
		roleIds: [{ required: true, message: '用户角色不能为空', trigger: 'blur' }]
	}
};

const data = reactive<PageData<UserForm, UserQuery>>(initData);
const { queryParams, form, rules } = toRefs<PageData<UserForm, UserQuery>>(data);

const { ids, single, multiple, handleSelectionChange } = useTableSelection<UserVO>(item => item.userId);
const {
	dialog,
	openDialog: openUserDialog,
	closeDialog: closeUserDialog,
	setTitle: setDialogTitle
} = useDialogState();

/** 内置管理员账号（不允许编辑/删除） */
const ADMIN_USER_ID = '1761100000000000001';
const isAdminRow = (row: Partial<UserVO>) => String(row.userId) === ADMIN_USER_ID;

/** vxe 多选事件：与 el-table 的 selection 数组保持一致的下游语义 */
const onCheckboxChange = ({ records }: { records: UserVO[] }) => {
	handleSelectionChange(records ?? []);
};

/** 查询用户列表 */
const getList = async () => {
	loading.value = true;
	try {
		const res = await api.listUser(applyDateRange(queryParams.value));
		userList.value = res.data?.rows ?? [];
		total.value = res.data?.total ?? 0;
	} finally {
		loading.value = false;
	}
};

/** 查询部门下拉树结构 */
const getDeptTree = async () => {
	const res = await api.deptTreeSelect();
	deptOptions.value = res.data;
	enabledDeptOptions.value = filterDisabledDept(res.data);
};

/** 过滤禁用的部门 */
const filterDisabledDept = (deptList: DeptTreeVO[]): DeptTreeVO[] => {
	return deptList.reduce<DeptTreeVO[]>((result, dept) => {
		if (dept.disabled) {
			return result;
		}
		result.push({
			...dept,
			children: dept.children?.length ? filterDisabledDept(dept.children) : []
		});
		return result;
	}, []);
};

/** 节点单击事件 */
const handleNodeClick = (nodeData: DeptVO) => {
	queryParams.value.deptId = nodeData.id;
	handleQuery();
};

/** 搜索 */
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
		queryParams.value.deptId = undefined;
		treePanelRef.value?.setCurrentKey(null);
	},
	afterReset: () => {
		handleQuery();
	}
});

/** 删除 */
const handleDelete = async (row?: Partial<UserVO>) => {
	const userIds = row?.userId || ids.value;
	try {
		await modal.confirm('是否确认删除用户编号为"' + userIds + '"的数据项？');
	} catch {
		return;
	}
	await api.delUser(userIds);
	await getList();
	modal.msgSuccess('删除成功');
};

/** 解锁 */
const handleUnlock = async () => {
	const userId = ids.value[0];
	try {
		await modal.confirm('是否确认解锁用户编号为"' + userId + '"的数据项?');
	} catch {
		return;
	}
	await api.unlockUser(userId);
	modal.msgSuccess('用户编号"' + userId + '"解锁成功');
};

/** 状态切换 */
const handleStatusChange = async (row: Partial<UserVO>) => {
	const text = row.status === '0' ? '启用' : '停用';
	try {
		await modal.confirm('确认要"' + text + '""' + row.userName + '"用户吗?');
		await api.changeUserStatus(row.userId, row.status);
		modal.msgSuccess(text + '成功');
	} catch {
		// 取消或失败：回滚开关状态
		row.status = row.status === '0' ? '1' : '0';
	}
};

/** 跳转角色分配 */
const handleAuthRole = (row: Partial<UserVO>) => {
	router.push('/system/user-auth/role/' + row.userId);
};

/** 重置密码 */
const handleResetPwd = async (row: Partial<UserVO>) => {
	let res: { value: string };
	try {
		res = await modal.prompt('请输入"' + row.userName + '"的新密码');
	} catch {
		return;
	}
	const value = res?.value ?? '';
	if (!/^.{5,20}$/.test(value)) {
		modal.msgError('用户密码长度必须介于 5 和 20 之间');
		return;
	}
	if (/<|>|"|'|\||\\/.test(value)) {
		modal.msgError('不能包含非法字符：< > " \' \\ |');
		return;
	}
	await api.resetUserPwd(row.userId, value);
	modal.msgSuccess('修改成功，新密码是：' + value);
};

/** 详情 */
const handleViewDetail = (row: Partial<UserVO>) => {
	userViewRef.value?.openDrawer(row.userId);
};

/** 导入 */
const handleImport = () => {
	upload.title = '用户导入';
	upload.open = true;
};

/** 导出 */
const handleExport = () => {
	requestDownload('system/user/export', { ...queryParams.value }, `user_${new Date().getTime()}.xlsx`);
};

/** 下载模板 */
const importTemplate = () => {
	requestDownload('system/user/importTemplate', {}, `user_template_${new Date().getTime()}.xlsx`);
};

const handleFileUploadProgress = () => {
	upload.isUploading = true;
};

const formatImportResultMessage = (message: unknown) => {
	return String(message ?? '')
		.replace(/<br\s*\/?>/gi, '\n')
		.replace(/&nbsp;/gi, ' ')
		.replace(/<[^>]+>/g, '');
};

/** 上传成功 */
const handleFileSuccess = (response: any, file: UploadFile) => {
	upload.open = false;
	upload.isUploading = false;
	uploadRef.value?.handleRemove(file);
	modal.alert(formatImportResultMessage(response.msg));
	getList();
};

const submitFileForm = () => {
	uploadRef.value?.submit();
};

/** 重置表单 */
const reset = () => {
	form.value = { ...initFormData };
	userFormRef.value?.resetFields();
	userFormRef.value?.clearValidate();
};

const cancel = () => {
	closeUserDialog();
	reset();
};

/** 新增 */
const handleAdd = async () => {
	reset();
	const { data } = await api.getUser();
	setDialogTitle('新增用户');
	openUserDialog();
	postOptions.value = data.posts;
	roleOptions.value = data.roles;
	form.value.password = initPassword.value.toString();
};

/** 修改 */
const handleUpdate = async (row?: Partial<UserForm>) => {
	reset();
	const userId = row?.userId || ids.value[0];
	const { data } = await api.getUser(userId);
	setDialogTitle('修改用户');
	openUserDialog();
	Object.assign(form.value, data.user);
	postOptions.value = data.posts;
	roleOptions.value = Array.from(
		new Map([...(data.roles ?? []), ...(data.user?.roles ?? [])].map(role => [role.roleId, role])).values()
	);
	form.value.postIds = data.postIds;
	form.value.roleIds = data.roleIds;
	form.value.password = '';
};

/** 提交 */
const submitForm = () => {
	userFormRef.value?.validate(async (valid: boolean) => {
		if (!valid) return;
		if (form.value.userId) {
			// 自己编辑自己时不允许改角色/部门/岗位
			if (form.value.userId == userStore.userId) {
				form.value.roleIds = null;
				form.value.deptId = null;
				form.value.postIds = null;
			}
			await api.updateUser(form.value);
		} else {
			await api.addUser(form.value);
		}
		modal.msgSuccess('操作成功');
		closeUserDialog();
		await getList();
	});
};

/** 关闭弹窗 */
const closeDialog = () => {
	closeUserDialog();
	reset();
};

/** 切换归属部门时重载岗位 */
async function handleDeptChange(value: number | string) {
	const response = await optionselect(value);
	postOptions.value = response.data;
	form.value.postIds = [];
}

onMounted(() => {
	getDeptTree();
	getList();
	getConfigKey('sys.user.initPassword').then(response => {
		initPassword.value = response.data;
	});
});
</script>

<style scoped>
.user-page {
	display: flex;
	gap: 12px;
	height: calc(100vh - 56px);
	padding: 12px;
	box-sizing: border-box;
	overflow: hidden;
}

.user-main {
	display: flex;
	flex-direction: column;
	gap: 12px;
	flex: 1;
	min-width: 0;
	min-height: 0;
}

.user-card {
	border-radius: 12px;
	background: #fff;
	box-shadow: 0 1px 2px rgba(15, 35, 60, 0.04);
}

.user-card--search {
	flex-shrink: 0;
	padding: 10px 16px 2px;
}

.user-card--table {
	display: flex;
	flex-direction: column;
	flex: 1;
	min-height: 0;
	padding: 12px 16px;
}

.user-card__head {
	display: flex;
	align-items: center;
	justify-content: space-between;
	padding: 4px 0 10px;
	cursor: pointer;
	user-select: none;
}

.user-card__title {
	font-size: 13px;
	font-weight: 600;
	color: #33445a;
}

.user-card__caret {
	color: #9aa7b4;
}

.query-form {
	display: flex;
	flex-wrap: wrap;
	gap: 0 8px;
}

.user-toolbar {
	display: flex;
	align-items: center;
	justify-content: space-between;
	gap: 8px;
	padding-bottom: 10px;
	flex-wrap: wrap;
	flex-shrink: 0;
}

.user-toolbar__actions {
	display: flex;
	align-items: center;
	gap: 8px;
	flex-wrap: wrap;
}

.link-text {
	color: var(--q-primary);
	cursor: pointer;
	text-decoration: none;
}

.link-text:hover {
	text-decoration: underline;
}

@media (max-width: 900px) {
	.user-page {
		flex-direction: column;
		height: auto;
		overflow: visible;
	}
}
</style>

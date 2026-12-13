<template>
	<crud-page>
		<template #search>
			<search-panel v-model:show="showSearch" v-model:form-ref="queryFormRef" :model="queryParams">
				<el-form-item label="公告标题" prop="noticeTitle">
					<el-input
						v-model="queryParams.noticeTitle"
						placeholder="请输入公告标题"
						clearable
						@keyup.enter="handleQuery"
					/>
				</el-form-item>
				<el-form-item label="操作人员" prop="createByName">
					<el-input
						v-model="queryParams.createByName"
						placeholder="请输入操作人员"
						clearable
						@keyup.enter="handleQuery"
					/>
				</el-form-item>
				<el-form-item label="类型" prop="noticeType">
					<el-select v-model="queryParams.noticeType" placeholder="公告类型" clearable style="width: 160px">
						<el-option v-for="dict in sys_notice_type" :key="dict.value" :label="dict.label" :value="dict.value" />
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
				v-hasPermi="['system:notice:add']"
				color="primary"
				unelevated
				dense
				no-caps
				icon="add"
				label="新增"
				@click="handleAdd"
			/>
			<q-btn
				v-hasPermi="['system:notice:edit']"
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
				v-hasPermi="['system:notice:remove']"
				color="negative"
				unelevated
				dense
				no-caps
				icon="delete"
				label="删除"
				:disable="multiple"
				@click="handleDelete()"
			/>
		</template>

		<template #toolbar-right>
			<right-toolbar v-model:show-search="showSearch" :search="false" @query-table="getList" />
		</template>

		<template #table>
			<data-table
				:data="noticeList"
				:loading="loading"
				fill
				:row-config="{ keyField: 'noticeId' }"
				:checkbox-config="{ reserve: true, highlight: true }"
				@checkbox-change="onCheckboxChange"
				@checkbox-all="onCheckboxChange"
			>
				<vxe-column type="checkbox" width="48" align="center" />
				<vxe-column field="noticeTitle" title="公告标题" min-width="240" show-overflow>
					<template #default="scope">
						<a class="link-text" @click="handleView(scope.row)">{{ scope.row.noticeTitle }}</a>
					</template>
				</vxe-column>
				<vxe-column title="公告类型" align="center" width="110">
					<template #default="scope">
						<dict-tag :options="sys_notice_type" :value="scope.row.noticeType" />
					</template>
				</vxe-column>
				<vxe-column title="状态" align="center" width="100">
					<template #default="scope">
						<dict-tag :options="sys_notice_status" :value="scope.row.status" />
					</template>
				</vxe-column>
				<vxe-column field="createByName" title="创建者" align="center" width="110" />
				<vxe-column title="创建时间" align="center" width="130">
					<template #default="scope">{{ parseTime(scope.row.createTime, '{y}-{m}-{d}') }}</template>
				</vxe-column>
				<vxe-column title="操作" align="center" width="140" fixed="right">
					<template #default="scope">
						<q-btn
							flat
							dense
							round
							size="sm"
							icon="visibility"
							color="grey-7"
							@click="handleView(scope.row)"
						>
							<q-tooltip>查看</q-tooltip>
						</q-btn>
						<q-btn
							v-hasPermi="['system:notice:edit']"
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
							v-hasPermi="['system:notice:remove']"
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
				v-model:page-size="queryParams.pageSize"
				:total="total"
				@pagination="getList"
			/>
		</template>
	</crud-page>

	<!-- 新增 / 修改公告 -->
	<el-dialog v-model="dialog.visible" :title="dialog.title" width="780px" append-to-body destroy-on-close>
		<el-form ref="noticeFormRef" :model="form" :rules="rules" label-width="82px">
			<el-row :gutter="12">
				<el-col :span="12">
					<el-form-item label="公告标题" prop="noticeTitle">
						<el-input v-model="form.noticeTitle" placeholder="请输入公告标题" />
					</el-form-item>
				</el-col>
				<el-col :span="12">
					<el-form-item label="公告类型" prop="noticeType">
						<el-select v-model="form.noticeType" placeholder="请选择" style="width: 100%">
							<el-option v-for="dict in sys_notice_type" :key="dict.value" :label="dict.label" :value="dict.value" />
						</el-select>
					</el-form-item>
				</el-col>
				<el-col :span="24">
					<el-form-item label="状态">
						<el-radio-group v-model="form.status">
							<el-radio v-for="dict in sys_notice_status" :key="dict.value" :value="dict.value">
								{{ dict.label }}
							</el-radio>
						</el-radio-group>
					</el-form-item>
				</el-col>
				<el-col :span="24">
					<el-form-item label="内容">
						<editor v-model="form.noticeContent" :min-height="192" />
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

	<!-- 公告详情 -->
	<el-dialog v-model="detailVisible" title="通知公告详情" width="760px" append-to-body>
		<div class="notice-detail">
			<div class="notice-detail__title">{{ detailForm.noticeTitle || '-' }}</div>
			<div class="notice-detail__meta">
				<dict-tag :options="sys_notice_type" :value="detailForm.noticeType" />
				<dict-tag :options="sys_notice_status" :value="detailForm.status" />
				<span class="text-caption text-grey-7">{{ detailForm.createTime }}</span>
			</div>
			<q-separator class="q-my-md" />
			<!-- 内容经 sanitize 处理后再渲染，避免富文本 XSS -->
			<div class="notice-detail__content" v-html="safeNoticeContent" />
		</div>
	</el-dialog>
</template>

<script setup lang="ts" name="Notice">
import { computed, onMounted, reactive, ref, toRefs } from 'vue';
import { addNotice, delNotice, getNotice, listNotice, updateNotice } from '@/api/system/notice';
import type { NoticeForm, NoticeQuery, NoticeVO } from '@/api/system/notice/types';
import Editor from '@/components/Editor/index.vue';
import { useLoading } from '@/hooks/async/useLoading';
import { useDialogState } from '@/hooks/dialog/useDialogState';
import { useSearchReset } from '@/hooks/form/useSearchReset';
import { useSearchToggle } from '@/hooks/form/useSearchToggle';
import { useTableSelection } from '@/hooks/table/useTableSelection';
import modal from '@/plugins/modal';
import { useDict } from '@/utils/dict';
import { resolveOssContent } from '@/utils/ossContent';
import { parseTime } from '@/utils/ruoyi';
import { sanitizeHtml } from '@/utils/sanitize';

const { sys_notice_status, sys_notice_type } = toRefs<any>(useDict('sys_notice_status', 'sys_notice_type'));

const noticeList = ref<NoticeVO[]>([]);
const { loading, withLoading } = useLoading(true);
const { showSearch } = useSearchToggle();
const { ids, single, multiple, handleSelectionChange } = useTableSelection<NoticeVO>(item => item.noticeId);
const total = ref(0);

const queryFormRef = ref<ElFormInstance>();
const noticeFormRef = ref<ElFormInstance>();
const { dialog, openDialog, closeDialog, setTitle } = useDialogState();

const detailVisible = ref(false);
const detailForm = ref<Partial<NoticeVO>>({});
const emptyNoticeContent = '<p style="color:#9aa7b4">暂无内容</p>';
const safeNoticeContent = computed(() => sanitizeHtml(detailForm.value.noticeContent || emptyNoticeContent));

const initFormData: NoticeForm = {
	noticeId: undefined,
	noticeTitle: '',
	noticeType: '',
	noticeContent: '',
	status: '0',
	remark: '',
	createByName: ''
};

const data = reactive<PageData<NoticeForm, NoticeQuery>>({
	form: { ...initFormData },
	queryParams: {
		pageNum: 1,
		pageSize: 10,
		noticeTitle: '',
		noticeType: '',
		status: '',
		createByName: ''
	},
	rules: {
		noticeTitle: [{ required: true, message: '公告标题不能为空', trigger: 'blur' }],
		noticeType: [{ required: true, message: '公告类型不能为空', trigger: 'change' }]
	}
});

const { queryParams, form, rules } = toRefs<PageData<NoticeForm, NoticeQuery>>(data);

const onCheckboxChange = ({ records }: { records: NoticeVO[] }) => {
	handleSelectionChange(records ?? []);
};

const getList = async () => {
	await withLoading(async () => {
		const res = await listNotice(queryParams.value);
		noticeList.value = res.data?.rows ?? [];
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
	afterReset: () => handleQuery()
});

const reset = () => {
	form.value = { ...initFormData };
	noticeFormRef.value?.resetFields();
	noticeFormRef.value?.clearValidate();
};

const cancel = () => {
	closeDialog();
	reset();
};

const handleAdd = () => {
	reset();
	setTitle('添加公告');
	openDialog();
};

const handleUpdate = async (row?: Partial<NoticeVO>) => {
	reset();
	const noticeId = row?.noticeId || ids.value[0];
	const res = await getNotice(noticeId);
	Object.assign(form.value, res.data);
	setTitle('修改公告');
	openDialog();
};

const submitForm = () => {
	noticeFormRef.value?.validate(async (valid: boolean) => {
		if (!valid) return;
		const payload = { ...form.value };
		// oss:// 标记统一解析为可访问 URL 后再提交
		payload.noticeContent = await resolveOssContent(payload.noticeContent || '');
		payload.noticeId ? await updateNotice(payload) : await addNotice(payload);
		modal.msgSuccess('操作成功');
		closeDialog();
		await getList();
	});
};

const handleDelete = async (row?: Partial<NoticeVO>) => {
	const noticeIds = row?.noticeId || ids.value;
	try {
		await modal.confirm('是否确认删除公告编号为"' + noticeIds + '"的数据项?');
	} catch {
		return;
	}
	await delNotice(noticeIds);
	await getList();
	modal.msgSuccess('删除成功');
};

const handleView = async (row: Partial<NoticeVO>) => {
	const res = await getNotice(row.noticeId);
	detailForm.value = res.data;
	detailVisible.value = true;
};

onMounted(() => {
	getList();
});
</script>

<style scoped>
.link-text {
	color: var(--q-primary);
	cursor: pointer;
}

.link-text:hover {
	text-decoration: underline;
}

.notice-detail__title {
	font-size: 18px;
	font-weight: 600;
	color: #1a2332;
	text-align: center;
}

.notice-detail__meta {
	display: flex;
	align-items: center;
	justify-content: center;
	gap: 8px;
	margin-top: 8px;
}

.notice-detail__content {
	max-height: 52vh;
	overflow: auto;
	font-size: 14px;
	line-height: 1.8;
	color: #33445a;
}

.notice-detail__content :deep(img) {
	max-width: 100%;
}
</style>

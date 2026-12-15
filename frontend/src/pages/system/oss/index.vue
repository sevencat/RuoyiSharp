<template>
	<crud-page>
		<template #search>
			<search-panel v-model:show="showSearch" v-model:form-ref="queryFormRef" :model="queryParams">
				<el-form-item label="文件名" prop="fileName">
					<el-input
						v-model="queryParams.fileName"
						placeholder="请输入文件名"
						clearable
						@keyup.enter="handleQuery"
					/>
				</el-form-item>
				<el-form-item label="原名" prop="originalName">
					<el-input
						v-model="queryParams.originalName"
						placeholder="请输入原名"
						clearable
						@keyup.enter="handleQuery"
					/>
				</el-form-item>
				<el-form-item label="文件后缀" prop="fileSuffix">
					<el-input
						v-model="queryParams.fileSuffix"
						placeholder="请输入文件后缀"
						clearable
						@keyup.enter="handleQuery"
					/>
				</el-form-item>
				<el-form-item label="创建时间">
					<el-date-picker
						v-model="dateRangeCreateTime"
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
				v-hasPermi="['system:oss:upload']"
				color="primary"
				unelevated
				dense
				no-caps
				icon="upload"
				label="上传文件"
				@click="openUpload(0)"
			/>
			<q-btn
				v-hasPermi="['system:oss:upload']"
				color="secondary"
				unelevated
				dense
				no-caps
				icon="image"
				label="上传图片"
				@click="openUpload(1)"
			/>
			<q-btn
				v-hasPermi="['system:oss:remove']"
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
				:data="ossList"
				:loading="loading"
				fill
				:row-config="{ keyField: 'ossId' }"
				:checkbox-config="{ reserve: true, highlight: true }"
				@checkbox-change="onCheckboxChange"
				@checkbox-all="onCheckboxChange"
			>
				<vxe-column type="checkbox" width="48" align="center" />
				<vxe-column field="fileName" title="文件名" min-width="180" show-overflow />
				<vxe-column field="originalName" title="原名" min-width="160" show-overflow />
				<vxe-column field="fileSuffix" title="文件后缀" align="center" width="100" />
				<vxe-column title="文件展示" min-width="180" show-overflow>
					<template #default="scope">
						<div v-if="previewListResource && isImage(scope.row.fileSuffix)" class="file-thumb">
							<img :src="scope.row.url" alt="preview" @click="previewUrl = scope.row.url" />
						</div>
						<a v-else class="link-text" :href="scope.row.url" target="_blank" rel="noopener">
							{{ scope.row.url }}
						</a>
					</template>
				</vxe-column>
				<vxe-column title="创建时间" align="center" width="130">
					<template #default="scope">{{ parseTime(scope.row.createTime, '{y}-{m}-{d}') }}</template>
				</vxe-column>
				<vxe-column field="createByName" title="上传人" align="center" width="110" />
				<vxe-column field="service" title="服务商" align="center" width="110" />
				<vxe-column title="操作" align="center" width="100" fixed="right">
					<template #default="scope">
						<q-btn
							v-hasPermi="['system:oss:download']"
							flat
							dense
							round
							size="sm"
							icon="download"
							color="primary"
							@click="handleDownload(scope.row)"
						>
							<q-tooltip>下载</q-tooltip>
						</q-btn>
						<q-btn
							v-hasPermi="['system:oss:remove']"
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

	<!-- 上传对话框 -->
	<el-dialog v-model="dialog.visible" :title="dialog.title" width="520px" append-to-body>
		<q-uploader
			ref="uploaderRef"
			:label="type === 1 ? '选择图片文件' : '选择任意文件'"
			:accept="type === 1 ? 'image/*' : undefined"
			:max-files="1"
			:auto-upload="false"
			flat
			bordered
			class="uploader"
			@added="onFileAdded"
		/>
		<div class="text-caption text-grey-7 q-mt-sm">单个文件上传，选择后点击「确 定」提交。</div>
		<template #footer>
			<div class="dialog-footer">
				<el-button :loading="buttonLoading" type="primary" @click="submitForm">确 定</el-button>
				<el-button @click="cancel">取 消</el-button>
			</div>
		</template>
	</el-dialog>

	<!-- 图片预览 -->
	<q-dialog v-model="previewVisible">
		<img :src="previewUrl" class="preview-img" alt="preview" />
	</q-dialog>
</template>

<script setup lang="ts" name="Oss">
import { computed, onMounted, reactive, ref, toRefs } from 'vue';
import { useQuasar } from 'quasar';
import { getConfigKey } from '@/api/system/config';
import { delOss, listOss, uploadOss } from '@/api/system/oss';
import type { OssForm, OssQuery, OssVO } from '@/api/system/oss/types';
import { useLoading } from '@/hooks/async/useLoading';
import { useDialogState } from '@/hooks/dialog/useDialogState';
import { useDateRangeQuery } from '@/hooks/form/useDateRangeQuery';
import { useSearchReset } from '@/hooks/form/useSearchReset';
import { useSearchToggle } from '@/hooks/form/useSearchToggle';
import { useTableSelection } from '@/hooks/table/useTableSelection';
import modal from '@/plugins/modal';
import { parseTime } from '@/utils/ruoyi';

const $q = useQuasar();

const ossList = ref<OssVO[]>([]);
const { loading, withLoading } = useLoading(true);
const { loading: buttonLoading, withLoading: withButtonLoading } = useLoading();
const { showSearch } = useSearchToggle();
const { ids, multiple, handleSelectionChange } = useTableSelection<OssVO>(item => item.ossId);
const total = ref(0);
const type = ref(0);
const previewListResource = ref(true);
const { dateRange: dateRangeCreateTime, applyDateRange, resetDateRange } = useDateRangeQuery('CreateTime');

const queryFormRef = ref<ElFormInstance>();
const uploaderRef = ref();
const previewUrl = ref('');
const previewVisible = computed({
	get: () => !!previewUrl.value,
	set: value => {
		if (!value) previewUrl.value = '';
	}
});

const { dialog, openDialog, closeDialog } = useDialogState();

const initFormData: OssForm = { file: undefined };

const data = reactive<PageData<OssForm, OssQuery>>({
	form: { ...initFormData },
	queryParams: {
		pageNum: 1,
		pageSize: 10,
		fileName: '',
		originalName: '',
		fileSuffix: '',
		createTime: '',
		service: '',
		orderByColumn: 'createTime',
		isAsc: 'ascending'
	},
	rules: {
		file: [{ required: true, message: '文件不能为空', trigger: 'blur' }]
	}
});

const { queryParams, form } = toRefs(data);

/** 图片后缀判断（决定走缩略图还是链接） */
const isImage = (suffix?: string) => {
	if (!suffix) return false;
	return ['.png', '.jpg', '.jpeg', '.gif', '.webp', '.bmp'].includes(suffix.toLowerCase());
};

const onCheckboxChange = ({ records }: { records: OssVO[] }) => {
	handleSelectionChange(records ?? []);
};

const getList = async () => {
	await withLoading(async () => {
		const res = await getConfigKey('sys.oss.previewListResource');
		previewListResource.value = res?.data === undefined ? true : res.data === 'true';
		const response = await listOss(applyDateRange(queryParams.value));
		ossList.value = response.data?.rows ?? [];
		total.value = response.data?.total ?? 0;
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

const openUpload = (fileType: number) => {
	type.value = fileType;
	form.value = { file: undefined };
	openDialog(fileType === 1 ? '上传图片' : '上传文件');
};

const onFileAdded = (files: readonly File[]) => {
	form.value.file = files?.[0] as any;
};

const cancel = () => {
	form.value = { ...initFormData };
	uploaderRef.value?.reset();
	closeDialog();
};

const submitForm = async () => {
	if (!form.value.file) {
		modal.msgWarning('请先选择文件');
		return;
	}
	await withButtonLoading(async () => {
		const formData = new FormData();
		formData.append('file', form.value.file as any);
		formData.append('ossExt', JSON.stringify({ source: 'web' }));
		await uploadOss(formData);
	});
	modal.msgSuccess('上传成功');
	uploaderRef.value?.reset();
	closeDialog();
	await getList();
};

const handleDownload = (row: Partial<OssVO>) => {
	if (!row.url) {
		modal.msgWarning('该文件没有可下载的地址');
		return;
	}
	window.open(row.url, '_blank');
};

const handleDelete = async (row?: Partial<OssVO>) => {
	const ossIds = row?.ossId || ids.value;
	try {
		await modal.confirm('是否确认删除OSS对象存储编号为"' + ossIds + '"的数据项？');
	} catch {
		return;
	}
	await delOss(ossIds);
	await getList();
	modal.msgSuccess('删除成功');
};

onMounted(() => {
	getList();
});
</script>

<style scoped>
.file-thumb {
	width: 44px;
	height: 44px;
	overflow: hidden;
	border-radius: 6px;
	border: 1px solid rgba(0, 0, 0, 0.08);
	cursor: zoom-in;
}

.file-thumb img {
	width: 100%;
	height: 100%;
	object-fit: cover;
}

.link-text {
	color: var(--q-primary);
	word-break: break-all;
}

.preview-img {
	max-width: 88vw;
	max-height: 88vh;
	border-radius: 8px;
}

.uploader {
	width: 100%;
}
</style>

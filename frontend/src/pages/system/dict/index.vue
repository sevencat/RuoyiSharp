<template>
	<div class="dict-page">
		<!-- 左：字典类型 -->
		<section class="dict-pane">
			<div class="dict-pane__head">
				<div class="dict-pane__title">
					字典管理
					<span class="dict-pane__sub">{{ currentTypeLabel }}</span>
				</div>
				<div class="dict-pane__tools">
					<q-btn flat dense round icon="search" @click="showTypeSearch = !showTypeSearch">
						<q-tooltip>显示/隐藏搜索</q-tooltip>
					</q-btn>
					<q-btn flat dense round icon="refresh" @click="getTypeList">
						<q-tooltip>刷新</q-tooltip>
					</q-btn>
				</div>
			</div>

			<search-panel v-show="showTypeSearch" v-model:show="showTypeSearch" v-model:form-ref="typeQueryFormRef" :model="typeQueryParams" :collapsible="false">
				<el-form-item label="字典名称" prop="dictName">
					<el-input
						v-model="typeQueryParams.dictName"
						placeholder="请输入字典名称"
						clearable
						@keyup.enter="handleTypeQuery"
					/>
				</el-form-item>
				<el-form-item label="字典类型" prop="dictType">
					<el-input
						v-model="typeQueryParams.dictType"
						placeholder="请输入字典类型"
						clearable
						@keyup.enter="handleTypeQuery"
					/>
				</el-form-item>
				<el-form-item>
					<q-btn color="primary" unelevated dense no-caps icon="search" label="搜索" @click="handleTypeQuery" />
					<q-btn flat dense no-caps icon="refresh" label="重置" class="q-ml-sm" @click="handleTypeResetQuery" />
				</el-form-item>
			</search-panel>

			<div class="dict-pane__actions">
				<q-btn
					v-hasPermi="['system:dict:add']"
					color="primary"
					unelevated
					dense
					no-caps
					icon="add"
					label="新增"
					@click="handleTypeAdd"
				/>
				<q-btn
					v-hasPermi="['system:dict:edit']"
					color="secondary"
					unelevated
					dense
					no-caps
					icon="edit"
					label="修改"
					:disable="typeSingle"
					@click="handleTypeUpdate()"
				/>
				<q-btn
					v-hasPermi="['system:dict:remove']"
					color="negative"
					unelevated
					dense
					no-caps
					icon="delete"
					label="删除"
					:disable="typeMultiple"
					@click="handleTypeDelete()"
				/>
				<q-btn
					v-hasPermi="['system:dict:export']"
					color="warning"
					unelevated
					dense
					no-caps
					icon="download"
					label="导出"
					@click="handleTypeExport"
				/>
				<q-btn
					v-hasPermi="['system:dict:remove']"
					color="grey-7"
					outline
					dense
					no-caps
					icon="cached"
					label="刷新缓存"
					@click="handleRefreshCache"
				/>
			</div>

			<div class="dict-pane__table">
				<data-table
					:data="typeList"
					:loading="typeLoading"
					fill
					:row-config="{ keyField: 'dictId', isCurrent: true }"
					:checkbox-config="{ reserve: false }"
					@checkbox-change="onTypeCheckboxChange"
					@checkbox-all="onTypeCheckboxChange"
					@cell-click="onTypeCellClick"
				>
					<vxe-column type="checkbox" width="44" align="center" />
					<vxe-column field="dictName" title="字典名称" min-width="110" />
					<vxe-column field="dictType" title="字典类型" min-width="150">
						<template #default="scope">
							<a class="link-text" @click.stop="handleTypeRowClick(scope.row)">{{ scope.row.dictType }}</a>
						</template>
					</vxe-column>
					<vxe-column field="remark" title="备注" min-width="110" show-overflow />
					<vxe-column title="操作" align="center" width="100" fixed="right">
						<template #default="scope">
							<q-btn
								v-hasPermi="['system:dict:edit']"
								flat
								dense
								round
								size="sm"
								icon="edit"
								color="primary"
								@click.stop="handleTypeUpdate(scope.row)"
							>
								<q-tooltip>修改</q-tooltip>
							</q-btn>
							<q-btn
								v-hasPermi="['system:dict:remove']"
								flat
								dense
								round
								size="sm"
								icon="delete"
								color="negative"
								@click.stop="handleTypeDelete(scope.row)"
							>
								<q-tooltip>删除</q-tooltip>
							</q-btn>
						</template>
					</vxe-column>
				</data-table>
			</div>

			<pagination
				v-show="typeTotal > 0"
				v-model:page="typeQueryParams.pageNum"
				v-model:limit="typeQueryParams.pageSize"
				:total="typeTotal"
				@pagination="getTypeList"
			/>
		</section>

		<!-- 右：字典数据 -->
		<section class="dict-pane">
			<div class="dict-pane__head">
				<div class="dict-pane__title">
					字典数据
					<span class="dict-pane__sub">{{ currentTypeLabel }}</span>
				</div>
				<div class="dict-pane__tools">
					<q-btn flat dense round icon="search" @click="showDataSearch = !showDataSearch">
						<q-tooltip>显示/隐藏搜索</q-tooltip>
					</q-btn>
					<q-btn flat dense round icon="refresh" :disable="!hasCurrentType" @click="getDataList">
						<q-tooltip>刷新</q-tooltip>
					</q-btn>
				</div>
			</div>

			<search-panel
				v-show="showDataSearch"
				v-model:show="showDataSearch"
				v-model:form-ref="dataQueryFormRef"
				:model="dataQueryParams"
				:collapsible="false"
			>
				<el-form-item label="字典标签" prop="dictLabel">
					<el-input
						v-model="dataQueryParams.dictLabel"
						placeholder="请输入字典标签"
						clearable
						:disabled="!hasCurrentType"
						@keyup.enter="handleDataQuery"
					/>
				</el-form-item>
				<el-form-item>
					<q-btn
						color="primary"
						unelevated
						dense
						no-caps
						icon="search"
						label="搜索"
						:disable="!hasCurrentType"
						@click="handleDataQuery"
					/>
					<q-btn
						flat
						dense
						no-caps
						icon="refresh"
						label="重置"
						class="q-ml-sm"
						:disable="!hasCurrentType"
						@click="handleDataResetQuery"
					/>
				</el-form-item>
			</search-panel>

			<div class="dict-pane__actions">
				<q-btn
					v-hasPermi="['system:dict:add']"
					color="primary"
					unelevated
					dense
					no-caps
					icon="add"
					label="新增"
					:disable="!hasCurrentType"
					@click="handleDataAdd"
				/>
				<q-btn
					v-hasPermi="['system:dict:edit']"
					color="secondary"
					unelevated
					dense
					no-caps
					icon="edit"
					label="修改"
					:disable="dataSingle || !hasCurrentType"
					@click="handleDataUpdate()"
				/>
				<q-btn
					v-hasPermi="['system:dict:remove']"
					color="negative"
					unelevated
					dense
					no-caps
					icon="delete"
					label="删除"
					:disable="dataMultiple || !hasCurrentType"
					@click="handleDataDelete()"
				/>
				<q-btn
					v-hasPermi="['system:dict:export']"
					color="warning"
					unelevated
					dense
					no-caps
					icon="download"
					label="导出"
					:disable="!hasCurrentType"
					@click="handleDataExport"
				/>
			</div>

			<div class="dict-pane__table">
				<data-table
					:data="dataList"
					:loading="dataLoading"
					fill
					:row-config="{ keyField: 'dictCode' }"
					:checkbox-config="{ reserve: false }"
					@checkbox-change="onDataCheckboxChange"
					@checkbox-all="onDataCheckboxChange"
				>
					<vxe-column type="checkbox" width="44" align="center" />
					<vxe-column field="dictLabel" title="字典标签" min-width="110">
						<template #default="scope">
							<q-badge
								v-if="scope.row.listClass && scope.row.listClass !== 'default'"
								:color="tagColor(scope.row.listClass)"
								:label="scope.row.dictLabel"
							/>
							<span v-else :class="scope.row.cssClass">{{ scope.row.dictLabel }}</span>
						</template>
					</vxe-column>
					<vxe-column field="dictValue" title="字典键值" min-width="90" />
					<vxe-column field="dictSort" title="字典排序" align="center" width="90" />
					<vxe-column field="remark" title="备注" min-width="100" show-overflow />
					<vxe-column title="创建时间" align="center" width="170">
						<template #default="scope">{{ parseTime(scope.row.createTime) }}</template>
					</vxe-column>
					<vxe-column title="操作" align="center" width="100" fixed="right">
						<template #default="scope">
							<q-btn
								v-hasPermi="['system:dict:edit']"
								flat
								dense
								round
								size="sm"
								icon="edit"
								color="primary"
								@click.stop="handleDataUpdate(scope.row)"
							>
								<q-tooltip>修改</q-tooltip>
							</q-btn>
							<q-btn
								v-hasPermi="['system:dict:remove']"
								flat
								dense
								round
								size="sm"
								icon="delete"
								color="negative"
								@click.stop="handleDataDelete(scope.row)"
							>
								<q-tooltip>删除</q-tooltip>
							</q-btn>
						</template>
					</vxe-column>
				</data-table>
			</div>

			<pagination
				v-show="dataTotal > 0"
				v-model:page="dataQueryParams.pageNum"
				v-model:limit="dataQueryParams.pageSize"
				:total="dataTotal"
				@pagination="getDataList"
			/>
		</section>
	</div>

	<!-- 字典类型弹窗 -->
	<el-dialog v-model="typeDialog.visible" :title="typeDialog.title" width="500px" append-to-body>
		<el-form ref="typeFormRef" :model="typeForm" :rules="typeRules" label-width="82px">
			<el-form-item label="字典名称" prop="dictName">
				<el-input v-model="typeForm.dictName" placeholder="请输入字典名称" />
			</el-form-item>
			<el-form-item label="字典类型" prop="dictType">
				<el-input v-model="typeForm.dictType" placeholder="请输入字典类型" />
			</el-form-item>
			<el-form-item label="备注" prop="remark">
				<el-input v-model="typeForm.remark" type="textarea" placeholder="请输入内容" />
			</el-form-item>
		</el-form>
		<template #footer>
			<div class="dialog-footer">
				<el-button type="primary" @click="submitTypeForm">确 定</el-button>
				<el-button @click="cancelType">取 消</el-button>
			</div>
		</template>
	</el-dialog>

	<!-- 字典数据弹窗 -->
	<el-dialog v-model="dataDialog.visible" :title="dataDialog.title" width="520px" append-to-body>
		<el-form ref="dataFormRef" :model="dataForm" :rules="dataRules" label-width="82px">
			<el-form-item label="字典类型">
				<el-input v-model="dataForm.dictType" disabled />
			</el-form-item>
			<el-form-item label="数据标签" prop="dictLabel">
				<el-input v-model="dataForm.dictLabel" placeholder="请输入数据标签" />
			</el-form-item>
			<el-form-item label="数据键值" prop="dictValue">
				<el-input v-model="dataForm.dictValue" placeholder="请输入数据键值" />
			</el-form-item>
			<el-form-item label="样式属性" prop="cssClass">
				<el-input v-model="dataForm.cssClass" placeholder="请输入样式属性" />
			</el-form-item>
			<el-form-item label="显示排序" prop="dictSort">
				<el-input-number v-model="dataForm.dictSort" controls-position="right" :min="0" />
			</el-form-item>
			<el-form-item label="回显样式" prop="listClass">
				<el-select v-model="dataForm.listClass" style="width: 100%">
					<el-option
						v-for="item in listClassOptions"
						:key="item.value"
						:label="item.label + '(' + item.value + ')'"
						:value="item.value"
					/>
				</el-select>
			</el-form-item>
			<el-form-item label="备注" prop="remark">
				<el-input v-model="dataForm.remark" type="textarea" placeholder="请输入内容" />
			</el-form-item>
		</el-form>
		<template #footer>
			<div class="dialog-footer">
				<el-button type="primary" @click="submitDataForm">确 定</el-button>
				<el-button @click="cancelData">取 消</el-button>
			</div>
		</template>
	</el-dialog>
</template>

<script setup lang="ts" name="Dict">
import { computed, onMounted, reactive, ref, toRefs } from 'vue';
import { addData, delData, getData, listData, updateData } from '@/api/system/dict/data';
import type { DictDataForm, DictDataQuery, DictDataVO } from '@/api/system/dict/data/types';
import { addType, delType, getType, listType, refreshCache, updateType } from '@/api/system/dict/type';
import type { DictTypeForm, DictTypeQuery, DictTypeVO } from '@/api/system/dict/type/types';
import modal from '@/plugins/modal';
import { useDictStore } from '@/store/modules/dict';
import { download as requestDownload } from '@/utils/request';
import { parseTime } from '@/utils/ruoyi';

/* ---------------- 字典类型 ---------------- */

const typeList = ref<DictTypeVO[]>([]);
const typeLoading = ref(true);
const showTypeSearch = ref(true);
const typeIds = ref<Array<number | string>>([]);
const typeSingle = ref(true);
const typeMultiple = ref(true);
const typeTotal = ref(0);

const typeFormRef = ref<ElFormInstance>();
const typeQueryFormRef = ref<ElFormInstance>();
const typeDialog = reactive<DialogOption>({ visible: false, title: '' });

const typeInitFormData: DictTypeForm = { dictId: undefined, dictName: '', dictType: '', remark: '' };

const typeState = reactive<PageData<DictTypeForm, DictTypeQuery>>({
	form: { ...typeInitFormData },
	queryParams: { pageNum: 1, pageSize: 10, dictName: '', dictType: '' },
	rules: {
		dictName: [{ required: true, message: '字典名称不能为空', trigger: 'blur' }],
		dictType: [{ required: true, message: '字典类型不能为空', trigger: 'blur' }]
	}
});

const { queryParams: typeQueryParams, form: typeForm, rules: typeRules } = toRefs(typeState);

/* ---------------- 字典数据 ---------------- */

const currentDict = ref<DictTypeVO | null>(null);
const hasCurrentType = computed(() => !!currentDict.value);
const currentTypeLabel = computed(() =>
	currentDict.value ? `${currentDict.value.dictName} / ${currentDict.value.dictType}` : '请先选择左侧字典'
);

const dataList = ref<DictDataVO[]>([]);
const dataLoading = ref(false);
const showDataSearch = ref(true);
const dataIds = ref<Array<string | number>>([]);
const dataSingle = ref(true);
const dataMultiple = ref(true);
const dataTotal = ref(0);

const dataFormRef = ref<ElFormInstance>();
const dataQueryFormRef = ref<ElFormInstance>();
const dataDialog = reactive<DialogOption>({ visible: false, title: '' });

const listClassOptions = [
	{ value: 'default', label: '默认' },
	{ value: 'primary', label: '主要' },
	{ value: 'success', label: '成功' },
	{ value: 'info', label: '信息' },
	{ value: 'warning', label: '警告' },
	{ value: 'danger', label: '危险' }
];

/** Element Plus 的 listClass 语义 → Quasar 徽标颜色 */
const tagColor = (listClass: string) => {
	switch (listClass) {
		case 'success':
			return 'positive';
		case 'info':
			return 'grey-6';
		case 'warning':
			return 'warning';
		case 'danger':
			return 'negative';
		default:
			return 'primary';
	}
};

const dataInitFormData: DictDataForm = {
	dictCode: undefined,
	dictLabel: '',
	dictValue: '',
	cssClass: '',
	listClass: 'primary',
	dictSort: 0,
	remark: ''
};

const dataState = reactive<PageData<DictDataForm, DictDataQuery>>({
	form: { ...dataInitFormData },
	queryParams: { pageNum: 1, pageSize: 10, dictName: '', dictType: '', dictLabel: '' },
	rules: {
		dictLabel: [{ required: true, message: '数据标签不能为空', trigger: 'blur' }],
		dictValue: [{ required: true, message: '数据键值不能为空', trigger: 'blur' }],
		dictSort: [{ required: true, message: '数据顺序不能为空', trigger: 'blur' }]
	}
});

const { queryParams: dataQueryParams, form: dataForm, rules: dataRules } = toRefs(dataState);

/* ---------------- 列表逻辑 ---------------- */

const getTypeList = async () => {
	typeLoading.value = true;
	try {
		const res = await listType(typeQueryParams.value);
		typeList.value = res.data?.rows ?? [];
		typeTotal.value = res.data?.total ?? 0;
		ensureCurrentType();
	} finally {
		typeLoading.value = false;
	}
};

/** 列表变化后保持/重置右侧选中项 */
const ensureCurrentType = () => {
	if (!typeList.value.length) {
		currentDict.value = null;
		dataQueryParams.value.dictType = '';
		dataList.value = [];
		dataTotal.value = 0;
		return;
	}
	const current = currentDict.value && typeList.value.find(item => item.dictId === currentDict.value?.dictId);
	setCurrentType(current || typeList.value[0]);
};

const setCurrentType = (row: DictTypeVO) => {
	currentDict.value = row;
	dataQueryParams.value.dictType = row.dictType;
	dataQueryParams.value.pageNum = 1;
	dataQueryParams.value.dictLabel = '';
	getDataList();
};

const onTypeCheckboxChange = ({ records }: { records: DictTypeVO[] }) => {
	typeIds.value = (records ?? []).map(item => item.dictId);
	typeSingle.value = typeIds.value.length !== 1;
	typeMultiple.value = !typeIds.value.length;
};

/** 点击行切换右侧字典（排除按钮列） */
const onTypeCellClick = ({ row, column }: any) => {
	if (column?.field === 'remark' || column?.title === '操作') return;
	handleTypeRowClick(row);
};

const handleTypeRowClick = (row: Partial<DictTypeVO>) => {
	setCurrentType(row as DictTypeVO);
};

const cancelType = () => {
	resetTypeForm();
	typeDialog.visible = false;
};

const resetTypeForm = () => {
	typeForm.value = { ...typeInitFormData };
	typeFormRef.value?.resetFields();
};

const handleTypeQuery = () => {
	typeQueryParams.value.pageNum = 1;
	getTypeList();
};

const handleTypeResetQuery = () => {
	typeQueryFormRef.value?.resetFields();
	handleTypeQuery();
};

const handleTypeAdd = () => {
	resetTypeForm();
	typeDialog.title = '添加字典类型';
	typeDialog.visible = true;
};

const handleTypeUpdate = async (row?: Partial<DictTypeVO>) => {
	resetTypeForm();
	const dictId = row?.dictId || typeIds.value[0];
	const res = await getType(dictId);
	Object.assign(typeForm.value, res.data);
	typeDialog.title = '修改字典类型';
	typeDialog.visible = true;
};

const submitTypeForm = () => {
	typeFormRef.value?.validate(async (valid: boolean) => {
		if (!valid) return;
		typeForm.value.dictId ? await updateType(typeForm.value) : await addType(typeForm.value);
		modal.msgSuccess('操作成功');
		typeDialog.visible = false;
		await getTypeList();
	});
};

const handleTypeDelete = async (row?: Partial<DictTypeVO>) => {
	const dictIds = row?.dictId || typeIds.value;
	try {
		await modal.confirm('是否确认删除字典编号为"' + dictIds + '"的数据项？');
	} catch {
		return;
	}
	await delType(dictIds);
	await getTypeList();
	modal.msgSuccess('删除成功');
};

const handleTypeExport = () => {
	requestDownload('system/dict/type/export', { ...typeQueryParams.value }, `dict_${new Date().getTime()}.xlsx`);
};

const handleRefreshCache = async () => {
	await refreshCache();
	modal.msgSuccess('刷新成功');
	useDictStore().cleanDict();
};

const getDataList = async () => {
	if (!currentDict.value) {
		dataList.value = [];
		dataTotal.value = 0;
		dataLoading.value = false;
		return;
	}
	dataLoading.value = true;
	try {
		const res = await listData(dataQueryParams.value);
		dataList.value = res.data?.rows ?? [];
		dataTotal.value = res.data?.total ?? 0;
	} finally {
		dataLoading.value = false;
	}
};

const onDataCheckboxChange = ({ records }: { records: DictDataVO[] }) => {
	dataIds.value = (records ?? []).map(item => item.dictCode);
	dataSingle.value = dataIds.value.length !== 1;
	dataMultiple.value = !dataIds.value.length;
};

const cancelData = () => {
	dataDialog.visible = false;
	resetDataForm();
};

const resetDataForm = () => {
	dataForm.value = { ...dataInitFormData };
	dataFormRef.value?.resetFields();
};

const handleDataQuery = () => {
	if (!currentDict.value) return;
	dataQueryParams.value.pageNum = 1;
	getDataList();
};

const handleDataResetQuery = () => {
	dataQueryFormRef.value?.resetFields();
	dataQueryParams.value.dictLabel = '';
	handleDataQuery();
};

const handleDataAdd = () => {
	if (!currentDict.value) {
		modal.msgWarning('请先选择字典');
		return;
	}
	resetDataForm();
	dataForm.value.dictType = currentDict.value.dictType;
	dataDialog.title = '添加字典数据';
	dataDialog.visible = true;
};

const handleDataUpdate = async (row?: Partial<DictDataVO>) => {
	if (!currentDict.value) {
		modal.msgWarning('请先选择字典');
		return;
	}
	resetDataForm();
	const dictCode = row?.dictCode || dataIds.value[0];
	const res = await getData(dictCode);
	Object.assign(dataForm.value, res.data);
	dataDialog.title = '修改字典数据';
	dataDialog.visible = true;
};

const submitDataForm = () => {
	dataFormRef.value?.validate(async (valid: boolean) => {
		if (!valid) return;
		dataForm.value.dictCode ? await updateData(dataForm.value) : await addData(dataForm.value);
		modal.msgSuccess('操作成功');
		dataDialog.visible = false;
		await getDataList();
	});
};

const handleDataDelete = async (row?: Partial<DictDataVO>) => {
	const dictCodes = row?.dictCode || dataIds.value;
	try {
		await modal.confirm('是否确认删除字典编码为"' + dictCodes + '"的数据项？');
	} catch {
		return;
	}
	await delData(dictCodes);
	await getDataList();
	modal.msgSuccess('删除成功');
};

const handleDataExport = () => {
	requestDownload('system/dict/data/export', { ...dataQueryParams.value }, `dict_data_${new Date().getTime()}.xlsx`);
};

onMounted(() => {
	getTypeList();
});
</script>

<style scoped>
.dict-page {
	display: flex;
	gap: 12px;
	height: calc(100vh - 56px);
	padding: 12px;
	box-sizing: border-box;
	overflow: hidden;
}

.dict-pane {
	display: flex;
	flex-direction: column;
	flex: 1;
	min-width: 0;
	min-height: 0;
	background: #fff;
	border-radius: 12px;
	padding: 12px 16px;
	border: 1px solid rgba(0, 0, 0, 0.07);
}

.dict-pane__head {
	display: flex;
	align-items: center;
	justify-content: space-between;
	gap: 12px;
	padding-bottom: 8px;
	flex-shrink: 0;
}

.dict-pane__title {
	font-size: 14px;
	font-weight: 600;
	color: #1a2332;
}

.dict-pane__sub {
	margin-left: 8px;
	font-size: 12px;
	font-weight: 400;
	color: #9aa7b4;
}

.dict-pane__tools {
	display: flex;
	align-items: center;
	gap: 2px;
}

.dict-pane__actions {
	display: flex;
	align-items: center;
	gap: 8px;
	flex-wrap: wrap;
	padding: 6px 0 10px;
	flex-shrink: 0;
}

.dict-pane__table {
	flex: 1;
	min-height: 0;
	display: flex;
	flex-direction: column;
	min-height: 260px;
}

.link-text {
	color: var(--q-primary);
	cursor: pointer;
}

.link-text:hover {
	text-decoration: underline;
}

@media (max-width: 1100px) {
	.dict-page {
		flex-direction: column;
		height: auto;
		overflow: visible;
	}

	.dict-pane {
		min-height: 520px;
	}
}
</style>

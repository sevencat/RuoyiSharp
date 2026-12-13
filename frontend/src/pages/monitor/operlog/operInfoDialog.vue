<template>
	<el-dialog v-model="open" title="操作日志详细" width="720px" append-to-body @closed="info = null">
		<desc-list v-if="info" :items="items" :column="1">
			<template #status>
				<q-badge v-if="info.status === 0" color="positive" label="正常" />
				<q-badge v-else-if="info.status === 1" color="negative" label="失败" />
			</template>
			<template #operParam>
				<div class="json-box">
					<vue-json-pretty :data="formatToJsonObject(info.operParam)" />
				</div>
			</template>
			<template #jsonResult>
				<div class="json-box">
					<vue-json-pretty :data="formatToJsonObject(info.jsonResult)" />
				</div>
			</template>
			<template #errorMsg>
				<span class="text-negative">{{ info.errorMsg }}</span>
			</template>
		</desc-list>
	</el-dialog>
</template>

<script setup lang="ts">
import { computed, ref, toRefs } from 'vue';
import VueJsonPretty from 'vue-json-pretty';
import 'vue-json-pretty/lib/styles.css';
import type { OperLogForm } from '@/api/monitor/operlog/types';
import { useDict } from '@/utils/dict';
import { parseTime, selectDictLabel } from '@/utils/ruoyi';

defineOptions({ name: 'OperInfoDialog' });

const open = ref(false);
const info = ref<OperLogForm | null>(null);

const { sys_oper_type, sys_device_type } = toRefs<any>(useDict('sys_oper_type', 'sys_device_type'));

const typeFormat = (row: OperLogForm) => selectDictLabel(sys_oper_type.value, row.businessType);
const deviceTypeFormat = (value: string) => selectDictLabel(sys_device_type.value, value);

/** 详情字段（按原 el-descriptions 顺序） */
const items = computed(() => {
	const row = info.value;
	if (!row) return [];
	const list = [
		{ label: '操作状态', prop: 'status' },
		{
			label: '登录信息',
			value:
				`${row.operName} / ${row.deptName} / ${row.clientKey || '-'} / ` +
				`${deviceTypeFormat(row.deviceType) || '-'} / ${row.browser || '-'} / ${row.os || '-'} / ` +
				`${row.operIp} / ${row.operLocation}`
		},
		{ label: '请求信息', value: `${row.requestMethod} ${row.operUrl}` },
		{ label: '操作模块', value: `${row.title} / ${typeFormat(row)}` },
		{ label: '操作方法', value: row.method },
		{ label: '请求参数', prop: 'operParam' },
		{ label: '返回参数', prop: 'jsonResult' },
		{ label: '消耗时间', value: `${row.costTime}ms` },
		{ label: '操作时间', value: parseTime(row.operTime) }
	];
	if (row.status === 1) {
		list.push({ label: '异常信息', prop: 'errorMsg' } as any);
	}
	return list;
});

const formatToJsonObject = (data: string) => {
	try {
		return JSON.parse(data);
	} catch {
		return data;
	}
};

const openDialog = (row: OperLogForm) => {
	info.value = row;
	open.value = true;
};

const closeDialog = () => {
	open.value = false;
};

defineExpose({ openDialog, closeDialog });
</script>

<style scoped>
.json-box {
	max-height: 300px;
	overflow: auto;
	max-width: 480px;
}
</style>

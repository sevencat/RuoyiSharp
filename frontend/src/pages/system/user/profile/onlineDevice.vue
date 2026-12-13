<template>
	<div class="profile-device">
		<data-table :data="devices" :loading="loading" height="360px" :row-config="{ keyField: 'tokenId' }">
			<vxe-column title="设备类型" align="center" width="120">
				<template #default="scope">
					<dict-tag :options="sys_device_type" :value="scope.row.deviceType" />
				</template>
			</vxe-column>
			<vxe-column field="ipaddr" title="主机" align="center" min-width="130" show-overflow />
			<vxe-column field="loginLocation" title="登录地点" align="center" min-width="130" show-overflow />
			<vxe-column field="os" title="操作系统" align="center" min-width="120" show-overflow />
			<vxe-column field="browser" title="浏览器" align="center" min-width="120" show-overflow />
			<vxe-column title="登录时间" align="center" width="180">
				<template #default="scope">{{ parseTime(scope.row.loginTime) }}</template>
			</vxe-column>
			<vxe-column title="操作" align="center" width="90" fixed="right">
				<template #default="scope">
					<q-btn flat dense round size="sm" icon="delete" color="negative" @click="handleDelOnline(scope.row)">
						<q-tooltip>删除</q-tooltip>
					</q-btn>
				</template>
			</vxe-column>
		</data-table>
	</div>
</template>

<script setup lang="ts">
import { computed, ref, toRefs } from 'vue';
import { delOnline } from '@/api/monitor/online';
import modal from '@/plugins/modal';
import { useDict } from '@/utils/dict';
import { parseTime } from '@/utils/ruoyi';

defineOptions({ name: 'OnlineDevice' });

const props = defineProps<{ devices: any[] }>();

const { sys_device_type } = toRefs<any>(useDict('sys_device_type'));

const loading = ref(false);
const devices = computed(() => props.devices ?? []);

const emit = defineEmits(['refresh']);

/** 删除设备后需重新验证 */
const handleDelOnline = async (row: any) => {
	try {
		await modal.confirm('删除设备后，在该设备登录需要重新进行验证');
	} catch {
		return;
	}
	loading.value = true;
	try {
		const res: any = await delOnline(row.tokenId);
		if (res.code === 200) {
			modal.msgSuccess('删除成功');
			emit('refresh');
		} else {
			modal.msgError(res.msg);
		}
	} finally {
		loading.value = false;
	}
};
</script>

<style scoped>
.profile-device {
	width: 100%;
}
</style>

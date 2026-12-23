<template>
	<div class="cache-page">
		<!-- 内存降级提醒：Redis 未配置或不可用时醒目提示 -->
		<q-banner v-if="isMemoryMode" rounded class="bg-warning text-grey-10">
			<template #avatar>
				<q-icon name="warning" color="grey-10" />
			</template>
			<div class="text-weight-medium">当前未启用 Redis，缓存运行在内存模式</div>
			<div class="text-caption">
				进程内缓存重启后数据丢失、多实例之间不共享。请在后端 .env 中配置 cache:redisurl 并重启服务以启用 Redis。
			</div>
		</q-banner>

		<!-- 缓存概览 -->
		<q-card flat bordered class="cache-card">
			<div class="cache-card__head">
				<div>
					<div class="cache-card__title">缓存概览</div>
					<div class="cache-card__desc">缓存后端状态、资源消耗与实时统计</div>
				</div>
				<q-btn flat dense round icon="refresh" :loading="loading" @click="getList">
					<q-tooltip>刷新</q-tooltip>
				</q-btn>
			</div>

			<div class="cache-grid">
				<div v-for="item in overviewItems" :key="item.label" class="cache-grid__item">
					<span class="cache-grid__label">{{ item.label }}</span>
					<span class="cache-grid__value">{{ item.value ?? '-' }}</span>
				</div>
			</div>
		</q-card>

		<div class="cache-charts">
			<!-- 命令统计 -->
			<q-card flat bordered class="cache-card">
				<div class="cache-card__head">
					<div class="cache-card__title">命令统计</div>
				</div>
				<div ref="commandstats" class="cache-chart" />
			</q-card>

			<!-- 内存信息 -->
			<q-card flat bordered class="cache-card">
				<div class="cache-card__head">
					<div class="cache-card__title">内存信息</div>
				</div>
				<div ref="usedmemory" class="cache-chart" />
			</q-card>
		</div>
	</div>
</template>

<script setup lang="ts" name="Cache">
import { computed, onBeforeUnmount, onMounted, ref } from 'vue';
import * as echarts from 'echarts';
import { getCache } from '@/api/monitor/cache';
import type { CacheVO } from '@/api/monitor/cache/types';
import modal from '@/plugins/modal';

const cache = ref<Partial<CacheVO>>({});
const loading = ref(false);
const commandstats = ref<HTMLElement>();
const usedmemory = ref<HTMLElement>();
let commandstatsInstance: echarts.ECharts | undefined;
let usedmemoryInstance: echarts.ECharts | undefined;

/** 内存降级模式（MemoryCacheClient.Info() 会返回 cache_backend:memory） */
const isMemoryMode = computed(() => (cache.value.info as any)?.cache_backend === 'memory');

/** 概览项（与原表格顺序一致） */
const overviewItems = computed(() => {
	const info = cache.value.info as any;
	return [
		{ label: 'Redis版本', value: info?.redis_version },
		{ label: '运行模式', value: info ? (info.redis_mode === 'standalone' ? '单机' : '集群') : undefined },
		{ label: '端口', value: info?.tcp_port },
		{ label: '客户端数', value: info?.connected_clients },
		{ label: '运行时间(天)', value: info?.uptime_in_days },
		{ label: '使用内存', value: info?.used_memory_human },
		{
			label: '使用CPU',
			value: info ? parseFloat(info.used_cpu_user_children).toFixed(2) : undefined
		},
		{ label: '内存配置', value: info?.maxmemory_human },
		{ label: 'AOF是否开启', value: info ? (info.aof_enabled === '0' ? '否' : '是') : undefined },
		{ label: 'RDB是否成功', value: info?.rdb_last_bgsave_status },
		{ label: 'Key数量', value: cache.value.dbSize },
		{
			label: '网络入口/出口',
			value: info ? `${info.instantaneous_input_kbps}kps/${info.instantaneous_output_kbps}kps` : undefined
		}
	];
});

const handleResize = () => {
	commandstatsInstance?.resize();
	usedmemoryInstance?.resize();
};

const disposeCharts = () => {
	commandstatsInstance?.dispose();
	usedmemoryInstance?.dispose();
	commandstatsInstance = undefined;
	usedmemoryInstance = undefined;
};

const getList = async () => {
	loading.value = true;
	modal.loading('正在加载缓存监控数据，请稍候！');
	try {
		const res = await getCache();
		cache.value = res.data;
		disposeCharts();
		const info = cache.value.info as any;

		if (commandstats.value) {
			commandstatsInstance = echarts.init(commandstats.value);
			commandstatsInstance.setOption({
				tooltip: { trigger: 'item', formatter: '{a} <br/>{b} : {c} ({d}%)' },
				series: [
					{
						name: '命令',
						type: 'pie',
						roseType: 'radius',
						radius: [15, 95],
						center: ['50%', '38%'],
						data: res.data.commandStats,
						animationEasing: 'cubicInOut',
						animationDuration: 1000
					}
				]
			});
		}

		if (usedmemory.value) {
			usedmemoryInstance = echarts.init(usedmemory.value);
			usedmemoryInstance.setOption({
				tooltip: { formatter: '{b} <br/>{a} : ' + info?.used_memory_human },
				series: [
					{
						name: '峰值',
						type: 'gauge',
						min: 0,
						max: 1000,
						detail: { formatter: info?.used_memory_human },
						data: [{ value: parseFloat(info?.used_memory_human ?? '0'), name: '内存消耗' }]
					}
				]
			});
		}
	} finally {
		loading.value = false;
		modal.closeLoading();
	}
};

onMounted(() => {
	window.addEventListener('resize', handleResize);
	getList();
});

onBeforeUnmount(() => {
	window.removeEventListener('resize', handleResize);
	disposeCharts();
});
</script>

<style scoped>
.cache-page {
	display: flex;
	flex-direction: column;
	gap: 12px;
	padding: 12px;
}

.cache-card {
	padding: 14px 16px;
	border-radius: 12px;
	background: #fff;
}

.cache-card__head {
	display: flex;
	align-items: flex-start;
	justify-content: space-between;
	gap: 12px;
	margin-bottom: 12px;
}

.cache-card__title {
	font-size: 14px;
	font-weight: 600;
	color: #1a2332;
}

.cache-card__desc {
	margin-top: 2px;
	font-size: 12px;
	color: #9aa7b4;
}

.cache-grid {
	display: grid;
	grid-template-columns: repeat(auto-fill, minmax(280px, 1fr));
	gap: 1px;
	background: rgba(0, 0, 0, 0.06);
	border: 1px solid rgba(0, 0, 0, 0.06);
	border-radius: 8px;
	overflow: hidden;
}

.cache-grid__item {
	display: flex;
	align-items: center;
	justify-content: space-between;
	gap: 12px;
	padding: 10px 14px;
	background: #fff;
	font-size: 13px;
}

.cache-grid__label {
	color: #5b6b7c;
	flex-shrink: 0;
}

.cache-grid__value {
	color: #1a2332;
	font-weight: 500;
	text-align: right;
	word-break: break-all;
}

.cache-charts {
	display: grid;
	grid-template-columns: repeat(auto-fit, minmax(380px, 1fr));
	gap: 12px;
}

.cache-chart {
	height: 400px;
}
</style>

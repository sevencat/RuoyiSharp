<template>
	<div class="notice-box">
		<div class="notice-box__head">
			<span class="notice-box__title">消息盒子</span>
			<q-btn flat dense no-caps size="sm" color="primary" label="全部已读" :disable="!unreadCount" @click="readAll" />
		</div>

		<q-tabs v-model="activeTab" dense align="left" no-caps class="notice-box__tabs">
			<q-tab :name="NOTICE_GROUP.SYSTEM" :label="`系统 ${tabCount.system}`" />
			<q-tab :name="NOTICE_GROUP.NOTICE" :label="`通知 ${tabCount.notice}`" />
			<q-tab :name="NOTICE_GROUP.WORKFLOW" :label="`工作 ${tabCount.workflow}`" />
		</q-tabs>

		<q-scroll-area class="notice-box__list">
			<template v-if="currentList.length">
				<div v-for="item in currentList" :key="itemKey(item)" class="notice-item" @click="onClick(item)">
					<div class="notice-item__main">
						<div class="notice-item__title ellipsis">{{ item.title || '消息' }}</div>
						<div class="notice-item__message">{{ item.message }}</div>
						<div v-if="item.content" class="notice-item__content">{{ item.content }}</div>
						<div class="notice-item__time">{{ item.time }}</div>
					</div>
					<q-badge :color="item.read ? 'positive' : 'negative'" :label="item.read ? '已读' : '未读'" />
				</div>
			</template>
			<div v-else class="notice-box__empty">
				<q-icon name="notifications_off" size="28px" class="text-grey-5" />
				<div class="q-mt-sm">{{ emptyText }}</div>
			</div>
		</q-scroll-area>
	</div>
</template>

<script setup lang="ts">
import { computed, ref } from 'vue';
import { useRouter } from 'vue-router';
import { useNoticeStore, type NoticeItem } from '@/store/modules/notice';
import { useUserStore } from '@/store/modules/user';
import { markMessageRead, markMessageReadBatch } from '@/utils/message-read';
import { NOTICE_GROUP } from '@/utils/push-message';

defineOptions({ name: 'NoticeBox' });

const router = useRouter();
const noticeStore = useNoticeStore();
const userStore = useUserStore();

const activeTab = ref<string>(NOTICE_GROUP.SYSTEM);

const newsList = computed<NoticeItem[]>(() => noticeStore.state.notices as NoticeItem[]);
const unreadCount = computed(() => noticeStore.unreadCount);

const tabCount = computed(() => ({
	system: newsList.value.filter(item => (item.category || NOTICE_GROUP.SYSTEM) === NOTICE_GROUP.SYSTEM).length,
	notice: newsList.value.filter(item => item.category === NOTICE_GROUP.NOTICE).length,
	workflow: newsList.value.filter(item => item.category === NOTICE_GROUP.WORKFLOW).length
}));

const currentList = computed(() =>
	newsList.value.filter(item => (item.category || NOTICE_GROUP.SYSTEM) === activeTab.value)
);

const emptyText = computed(() => {
	if (activeTab.value === NOTICE_GROUP.NOTICE) return '暂无通知公告消息';
	if (activeTab.value === NOTICE_GROUP.WORKFLOW) return '暂无工作流消息';
	return '暂无系统消息';
});

/** messageId 可能重复为空，用组合键兜底 */
const itemKey = (item: NoticeItem) =>
	item.messageId != null ? String(item.messageId) : [item.category, item.timestamp, item.message].join(':');

const onClick = async (item: NoticeItem) => {
	if (item.messageId != null) {
		markMessageRead(userStore.userId, item.messageId);
		noticeStore.markRead(item.messageId);
	}
	if (item.path) {
		await router.push(item.path);
	}
};

const readAll = () => {
	const ids = newsList.value
		.map(item => item.messageId)
		.filter((id): id is string | number => id !== undefined && id !== null);
	markMessageReadBatch(userStore.userId, ids);
	noticeStore.markReadBatch(ids);
};
</script>

<style scoped>
.notice-box {
	display: flex;
	flex-direction: column;
	width: 340px;
	max-width: 92vw;
}

.notice-box__head {
	display: flex;
	align-items: center;
	justify-content: space-between;
	padding: 8px 12px 4px;
}

.notice-box__title {
	font-size: 14px;
	font-weight: 600;
	color: #1a2332;
}

.notice-box__tabs {
	border-bottom: 1px solid rgba(0, 0, 0, 0.06);
}

.notice-box__list {
	height: 320px;
}

.notice-box__empty {
	display: flex;
	flex-direction: column;
	align-items: center;
	justify-content: center;
	height: 240px;
	font-size: 13px;
	color: #9aa7b4;
}

.notice-item {
	display: flex;
	align-items: flex-start;
	gap: 10px;
	padding: 10px 12px;
	border-bottom: 1px solid rgba(0, 0, 0, 0.05);
	cursor: pointer;
	transition: background 0.16s ease;
}

.notice-item:hover {
	background: rgba(0, 0, 0, 0.03);
}

.notice-item__main {
	flex: 1;
	min-width: 0;
}

.notice-item__title {
	font-size: 13px;
	font-weight: 600;
	color: #1a2332;
}

.notice-item__message {
	margin-top: 2px;
	font-size: 12px;
	color: #5b6b7c;
	word-break: break-word;
}

.notice-item__content {
	margin-top: 4px;
	font-size: 12px;
	color: #9aa7b4;
	word-break: break-word;
}

.notice-item__time {
	margin-top: 4px;
	font-size: 11px;
	color: #b0bbc6;
}

:global(.body--dark) .notice-box__title,
:global(.body--dark) .notice-item__title {
	color: rgba(255, 255, 255, 0.92);
}

:global(.body--dark) .notice-item__message {
	color: rgba(255, 255, 255, 0.7);
}

:global(.body--dark) .notice-item:hover {
	background: rgba(255, 255, 255, 0.06);
}
</style>

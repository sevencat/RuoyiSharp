<template>
	<!-- 注意：401 是顶层路由（不在 Layout 内），不能用 q-page，否则 QPage 会因找不到 QLayout 报错并导致整个应用白屏 -->
	<div class="error-page">
		<div class="text-center">
			<div class="error-code">401</div>
			<div class="error-desc">抱歉，你没有访问该页面的权限</div>
			<q-btn class="q-mt-lg" color="primary" unelevated no-caps label="返回首页" to="/index" />
		</div>
	</div>
</template>

<script setup lang="ts"></script>

<style scoped>
.error-page {
	display: flex;
	align-items: center;
	justify-content: center;
	min-height: 100vh;
	background: #f5f7fa;
}

.error-code {
	font-size: 64px;
	font-weight: 700;
	color: var(--q-primary);
	line-height: 1.1;
}

.error-desc {
	margin-top: 8px;
	font-size: 15px;
	color: #6b7785;
}
</style>

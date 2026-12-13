<template>
	<div class="login-page" :class="{ 'login-page--dark': isDark }">
		<!-- 背景装饰 -->
		<div class="login-page__bg">
			<span class="blob blob--1" />
			<span class="blob blob--2" />
			<span class="blob blob--3" />
		</div>

		<div class="login-page__inner">
			<!-- 品牌区 -->
			<section class="login-brand">
				<div class="brand-logo">
					<img :src="appLogo" alt="logo" class="brand-logo__img" />
					<span class="brand-logo__text">{{ appShortTitle }}</span>
				</div>

				<h1 class="brand-title">{{ appTitle }}</h1>
				<p class="brand-desc">
					动态菜单、细粒度权限、多主题布局，一套可复用的管理工作台。
					<br />
					前端 Quasar + vxe-table + Element Plus 混合栈，后端零改动直连。
				</p>

				<div class="brand-keys">
					<div v-for="item in highlights" :key="item.label" class="brand-key">
						<q-icon :name="item.icon" size="15px" />
						<span>{{ item.label }}</span>
					</div>
				</div>

				<div class="brand-metrics">
					<div v-for="metric in metrics" :key="metric.label" class="brand-metric">
						<strong>{{ metric.value }}</strong>
						<span>{{ metric.label }}</span>
					</div>
				</div>
			</section>

			<!-- 登录卡 -->
			<q-card class="login-card" flat>
				<div class="login-card__head">
					<div class="login-card__title">登录</div>
					<span class="login-card__sub">使用当前账号体系进入工作台</span>
				</div>

				<q-form ref="loginFormRef" class="login-card__form" @submit.prevent="handleLogin">
					<q-input
						v-model="loginForm.username"
						label="用户名"
						placeholder="请输入用户名"
						outlined
						dense
						autocomplete="username"
						class="login-field"
						:rules="[(val: string) => !!val?.trim() || '请输入用户名']"
						lazy-rules
					>
						<template #prepend><q-icon name="person" size="18px" /></template>
					</q-input>

					<q-input
						v-model="loginForm.password"
						label="密码"
						placeholder="请输入密码"
						:type="showPassword ? 'text' : 'password'"
						outlined
						dense
						autocomplete="current-password"
						class="login-field"
						:rules="[(val: string) => !!val || '请输入密码']"
						lazy-rules
					>
						<template #prepend><q-icon name="lock" size="18px" /></template>
						<template #append>
							<q-icon
								:name="showPassword ? 'visibility_off' : 'visibility'"
								size="18px"
								class="cursor-pointer login-field__eye"
								@click="showPassword = !showPassword"
							/>
						</template>
					</q-input>

					<!-- 验证码：后端 captcha.enabled=false 时自动隐藏 -->
					<q-input
						v-if="captchaEnabled"
						v-model="loginForm.code"
						label="验证码"
						placeholder="请输入验证码"
						outlined
						dense
						maxlength="6"
						class="login-field"
						:rules="[(val: string) => !!val || '请输入验证码']"
						lazy-rules
					>
						<template #prepend><q-icon name="verified_user" size="18px" /></template>
						<template #append>
							<div class="captcha-box" @click="getCode">
								<img v-if="codeUrl" :src="codeUrl" class="captcha-box__img" alt="验证码" />
								<q-spinner v-else size="18px" />
							</div>
						</template>
					</q-input>

					<div class="login-options">
						<q-checkbox v-model="loginForm.rememberMe" label="记住用户名" dense class="login-options__remember" />
						<span class="login-options__hint">
							<q-icon name="lock" size="12px" />
							HTTPS 加密传输
						</span>
					</div>

					<q-btn
						type="submit"
						color="primary"
						class="login-submit"
						unelevated
						no-caps
						size="md"
						label="登 录"
						:loading="loading"
					/>
				</q-form>

				<!-- 演示账号：后端种子数据固定，方便首次体验 -->
				<div class="login-demo">
					<q-icon name="info" size="14px" />
					<span>演示账号</span>
					<code>admin / admin123</code>
					<q-btn flat dense size="sm" color="primary" no-caps label="填入" @click="fillDemoAccount" />
				</div>

				<div class="login-card__footer">
					Copyright © 2018-{{ currentYear }} All Rights Reserved.
				</div>
			</q-card>
		</div>
	</div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { Notify } from 'quasar';
import { to } from 'await-to-js';
import appLogo from '@/assets/logo/logo.svg';
import { getCodeImg } from '@/api/login';
import type { LoginData } from '@/api/types';
import { useSettingsStore } from '@/store/modules/settings';
import { useUserStore } from '@/store/modules/user';

const appTitle = import.meta.env.VITE_APP_TITLE || 'RuoyiSharp 后台管理系统';
const appShortTitle = import.meta.env.VITE_APP_LOGO_TITLE || 'RuoyiSharp';
const currentYear = new Date().getFullYear();

const highlights = [
	{ label: '动态菜单', icon: 'menu' },
	{ label: '细粒度权限', icon: 'key' },
	{ label: '多主题布局', icon: 'palette' },
	{ label: '深浅色主题', icon: 'contrast' }
];

const metrics = [
	{ label: '可访问菜单', value: '动态生成' },
	{ label: '权限控制', value: '按钮级' },
	{ label: '路由模式', value: 'hash' }
];

const userStore = useUserStore();
const settingsStore = useSettingsStore();
const router = useRouter();
const route = useRoute();

const isDark = computed(() => settingsStore.dark);

const loginFormRef = ref();
const showPassword = ref(false);
const loading = ref(false);
const captchaEnabled = ref(false);
const codeUrl = ref('');
const redirect = ref('/');

const loginForm = ref<LoginData>({
	username: '',
	password: '',
	rememberMe: false,
	code: '',
	uuid: ''
} as LoginData);

// 登录后回跳地址
redirect.value = route.query?.redirect ? decodeURIComponent(String(route.query.redirect)) : '/';

/** 获取验证码配置（后端关闭验证码时不渲染输入框） */
const getCode = async () => {
	const res = await getCodeImg();
	const { data } = res;
	captchaEnabled.value = data.captchaEnabled === undefined ? true : data.captchaEnabled;
	if (captchaEnabled.value) {
		loginForm.value.code = '';
		codeUrl.value = 'data:image/gif;base64,' + data.img;
		loginForm.value.uuid = data.uuid;
	}
};

const fillDemoAccount = () => {
	loginForm.value.username = 'admin';
	loginForm.value.password = 'admin123';
};

const handleLogin = async () => {
	loading.value = true;
	try {
		// 记住用户名（不保存密码，避免明文落盘）
		if (loginForm.value.rememberMe) {
			localStorage.setItem('username', String(loginForm.value.username));
			localStorage.setItem('rememberMe', 'true');
		} else {
			localStorage.removeItem('username');
			localStorage.removeItem('rememberMe');
		}

		const [err] = await to(userStore.login(loginForm.value));
		if (err) {
			// 请求层已弹出错误提示，这里只补刷验证码
			if (captchaEnabled.value) {
				await getCode();
			}
			return;
		}

		Notify.create({ type: 'positive', message: '登录成功', timeout: 1200 });
		await router.push(redirect.value || '/');
	} finally {
		loading.value = false;
	}
};

onMounted(() => {
	getCode();
	const username = localStorage.getItem('username');
	const rememberMe = localStorage.getItem('rememberMe');
	if (username) {
		loginForm.value.username = username;
		loginForm.value.rememberMe = rememberMe === 'true';
	} else {
		// 首次访问预填演示账号，减少上手成本
		fillDemoAccount();
	}
});
</script>

<style scoped>
.login-page {
	position: relative;
	display: flex;
	align-items: center;
	justify-content: center;
	min-height: 100vh;
	padding: 32px 24px;
	overflow: hidden;
	background: #eef2f7;
	transition: background 0.25s ease;
}

.login-page--dark {
	background: #10141a;
}

/* ---------------- 背景装饰 ---------------- */
.login-page__bg {
	position: absolute;
	inset: 0;
	overflow: hidden;
	pointer-events: none;
}

.blob {
	position: absolute;
	border-radius: 50%;
	filter: blur(70px);
	opacity: 0.55;
}

.blob--1 {
	width: 460px;
	height: 460px;
	left: -120px;
	top: -140px;
	background: rgba(25, 118, 210, 0.42);
}

.blob--2 {
	width: 420px;
	height: 420px;
	right: -110px;
	bottom: -130px;
	background: rgba(0, 172, 193, 0.34);
}

.blob--3 {
	width: 320px;
	height: 320px;
	right: 26%;
	top: 8%;
	background: rgba(124, 77, 255, 0.22);
}

.login-page--dark .blob {
	opacity: 0.3;
}

/* ---------------- 布局 ---------------- */
.login-page__inner {
	position: relative;
	display: flex;
	align-items: center;
	justify-content: center;
	gap: 72px;
	width: 100%;
	max-width: 1060px;
	flex-wrap: wrap;
}

/* ---------------- 品牌区 ---------------- */
.login-brand {
	flex: 1 1 340px;
	max-width: 470px;
}

.brand-logo {
	display: flex;
	align-items: center;
	gap: 10px;
}

.brand-logo__img {
	width: 34px;
	height: 34px;
	object-fit: contain;
}

.brand-logo__text {
	font-size: 15px;
	font-weight: 700;
	letter-spacing: 0.3px;
	color: #1a2332;
}

.login-page--dark .brand-logo__text {
	color: rgba(255, 255, 255, 0.92);
}

.brand-title {
	margin: 22px 0 0;
	font-size: 34px;
	line-height: 1.25;
	font-weight: 700;
	letter-spacing: -0.4px;
	color: #16202c;
}

.login-page--dark .brand-title {
	color: #fff;
}

.brand-desc {
	margin: 16px 0 0;
	color: #56657a;
	font-size: 14px;
	line-height: 1.95;
}

.login-page--dark .brand-desc {
	color: rgba(255, 255, 255, 0.62);
}

.brand-keys {
	display: flex;
	flex-wrap: wrap;
	gap: 8px;
	margin-top: 24px;
}

.brand-key {
	display: inline-flex;
	align-items: center;
	gap: 6px;
	padding: 6px 13px;
	border-radius: 8px;
	background: rgba(255, 255, 255, 0.85);
	color: #3d4d5c;
	font-size: 12.5px;
	box-shadow: 0 1px 3px rgba(15, 35, 60, 0.07);
	backdrop-filter: blur(4px);
}

.login-page--dark .brand-key {
	background: rgba(255, 255, 255, 0.08);
	color: rgba(255, 255, 255, 0.78);
	box-shadow: none;
}

.brand-metrics {
	display: flex;
	gap: 28px;
	margin-top: 30px;
	padding-top: 22px;
	border-top: 1px solid rgba(0, 0, 0, 0.08);
}

.login-page--dark .brand-metrics {
	border-top-color: rgba(255, 255, 255, 0.12);
}

.brand-metric {
	display: flex;
	flex-direction: column;
	gap: 3px;
}

.brand-metric strong {
	font-size: 17px;
	font-weight: 600;
	color: #16202c;
}

.brand-metric span {
	font-size: 12px;
	color: #8794a6;
}

.login-page--dark .brand-metric strong {
	color: #fff;
}

/* ---------------- 登录卡 ---------------- */
.login-card {
	width: 396px;
	max-width: 100%;
	padding: 34px 30px 22px;
	border-radius: 18px;
	background: #fff;
	box-shadow: 0 18px 50px rgba(15, 35, 60, 0.14);
	transition:
		background 0.25s ease,
		box-shadow 0.25s ease;
}

.login-page--dark .login-card {
	background: #1b2028;
	box-shadow: 0 18px 50px rgba(0, 0, 0, 0.5);
}

.login-card__head {
	margin-bottom: 22px;
}

.login-card__title {
	font-size: 23px;
	font-weight: 700;
	color: #16202c;
}

.login-page--dark .login-card__title {
	color: #fff;
}

.login-card__sub {
	display: block;
	margin-top: 6px;
	font-size: 13px;
	color: #8794a6;
}

.login-card__form {
	display: flex;
	flex-direction: column;
	gap: 4px;
}

.login-field {
	margin-bottom: 14px;
}

.login-field__eye {
	color: #8794a6;
}

.captcha-box {
	display: flex;
	align-items: center;
	justify-content: center;
	width: 96px;
	height: 34px;
	cursor: pointer;
	overflow: hidden;
	border-radius: 4px;
	background: rgba(0, 0, 0, 0.03);
}

.captcha-box__img {
	width: 100%;
	height: 100%;
	object-fit: cover;
}

.login-options {
	display: flex;
	align-items: center;
	justify-content: space-between;
	margin: 2px 0 18px;
}

.login-options__hint {
	display: inline-flex;
	align-items: center;
	gap: 4px;
	font-size: 12px;
	color: #9aa7b4;
}

.login-submit {
	height: 42px;
	font-size: 15px;
	font-weight: 500;
	letter-spacing: 2px;
	border-radius: 10px;
}

.login-demo {
	display: flex;
	align-items: center;
	gap: 6px;
	margin-top: 18px;
	padding: 8px 12px;
	border-radius: 8px;
	background: rgba(25, 118, 210, 0.07);
	font-size: 12px;
	color: #56657a;
}

.login-page--dark .login-demo {
	background: rgba(255, 255, 255, 0.06);
	color: rgba(255, 255, 255, 0.7);
}

.login-demo code {
	padding: 1px 6px;
	border-radius: 4px;
	background: rgba(0, 0, 0, 0.07);
	font-size: 12px;
}

.login-page--dark .login-demo code {
	background: rgba(255, 255, 255, 0.1);
}

.login-demo .q-btn {
	margin-left: auto;
}

.login-card__footer {
	margin-top: 18px;
	text-align: center;
	font-size: 11.5px;
	color: #b0bbc6;
}

/* ---------------- 响应式 ---------------- */
@media (max-width: 940px) {
	.login-brand {
		display: none;
	}

	.login-page__inner {
		gap: 0;
	}
}

@media (max-width: 420px) {
	.login-card {
		padding: 26px 20px 18px;
	}
}
</style>

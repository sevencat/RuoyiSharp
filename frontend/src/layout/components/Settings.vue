<template>
	<q-dialog v-model="showSettings" position="right" full-height>
		<q-card class="settings-drawer">
			<div class="settings-drawer__head">
				<span class="text-subtitle1 text-weight-medium">系统设置</span>
				<q-btn flat dense round icon="close" v-close-popup />
			</div>

			<q-scroll-area class="settings-drawer__body">
				<!-- 导航模式 -->
				<div class="settings-section">
					<div class="settings-section__title">菜单导航设置</div>
					<div class="nav-modes">
						<div
							v-for="mode in navModes"
							:key="mode.value"
							class="nav-mode"
							:class="{ 'nav-mode--active': navType === mode.value }"
							@click="handleNavType(mode.value)"
						>
							<q-icon :name="mode.icon" size="26px" />
							<span>{{ mode.label }}</span>
						</div>
					</div>
				</div>

				<!-- 主题风格 -->
				<div class="settings-section">
					<div class="settings-section__title">主题风格设置</div>
					<div class="theme-modes">
						<div
							v-for="item in sideThemes"
							:key="item.value"
							class="theme-mode"
							:class="{ 'theme-mode--active': sideTheme === item.value }"
							@click="handleTheme(item.value)"
						>
							<div class="theme-mode__preview" :class="item.previewClass" />
							<span>{{ item.label }}</span>
							<q-icon v-if="sideTheme === item.value" name="check_circle" size="16px" color="primary" />
						</div>
					</div>
				</div>

				<div class="settings-row">
					<span>主题颜色</span>
					<div class="settings-row__control">
						<div
							v-for="color in predefineColors"
							:key="color"
							class="color-dot"
							:class="{ 'color-dot--active': theme === color }"
							:style="{ background: color }"
							@click="themeChange(color)"
						/>
					</div>
				</div>

				<div class="settings-row">
					<span>深色模式</span>
					<q-toggle v-model="isDark" dense @update:model-value="toggleDark" />
				</div>

				<div class="settings-row">
					<span>页面圆角（{{ radiusBase }}px）</span>
					<q-slider
						v-model="radiusBase"
						:min="0"
						:max="32"
						:step="2"
						dense
						class="settings-row__slider"
						@update:model-value="radiusBaseChange"
					/>
				</div>

				<q-separator class="q-my-md" />

				<!-- 布局配置 -->
				<div class="settings-section__title">系统布局配置</div>

				<div v-for="item in layoutSwitches" :key="item.label" class="settings-row">
					<span>{{ item.label }}</span>
					<q-toggle
						v-model="settingsStore[item.key]"
						dense
						:disable="item.disabledWhenNoTags && !settingsStore.tagsView"
						@update:model-value="onLayoutSwitch(item.key)"
					/>
				</div>

				<q-separator class="q-my-md" />

				<div class="settings-actions">
					<q-btn color="primary" unelevated no-caps class="full-width" label="保存配置" @click="saveSetting" />
					<q-btn flat no-caps class="full-width q-mt-sm" label="重置配置" @click="resetSetting" />
				</div>
			</q-scroll-area>
		</q-card>
	</q-dialog>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue';
import { Dark, useQuasar } from 'quasar';
import { useAppStore } from '@/store/modules/app';
import { usePermissionStore } from '@/store/modules/permission';
import { useSettingsStore } from '@/store/modules/settings';
import { NavTypeEnum } from '@/enums/NavTypeEnum';
import { SideThemeEnum } from '@/enums/SideThemeEnum';
import modal from '@/plugins/modal';
import { useDynamicTitle } from '@/utils/dynamicTitle';
import { handleThemeStyle } from '@/utils/theme';

defineOptions({ name: 'Settings' });

const $q = useQuasar();
const appStore = useAppStore();
const settingsStore = useSettingsStore();
const permissionStore = usePermissionStore();

const showSettings = ref(false);
const theme = ref(settingsStore.theme);
const sideTheme = ref(settingsStore.sideTheme);
const navType = ref(settingsStore.navType);
const radiusBase = ref(settingsStore.radiusBase);
// 暗色状态跟随 settingsStore（useStorage 持久化），刷新后不会丢失
const isDark = computed({
	get: () => settingsStore.dark,
	set: value => {
		settingsStore.dark = value;
	}
});

const predefineColors = ref(['#409EFF', '#ff4500', '#ff8c00', '#ffd700', '#90ee90', '#00ced1', '#1e90ff', '#c71585']);

const navModes = [
	{ value: NavTypeEnum.LEFT, label: '左侧菜单', icon: 'view_sidebar' },
	{ value: NavTypeEnum.MIX, label: '混合菜单', icon: 'vertical_split' },
	{ value: NavTypeEnum.TOP, label: '顶部菜单', icon: 'view_headline' }
];

const sideThemes = [
	{ value: SideThemeEnum.DARK, label: '深色侧栏', previewClass: 'theme-mode__preview--dark' },
	{ value: SideThemeEnum.LIGHT, label: '浅色侧栏', previewClass: 'theme-mode__preview--light' }
];

const layoutSwitches = [
	{ label: '开启 Tags-Views', key: 'tagsView', disabledWhenNoTags: false },
	{ label: '持久化标签页', key: 'tagsViewPersist', disabledWhenNoTags: true },
	{ label: '显示页签图标', key: 'tagsIcon', disabledWhenNoTags: true },
	{ label: '固定 Header', key: 'fixedHeader', disabledWhenNoTags: false },
	{ label: '显示侧边栏 Logo', key: 'sidebarLogo', disabledWhenNoTags: false },
	{ label: '动态标题', key: 'dynamicTitle', disabledWhenNoTags: false },
	{ label: '表格全高内部滚动', key: 'fullHeightTable', disabledWhenNoTags: false }
] as const;

/**
 * 暗色模式
 *
 * 本项目 Quasar 与 Element Plus 共存，必须同时切换两套开关：
 * - Quasar：Dark.set(true) 会加 body--dark 并切换 --q-* 颜色变量；
 * - Element Plus：需要 html.dark 类（其 dark/css-vars.css 依赖该选择器）。
 * 只切其中一个会出现「Quasar 组件变暗、EP 表单仍是白底」的割裂现象。
 */
const applyDark = (value: boolean) => {
	Dark.set(value);
	settingsStore.dark = value;
	if (value) {
		document.documentElement.classList.add('dark');
		settingsStore.sideTheme = SideThemeEnum.DARK;
	} else {
		document.documentElement.classList.remove('dark');
		settingsStore.sideTheme = sideTheme.value;
	}
};

const toggleDark = (value: boolean) => {
	applyDark(value);
};

// 匹配菜单颜色
watch(isDark, value => {
	if (value) {
		settingsStore.sideTheme = SideThemeEnum.DARK;
	} else {
		settingsStore.sideTheme = sideTheme.value;
	}
});

/** 导航模式联动侧边栏与菜单数据 */
watch(
	navType,
	val => {
		if (val === NavTypeEnum.TOP) {
			appStore.toggleSideBarHide(true);
			permissionStore.setSidebarRouters(permissionStore.defaultRoutes as any);
		} else if (val === NavTypeEnum.LEFT) {
			appStore.toggleSideBarHide(false);
			permissionStore.setSidebarRouters(permissionStore.defaultRoutes as any);
		} else if (val === NavTypeEnum.MIX) {
			appStore.toggleSideBarHide(false);
		}
	},
	{ immediate: true }
);

const handleNavType = (val: NavTypeEnum) => {
	settingsStore.navType = val;
	navType.value = val;
};

const themeChange = (val: string) => {
	theme.value = val;
	settingsStore.theme = val;
	// 同时更新 --el-color-primary 与 --q-primary（见 utils/theme.ts）
	handleThemeStyle(val);
};

const radiusBaseChange = (val: number) => {
	settingsStore.radiusBase = val;
	document.documentElement.style.setProperty('--app-radius-base', `${val}px`);
};

const handleTheme = (val: string) => {
	sideTheme.value = val;
	if (isDark.value && val === SideThemeEnum.LIGHT) {
		// 暗黑模式下侧栏保持深色
		settingsStore.sideTheme = SideThemeEnum.DARK;
		return;
	}
	settingsStore.sideTheme = val;
};

const onLayoutSwitch = (key: string) => {
	if (key === 'dynamicTitle') {
		useDynamicTitle();
	}
	if (key === 'tagsView' && !settingsStore.tagsView) {
		// 关闭 TagsView 时同步关闭其子项，避免出现无效配置
		settingsStore.tagsViewPersist = false;
		settingsStore.tagsIcon = false;
	}
};

/** 保存：settingsStore 本身已通过 useStorage 持久化，这里额外清理无用缓存 */
const saveSetting = () => {
	modal.loading('正在保存到本地，请稍候...');
	if (!settingsStore.tagsViewPersist) {
		localStorage.removeItem('tags-view-visited');
	}
	setTimeout(() => {
		modal.closeLoading();
		modal.msgSuccess('配置已保存');
	}, 600);
};

const resetSetting = () => {
	modal.loading('正在清除设置缓存并刷新，请稍候...');
	localStorage.removeItem('tags-view-visited');
	localStorage.removeItem('layout-setting');
	setTimeout(() => window.location.reload(), 800);
};

const openSetting = () => {
	showSettings.value = true;
};

onMounted(() => {
	radiusBaseChange(settingsStore.radiusBase);
	// 恢复持久化的暗色偏好（settings store 用 useStorage 存 layout-setting）
	applyDark(settingsStore.dark);
});

defineExpose({ openSetting });
</script>

<style scoped>
.settings-drawer {
	width: 340px;
	max-width: 92vw;
	display: flex;
	flex-direction: column;
}

.settings-drawer__head {
	display: flex;
	align-items: center;
	justify-content: space-between;
	padding: 12px 16px;
	border-bottom: 1px solid rgba(0, 0, 0, 0.07);
	flex-shrink: 0;
}

.settings-drawer__body {
	flex: 1;
	min-height: 0;
	padding: 16px;
}

.settings-section {
	margin-bottom: 18px;
}

.settings-section__title {
	margin-bottom: 10px;
	font-size: 13px;
	font-weight: 600;
	color: #33445a;
}

.nav-modes {
	display: grid;
	grid-template-columns: repeat(3, 1fr);
	gap: 8px;
}

.nav-mode {
	display: flex;
	flex-direction: column;
	align-items: center;
	gap: 6px;
	padding: 12px 4px;
	border: 1px solid rgba(0, 0, 0, 0.08);
	border-radius: 8px;
	color: #6b7785;
	font-size: 12px;
	cursor: pointer;
	transition: all 0.18s ease;
}

.nav-mode:hover {
	border-color: var(--q-primary);
	color: var(--q-primary);
}

.nav-mode--active {
	border-color: var(--q-primary);
	background: color-mix(in srgb, var(--q-primary) 10%, #fff);
	color: var(--q-primary);
}

.theme-modes {
	display: grid;
	grid-template-columns: repeat(2, 1fr);
	gap: 8px;
}

.theme-mode {
	display: flex;
	align-items: center;
	gap: 8px;
	padding: 8px;
	border: 1px solid rgba(0, 0, 0, 0.08);
	border-radius: 8px;
	font-size: 12px;
	color: #6b7785;
	cursor: pointer;
}

.theme-mode--active {
	border-color: var(--q-primary);
	color: var(--q-primary);
}

.theme-mode__preview {
	width: 32px;
	height: 22px;
	border-radius: 4px;
	flex-shrink: 0;
}

.theme-mode__preview--dark {
	background: linear-gradient(90deg, #1f2d3d 40%, #eef1f5 40%);
}

.theme-mode__preview--light {
	background: linear-gradient(90deg, #ffffff 40%, #eef1f5 40%);
	border: 1px solid rgba(0, 0, 0, 0.08);
}

.settings-row {
	display: flex;
	align-items: center;
	justify-content: space-between;
	gap: 12px;
	padding: 9px 0;
	font-size: 13px;
	color: #33445a;
}

.settings-row__control {
	display: flex;
	align-items: center;
	gap: 6px;
	flex-wrap: wrap;
	justify-content: flex-end;
	max-width: 180px;
}

.settings-row__slider {
	width: 140px;
}

.color-dot {
	width: 18px;
	height: 18px;
	border-radius: 50%;
	cursor: pointer;
	border: 2px solid transparent;
	box-shadow: 0 0 0 1px rgba(0, 0, 0, 0.08);
}

.color-dot--active {
	border-color: #fff;
	box-shadow: 0 0 0 2px var(--q-primary);
}

.settings-actions {
	padding-top: 4px;
}
</style>

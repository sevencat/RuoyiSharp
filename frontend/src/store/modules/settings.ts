import { useStorage } from '@vueuse/core';
import { defineStore } from 'pinia';
import { ref, watch } from 'vue';
import { NavTypeEnum } from '@/enums/NavTypeEnum';
import defaultSettings from '@/settings';
import { useDynamicTitle } from '@/utils/dynamicTitle';

export const useSettingsStore = defineStore('setting', () => {
	const storageSetting = useStorage<LayoutSetting>('layout-setting', {
		tagsView: defaultSettings.tagsView,
		tagsViewPersist: defaultSettings.tagsViewPersist,
		tagsIcon: defaultSettings.tagsIcon,
		fixedHeader: defaultSettings.fixedHeader,
		sidebarLogo: defaultSettings.sidebarLogo,
		dynamicTitle: defaultSettings.dynamicTitle,
		sideTheme: defaultSettings.sideTheme,
		theme: defaultSettings.theme,
		navType: defaultSettings.navType,
		radiusBase: defaultSettings.radiusBase,
		fullHeightTable: defaultSettings.fullHeightTable
	});
	const title = ref<string>(defaultSettings.title);
	const theme = ref<string>(storageSetting.value.theme || defaultSettings.theme);
	const sideTheme = ref<string>(storageSetting.value.sideTheme || defaultSettings.sideTheme);
	const showSettings = ref<boolean>(defaultSettings.showSettings);
	const tagsView = ref<boolean>(storageSetting.value.tagsView);
	const tagsViewPersist = ref<boolean>(storageSetting.value.tagsViewPersist);
	const tagsIcon = ref<boolean>(storageSetting.value.tagsIcon);
	const fixedHeader = ref<boolean>(storageSetting.value.fixedHeader);
	const sidebarLogo = ref<boolean>(storageSetting.value.sidebarLogo);
	const dynamicTitle = ref<boolean>(storageSetting.value.dynamicTitle);
	const animationEnable = ref<boolean>(defaultSettings.animationEnable);
	// dark 未在 LayoutSetting 类型里声明，但需要持久化，这里用宽松读取
	const dark = ref<boolean>((storageSetting.value as any).dark ?? defaultSettings.dark);
	const navType = ref<NavTypeEnum>(storageSetting.value.navType || NavTypeEnum.LEFT);
	const radiusBase = ref<number>(storageSetting.value.radiusBase ?? defaultSettings.radiusBase);
	const fullHeightTable = ref<boolean>(storageSetting.value.fullHeightTable ?? defaultSettings.fullHeightTable);

	/**
	 * 把内存状态回写到 localStorage
	 *
	 * 原实现里 theme / sideTheme / dark 只是普通 ref，改完刷新即丢失
	 * （只有 tagsView 等少数几项通过布局抽屉手动保存过），这里统一做双向同步。
	 */
	const persist = () => {
		storageSetting.value = {
			...storageSetting.value,
			theme: theme.value,
			sideTheme: sideTheme.value,
			tagsView: tagsView.value,
			tagsViewPersist: tagsViewPersist.value,
			tagsIcon: tagsIcon.value,
			fixedHeader: fixedHeader.value,
			sidebarLogo: sidebarLogo.value,
			dynamicTitle: dynamicTitle.value,
			navType: navType.value,
			radiusBase: radiusBase.value,
			fullHeightTable: fullHeightTable.value,
			...( { dark: dark.value } as any)
		} as LayoutSetting;
	};

	watch(
		[
			theme,
			sideTheme,
			tagsView,
			tagsViewPersist,
			tagsIcon,
			fixedHeader,
			sidebarLogo,
			dynamicTitle,
			navType,
			radiusBase,
			fullHeightTable,
			dark
		],
		persist
	);

	const setTitle = (value: string) => {
		title.value = value;
		useDynamicTitle();
	};
	return {
		title,
		theme,
		sideTheme,
		showSettings,
		tagsView,
		tagsViewPersist,
		tagsIcon,
		fixedHeader,
		sidebarLogo,
		dynamicTitle,
		animationEnable,
		dark,
		navType,
		radiusBase,
		fullHeightTable,
		setTitle
	};
});

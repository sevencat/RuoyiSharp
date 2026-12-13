/**
 * 主题样式处理
 *
 * 本项目 Quasar 与 Element Plus 共存，切换主色时必须同时更新两套 CSS 变量：
 * - Element Plus：`--el-color-primary` 及其 light/dark 梯度（表单/弹窗/树继续用 EP）
 * - Quasar：`--q-primary` 及其 light/dark 梯度（QBtn/QTable/QMenu 等）
 *
 * Quasar 的色阶命名是 --q-primary、--q-primary-<n>（1..14 由浅到深，
 * 其中 7 为主色、8/9/10 为深色态）。这里按 EP 的 light/dark 语义映射到最接近的档位，
 * 保证两套组件在视觉上不脱节。
 */
export const handleThemeStyle = (theme: string) => {
	const root = document.documentElement;

	// ---- Element Plus ----
	root.style.setProperty('--el-color-primary', theme);
	for (let i = 1; i <= 9; i++) {
		root.style.setProperty(`--el-color-primary-light-${i}`, getLightColor(theme, i / 10));
	}
	for (let i = 1; i <= 9; i++) {
		root.style.setProperty(`--el-color-primary-dark-${i}`, getDarkColor(theme, i / 10));
	}

	// ---- Quasar ----
	root.style.setProperty('--q-primary', theme);
	// Quasar 的 -1 ~ -6 是逐步变浅，-8/-9/-10 是逐步变深
	for (let i = 1; i <= 9; i++) {
		root.style.setProperty(`--q-primary-${i}`, getLightColor(theme, (10 - i) / 10));
	}
	// 让 UnoCSS 里的 bg-primary/text-primary（绑定 --q-primary）同步
	root.style.setProperty('--q-primary', theme);
};

// hex颜色转rgb颜色
export const hexToRgb = (str: string): string[] => {
	str = str.replace('#', '');
	const hexs = str.match(/../g);
	for (let i = 0; i < 3; i++) {
		if (hexs) {
			hexs[i] = String(parseInt(hexs[i], 16));
		}
	}
	return hexs ? hexs : [];
};

// rgb颜色转Hex颜色
export const rgbToHex = (r: string, g: string, b: string) => {
	const hexs = [Number(r).toString(16), Number(g).toString(16), Number(b).toString(16)];
	for (let i = 0; i < 3; i++) {
		if (hexs[i].length == 1) {
			hexs[i] = `0${hexs[i]}`;
		}
	}
	return `#${hexs.join('')}`;
};

// 变浅颜色值
export const getLightColor = (color: string, level: number) => {
	const rgb = hexToRgb(color);
	for (let i = 0; i < 3; i++) {
		const s = (255 - Number(rgb[i])) * level + Number(rgb[i]);
		rgb[i] = String(Math.floor(s));
	}
	return rgbToHex(rgb[0], rgb[1], rgb[2]);
};

// 变深颜色值
export const getDarkColor = (color: string, level: number) => {
	const rgb = hexToRgb(color);
	for (let i = 0; i < 3; i++) {
		rgb[i] = String(Math.floor(Number(rgb[i]) * (1 - level)));
	}
	return rgbToHex(rgb[0], rgb[1], rgb[2]);
};

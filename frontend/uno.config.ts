import {
	defineConfig,
	presetAttributify,
	presetWind3,
	transformerDirectives,
	transformerVariantGroup
} from 'unocss';

/**
 * UnoCSS 配置
 *
 * 说明：主题色直接绑定 Quasar 的 CSS 变量，这样在设置抽屉里切换主色时，
 * UnoCSS 的 `text-primary` / `bg-primary` 工具类会自动跟随，无需重新生成样式。
 */
export default defineConfig({
	theme: {
		colors: {
			primary: 'var(--q-primary)',
			secondary: 'var(--q-secondary)',
			accent: 'var(--q-accent)',
			positive: 'var(--q-positive)',
			negative: 'var(--q-negative)',
			warning: 'var(--q-warning)',
			info: 'var(--q-info)'
		}
	},
	shortcuts: {
		'page-pad': 'p-4'
	},
	presets: [presetWind3(), presetAttributify()],
	transformers: [transformerDirectives(), transformerVariantGroup()]
});

import { fileURLToPath, URL } from 'node:url';
import autoprefixer from 'autoprefixer';
import { quasar, transformAssetUrls } from '@quasar/vite-plugin';
import vue from '@vitejs/plugin-vue';
import UnoCSS from 'unocss/vite';
import AutoImport from 'unplugin-auto-import/vite';
import Components from 'unplugin-vue-components/vite';
import { ElementPlusResolver } from 'unplugin-vue-components/resolvers';
import { createSvgIconsPlugin } from 'vite-plugin-svg-icons-ng';
import { defineConfig, loadEnv } from 'vite';

export default defineConfig(({ mode }) => {
	const env = loadEnv(mode, process.cwd());
	const baseApi = env.VITE_APP_BASE_API || '/api';

	return {
		// hash 路由下 base 只影响静态资源前缀，不影响页面路径
		base: env.VITE_APP_CONTEXT_PATH || '/',
		resolve: {
			alias: {
				'@': fileURLToPath(new URL('./src', import.meta.url))
			},
			extensions: ['.mjs', '.js', '.ts', '.jsx', '.tsx', '.json', '.vue']
		},
		plugins: [
			vue({ template: { transformAssetUrls } }),
			UnoCSS(),
			AutoImport({
				// 自动导入 Vue / 组合式函数
				imports: ['vue', 'vue-router', '@vueuse/core', 'pinia'],
				// ElMessage / ElMessageBox 等函数式 API 自动导入（样式全局引入一次）
				resolvers: [ElementPlusResolver({ importStyle: false })],
				vueTemplate: true,
				dts: 'src/types/auto-imports.d.ts'
			}),
			Components({
				// Element Plus 组件按需注册；样式由 src/css/app.scss 全量引入
				resolvers: [ElementPlusResolver({ importStyle: false })],
				dts: 'src/types/components.d.ts'
			}),
			// @quasar/vite-plugin：负责 Quasar 组件/指令的按需编译与资源 URL 转换
			quasar(),
			// 项目自带 99 个业务图标，通过 <svg-icon icon-class="xxx" /> 使用
			createSvgIconsPlugin({
				iconDirs: [fileURLToPath(new URL('./src/assets/icons/svg', import.meta.url))],
				symbolId: 'icon-[dir]-[name]'
			})
		],
		build: {
			chunkSizeWarningLimit: 1500
		},
		server: {
			host: '0.0.0.0',
			port: Number(env.VITE_APP_PORT) || 9000,
			open: false,
			proxy: {
				// 上传文件访问前缀（后端把 oss:root 挂在 /upload），开发期同样代理到后端
				'/upload': {
					target: env.VITE_APP_PROXY_TARGET || 'http://localhost:7050',
					changeOrigin: true
				},
				// 后端 ruoc.admin 监听 http://localhost:7050，控制器路由带 /api 前缀，
				// 因此 target 指向 /api 并剥掉前端前缀，最终请求形如 http://localhost:7050/api/system/user
				[baseApi]: {
					target: `${env.VITE_APP_PROXY_TARGET || 'http://localhost:7050'}/api`,
					changeOrigin: true,
					ws: true,
					rewrite: path => path.replace(new RegExp('^' + baseApi), '')
				}
			}
		},
		css: {
			postcss: {
				plugins: [autoprefixer()]
			}
		}
	};
});

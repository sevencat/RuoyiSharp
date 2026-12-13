import { createApp } from 'vue';
import { Dark, Dialog, Loading, Notify, QSpinnerDots, Quasar } from 'quasar';
import langZh from 'quasar/lang/zh-CN';

// Quasar 全量样式（预编译版，避免 sass 编译 Quasar 源码带来的弃用警告）
import 'quasar/dist/quasar.css';
// 图标字体：Material Icons（Quasar 默认 icon set，约 130KB）
// 注意：不要引入 material-symbols-outlined，其全量字体接近 4MB；
// 业务图标统一走项目自带的 svg-icon（src/assets/icons/svg，99 个）。
import '@quasar/extras/material-icons/material-icons.css';

// Element Plus 全量样式：表单/弹窗/树/上传等组件继续使用 EP，
// 组件由 unplugin-vue-components 按需注册，样式在这里统一引入一次。
import 'element-plus/dist/index.css';
import 'element-plus/theme-chalk/dark/css-vars.css';

// vxe-table：数据表格主库（表格量最大，统一用 vxe 以获得原生全高滚动、树表、多选、列显隐）
import VxeUIAll from 'vxe-pc-ui';
import { VxeUI } from 'vxe-pc-ui';
import VxeUITable from 'vxe-table';
import 'vxe-pc-ui/lib/style.css';
import 'vxe-table/lib/style.css';

import 'virtual:uno.css';
import '@/css/app.scss';

import App from './App.vue';
import directive from './directive';
import './permission';
import router from './router';
import store from './store';
import { setLanguageResolver } from './utils/request';

// vxe 的弹层（列筛选、下拉等）z-index 需高于 Element Plus 的 dialog（2000+）
VxeUI.setConfig({
	zIndex: 999999
});

// 请求头 Content-Language 与 i18n 语言保持一致（lang 模块未接入时取浏览器默认 zh_CN）
setLanguageResolver(() => (localStorage.getItem('language') as string) || 'zh_CN');

const app = createApp(App);

app.use(Quasar, {
	plugins: {
		Notify,
		Dialog,
		Loading,
		Dark
	},
	config: {
		dark: false,
		notify: {
			position: 'top-right',
			timeout: 3000,
			progress: true
		},
		loading: {
			spinner: QSpinnerDots,
			message: '加载中…'
		}
	},
	lang: langZh
});

app.use(store);
app.use(router);
app.use(VxeUIAll);
app.use(VxeUITable);
directive(app);

app.mount('#app');

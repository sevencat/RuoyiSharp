/**
 * 收集 src/assets/icons/svg 下所有图标名，供图标选择器展示。
 * 图标通过 vite-plugin-svg-icons-ng 打包为 symbol，名称为文件名。
 */
const icons: string[] = [];
const modules = import.meta.glob('../../assets/icons/svg/*.svg');
for (const path in modules) {
	const name = path.split('assets/icons/svg/')[1].split('.svg')[0];
	if (name) {
		icons.push(name);
	}
}
icons.sort();

export default icons;

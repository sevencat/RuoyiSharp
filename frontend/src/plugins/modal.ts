import { Dialog, Loading, Notify } from 'quasar';

/**
 * 全局消息 / 确认 / 遮罩 统一封装
 *
 * 与 Element Plus 版保持同名同语义，便于页面代码原样迁移：
 * 页面里写的 `modal.msgSuccess(...)`、`modal.confirm(...)` 不需要改。
 */
export default {
	// 消息提示
	msg(content: any) {
		Notify.create({ type: 'info', message: String(content), timeout: 3000 });
	},
	// 错误消息
	msgError(content: any) {
		Notify.create({ type: 'negative', message: String(content), timeout: 4000 });
	},
	// 成功消息
	msgSuccess(content: any) {
		Notify.create({ type: 'positive', message: String(content), timeout: 3000 });
	},
	// 警告消息
	msgWarning(content: any) {
		Notify.create({ type: 'warning', message: String(content), timeout: 3500 });
	},
	// 弹出提示
	alert(content: any) {
		return Dialog.create({
			title: '系统提示',
			message: String(content),
			ok: { label: '确定', color: 'primary', unelevated: true, noCaps: true }
		});
	},
	// 错误提示
	alertError(content: any) {
		return Dialog.create({
			title: '系统提示',
			message: String(content),
			ok: { label: '确定', color: 'negative', unelevated: true, noCaps: true }
		});
	},
	// 成功提示
	alertSuccess(content: any) {
		return Dialog.create({
			title: '系统提示',
			message: String(content),
			ok: { label: '确定', color: 'positive', unelevated: true, noCaps: true }
		});
	},
	// 警告提示
	alertWarning(content: any) {
		return Dialog.create({
			title: '系统提示',
			message: String(content),
			ok: { label: '确定', color: 'warning', unelevated: true, noCaps: true }
		});
	},
	// 通知提示
	notify(content: any) {
		Notify.create({ type: 'info', message: String(content), timeout: 4500 });
	},
	// 错误通知
	notifyError(content: any) {
		Notify.create({ type: 'negative', message: String(content), timeout: 4500 });
	},
	// 成功通知
	notifySuccess(content: any) {
		Notify.create({ type: 'positive', message: String(content), timeout: 4500 });
	},
	// 警告通知
	notifyWarning(content: any) {
		Notify.create({ type: 'warning', message: String(content), timeout: 4500 });
	},
	/**
	 * 确认窗体
	 *
	 * 返回值与 ElMessageBox.confirm 对齐：确认 resolve，取消 reject（reject 值是 'cancel'）。
	 * 页面里的 `.then(() => ...).catch(() => {})` 写法无需修改。
	 */
	confirm(content: any): Promise<void> {
		return new Promise<void>((resolve, reject) => {
			Dialog.create({
				title: '系统提示',
				message: String(content),
				cancel: { label: '取消', flat: true, noCaps: true, color: 'grey-7' },
				ok: { label: '确定', color: 'primary', unelevated: true, noCaps: true },
				persistent: true
			})
				.onOk(() => resolve())
				.onCancel(() => reject('cancel'))
				.onDismiss(() => reject('cancel'));
		});
	},
	/**
	 * 提交内容
	 *
	 * 返回 { value }，与 ElMessageBox.prompt 的 MessageBoxData 形状对齐。
	 */
	prompt(content: any): Promise<{ value: string }> {
		return new Promise((resolve, reject) => {
			Dialog.create({
				title: '系统提示',
				message: String(content),
				prompt: {
					model: '',
					type: 'text',
					outlined: true,
					autofocus: true
				},
				cancel: { label: '取消', flat: true, noCaps: true, color: 'grey-7' },
				ok: { label: '确定', color: 'primary', unelevated: true, noCaps: true },
				persistent: true
			})
				.onOk((value: string) => resolve({ value }))
				.onCancel(() => reject('cancel'))
				.onDismiss(() => reject('cancel'));
		});
	},
	// 打开遮罩层
	loading(content: string) {
		Loading.show({
			message: content || '加载中…',
			backgroundColor: 'rgba(0, 0, 0, 0.45)'
		});
	},
	// 关闭遮罩层
	closeLoading() {
		Loading.hide();
	}
};

import type { LoadingInstance } from 'element-plus';
import axiosModule from 'axios';
import { listByIds } from '@/api/system/oss';
import type { OssVO } from '@/api/system/oss/types';
import errorCode from '@/utils/errorCode';
import { extractErrorMessage, globalHeaders } from '@/utils/request';
import { blobValidate } from '@/utils/ruoyi';
import { saveBlob } from '@/utils/save';

const axios = axiosModule as any;
const baseURL = import.meta.env.VITE_APP_BASE_API;
let downloadLoadingInstance: LoadingInstance | undefined;
export default {
	/**
	 * 下载 OSS 文件
	 *
	 * 后端保存文件后返回的就是可直连地址，下载接口只做 302 跳转、不再给 download-filename 响应头，
	 * 所以这里优先用记录里的 url 直接取流，并按 originalName 保存；只拿到 ossId 时再回查一次记录。
	 */
	async oss(file: Partial<OssVO> | string | number) {
		downloadLoadingInstance = ElLoading.service({
			text: '正在下载数据，请稍候',
			background: 'rgba(0, 0, 0, 0.7)'
		});
		try {
			const oss = await this.resolveOss(file);
			if (!oss?.url) {
				ElMessage.error('文件不存在或没有可下载的地址');
				return;
			}
			const res = await axios({
				method: 'get',
				url: oss.url,
				responseType: 'blob'
			});
			const blob = new Blob([res.data], { type: res.headers['content-type'] || 'application/octet-stream' });
			saveBlob(blob, oss.originalName || String(oss.ossId));
		} catch (r) {
			console.error(r);
			const errMsg = await extractErrorMessage(r);
			ElMessage.error(errMsg || '下载文件出现错误，请联系管理员！');
		} finally {
			downloadLoadingInstance?.close();
		}
	},
	/** 下载信息补全：只有 ossId 时回查 OSS 记录拿 url 与原始文件名 */
	async resolveOss(file: Partial<OssVO> | string | number): Promise<Partial<OssVO>> {
		if (typeof file !== 'string' && typeof file !== 'number') {
			return file;
		}
		const res = await listByIds(file);
		return res.data?.[0] || {};
	},
	async zip(url: string, name: string) {
		url = baseURL + url;
		downloadLoadingInstance = ElLoading.service({
			text: '正在下载数据，请稍候',
			background: 'rgba(0, 0, 0, 0.7)'
		});
		try {
			const res = await axios({
				method: 'get',
				url: url,
				responseType: 'blob',
				headers: globalHeaders()
			});
			const isBlob = blobValidate(res.data);
			if (isBlob) {
				const blob = new Blob([res.data], { type: 'application/zip' });
				saveBlob(blob, name);
			} else {
				this.printErrMsg(res.data);
			}
			downloadLoadingInstance?.close();
		} catch (r) {
			console.error(r);
			const errMsg = await extractErrorMessage(r);
			ElMessage.error(errMsg || '下载文件出现错误，请联系管理员！');
			downloadLoadingInstance?.close();
		}
	},
	async printErrMsg(data: any) {
		const resText = await data.text();
		const rspObj = JSON.parse(resText);
		const errMsg = errorCode[rspObj.code] || rspObj.msg || errorCode['default'];
		ElMessage.error(errMsg);
	}
};

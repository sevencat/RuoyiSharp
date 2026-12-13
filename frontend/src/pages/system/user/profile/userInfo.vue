<template>
	<el-form ref="userRef" :model="userForm" :rules="rules" label-width="82px" class="profile-form">
		<el-form-item label="用户昵称" prop="nickName">
			<el-input v-model="userForm.nickName" maxlength="30" />
		</el-form-item>
		<el-form-item label="手机号码" prop="phoneNumber">
			<el-input v-model="userForm.phoneNumber" maxlength="11" />
		</el-form-item>
		<el-form-item label="邮箱" prop="email">
			<el-input v-model="userForm.email" maxlength="50" />
		</el-form-item>
		<el-form-item label="性别">
			<el-radio-group v-model="userForm.gender">
				<el-radio v-for="dict in sys_user_gender" :key="dict.value" :value="dict.value">
					{{ dict.label }}
				</el-radio>
			</el-radio-group>
		</el-form-item>
		<el-form-item class="profile-form__actions">
			<q-btn color="primary" unelevated no-caps label="保存" @click="submit" />
			<q-btn flat no-caps label="关闭" @click="close" />
		</el-form-item>
	</el-form>
</template>

<script setup lang="ts">
import { computed, ref, toRefs } from 'vue';
import { updateUserProfile } from '@/api/system/user';
import type { UserProfileForm } from '@/api/system/user/types';
import modal from '@/plugins/modal';
import { useUserStore } from '@/store/modules/user';
import { useDict } from '@/utils/dict';

defineOptions({ name: 'UserInfo' });

const { sys_user_gender } = toRefs<any>(useDict('sys_user_gender'));

const props = defineProps<{ user: any }>();

const userStore = useUserStore();
const userForm = computed(() => props.user);
const userRef = ref<ElFormInstance>();

const rules: ElFormRules = {
	nickName: [{ required: true, message: '用户昵称不能为空', trigger: 'blur' }],
	email: [
		{ required: true, message: '邮箱地址不能为空', trigger: 'blur' },
		{ type: 'email', message: '请输入正确的邮箱地址', trigger: ['blur', 'change'] }
	],
	phoneNumber: [
		{ required: true, message: '手机号码不能为空', trigger: 'blur' },
		{ pattern: /^1[3456789][0-9]\d{8}$/, message: '请输入正确的手机号码', trigger: 'blur' }
	]
};

/** 保存 */
const submit = () => {
	userRef.value?.validate(async (valid: boolean) => {
		if (!valid) return;
		const profile: UserProfileForm = {
			nickName: props.user.nickName,
			phoneNumber: props.user.phoneNumber,
			email: props.user.email,
			gender: props.user.gender
		};
		await updateUserProfile(profile);
		// 同步 pinia：顶栏昵称依赖 store，不回写会出现「保存成功但界面不变」
		userStore.nickname = profile.nickName;
		modal.msgSuccess('修改成功');
	});
};

const close = () => {
	window.location.hash = '#/index';
};
</script>

<style scoped>
.profile-form {
	max-width: 520px;
}
</style>

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || 'https://localhost:7001/api';
let accessToken = null;
export function setAccessToken(token) { accessToken = token || null; }
export function clearAccessToken() { accessToken = null; }

export async function apiRequest(path, options = {}) {
  const headers = new Headers(options.headers || {});
  if (options.body && !(options.body instanceof FormData)) headers.set('Content-Type', 'application/json');
  if (accessToken) headers.set('Authorization', `Bearer ${accessToken}`);
  let response;
  try {
    response = await fetch(`${API_BASE_URL}${path}`, { ...options, headers });
  } catch {
    throw new Error('ارتباط با سرور برقرار نشد. ابتدا ASP.NET Core API را اجرا کنید.');
  }
  if (response.status === 204) return null;
  const contentType = response.headers.get('content-type') || '';
  const payload = contentType.includes('application/json') ? await response.json() : await response.text();
  if (!response.ok) {
    const message = payload?.message || payload?.title || `خطای سرور (${response.status})`;
    throw new Error(message);
  }
  return payload;
}

export const authApi = {
  login: (email, password) => apiRequest('/auth/login', { method: 'POST', body: JSON.stringify({ email, password }) }),
  refresh: (refreshToken) => apiRequest('/auth/refresh', { method: 'POST', body: JSON.stringify({ refreshToken }) }),
  me: () => apiRequest('/auth/me'),
  logout: (refreshToken) => apiRequest('/auth/logout', { method: 'POST', body: JSON.stringify({ refreshToken }) }),
};
export const lettersApi = {
  list: (params = {}) => apiRequest(`/letters?${new URLSearchParams(params)}`),
  create: (data) => apiRequest('/letters', { method: 'POST', body: JSON.stringify(data) }),
  get: (id) => apiRequest(`/letters/${id}`),
  refer: (id, data) => apiRequest(`/letters/${id}/refer`, { method: 'POST', body: JSON.stringify(data) }),
  accept: (id, note) => apiRequest(`/letters/${id}/accept`, { method: 'POST', body: JSON.stringify({ note }) }),
  complete: (id, note) => apiRequest(`/letters/${id}/complete`, { method: 'POST', body: JSON.stringify({ note }) }),
  return: (id, note) => apiRequest(`/letters/${id}/return`, { method: 'POST', body: JSON.stringify({ note }) }),
  updateStatus: (id, status) => apiRequest(`/letters/${id}/status`, { method: 'PATCH', body: JSON.stringify({ status }) }),
  approvals: (id) => apiRequest(`/letters/${id}/approvals`),
  eligibleApprovers: (id) => apiRequest(`/letters/${id}/approvals/eligible-approvers`),
  submitApproval: (id, approverIds, note, mode = 'Sequential', requiredApprovals = null) => apiRequest(`/letters/${id}/approvals/submit`, { method: 'POST', body: JSON.stringify({ approverIds, note, mode, requiredApprovals }) }),
  submitApprovalStages: (id, stages, note) => apiRequest(`/letters/${id}/approvals/submit`, { method: 'POST', body: JSON.stringify({ stages, note }) }),
  pendingApprovals: () => apiRequest('/approvals/pending'),
  approve: (id, stepId, comment) => apiRequest(`/letters/${id}/approvals/${stepId}/approve`, { method: 'POST', body: JSON.stringify({ comment }) }),
  rejectApproval: (id, stepId, comment) => apiRequest(`/letters/${id}/approvals/${stepId}/reject`, { method: 'POST', body: JSON.stringify({ comment }) }),
};
export const approvalTemplatesApi = {
  list: () => apiRequest("/approval-templates"),
  create: (data) => apiRequest("/approval-templates", { method: "POST", body: JSON.stringify(data) }),
  update: (id, data) => apiRequest(`/approval-templates/${id}`, { method: "PUT", body: JSON.stringify(data) }),
  versions: (id) => apiRequest(`/approval-templates/${id}/versions`),
  restoreVersion: (id, versionId) => apiRequest(`/approval-templates/${id}/versions/${versionId}/restore`, { method: "POST" }),
  remove: (id) => apiRequest(`/approval-templates/${id}`, { method: "DELETE" }),
};
export const tasksApi = {
  list: (params = {}) => apiRequest(`/tasks?${new URLSearchParams(params)}`),
  create: (data) => apiRequest('/tasks', { method: 'POST', body: JSON.stringify(data) }),
  update: (id, data) => apiRequest(`/tasks/${id}`, { method: 'PATCH', body: JSON.stringify(data) }),
  delete: (id) => apiRequest(`/tasks/${id}`, { method: 'DELETE' }),
};
export const dashboardApi = { summary: () => apiRequest('/dashboard/summary') };
export const departmentsApi = { list: () => apiRequest('/departments'), create: (data) => apiRequest('/departments',{method:'POST',body:JSON.stringify(data)}), update:(id,data)=>apiRequest(`/departments/${id}`,{method:'PUT',body:JSON.stringify(data)}), delete:(id)=>apiRequest(`/departments/${id}`,{method:'DELETE'}) };
export const usersApi = { list: () => apiRequest('/users'), create:(data)=>apiRequest('/users',{method:'POST',body:JSON.stringify(data)}), update:(id,data)=>apiRequest(`/users/${id}`,{method:'PUT',body:JSON.stringify(data)}), setActive:(id,active)=>apiRequest(`/users/${id}/active?active=${active}`,{method:'PATCH'}), resetPassword:(id,newPassword)=>apiRequest(`/users/${id}/reset-password`,{method:'POST',body:JSON.stringify({newPassword})}), departments:(id)=>apiRequest(`/users/${id}/departments`), replaceDepartments:(id,departmentIds)=>apiRequest(`/users/${id}/departments`,{method:'PUT',body:JSON.stringify({departmentIds})}) };

export const attachmentsApi = {
  list: (letterId) => apiRequest(`/letters/${letterId}/attachments`),
  upload: (letterId, file) => { const data = new FormData(); data.append('file', file); return apiRequest(`/letters/${letterId}/attachments`, { method: 'POST', body: data }); },
  remove: (letterId, attachmentId) => apiRequest(`/letters/${letterId}/attachments/${attachmentId}`, { method: 'DELETE' }),
  download: async (letterId, attachmentId) => {
    const response = await fetch(`${API_BASE_URL}/letters/${letterId}/attachments/${attachmentId}/download`, { headers: accessToken ? { Authorization: `Bearer ${accessToken}` } : {} });
    if (!response.ok) throw new Error('دریافت فایل ناموفق بود.');
    const blob = await response.blob(); const url = URL.createObjectURL(blob); const a = document.createElement('a'); a.href = url; a.download = 'attachment'; a.click(); URL.revokeObjectURL(url);
  }
};
export const auditApi = { list: (params = {}) => apiRequest(`/audit?${new URLSearchParams(params)}`) };

export const notificationsApi = {
  list: (params = {}) => apiRequest(`/notifications?${new URLSearchParams(params)}`),
  markRead: (id) => apiRequest(`/notifications/${id}/read`, { method: 'PATCH' }),
  markAllRead: () => apiRequest('/notifications/read-all', { method: 'POST' }),
};

export const rolePermissionsApi = {
  list: () => apiRequest('/role-permissions'),
  replace: (roleName, permissions) => apiRequest(`/role-permissions/${encodeURIComponent(roleName)}`, { method: 'PUT', body: JSON.stringify({ permissions }) }),
};

export const userPermissionsApi = {
  get: (userId) => apiRequest(`/users/${userId}/permissions`),
  replace: (userId, permissions) => apiRequest(`/users/${userId}/permissions`, { method: 'PUT', body: JSON.stringify({ permissions }) }),
};

export const backupsApi = {
  list: () => apiRequest('/backups'),
  create: () => apiRequest('/backups', { method: 'POST' }),
  download: async (fileName) => {
    const response = await fetch(`${API_BASE_URL}/backups/${encodeURIComponent(fileName)}`, { headers: accessToken ? { Authorization: `Bearer ${accessToken}` } : {} });
    if (!response.ok) throw new Error('دریافت نسخه پشتیبان ناموفق بود.');
    const blob = await response.blob();
    const url = URL.createObjectURL(blob);
    const anchor = document.createElement('a');
    anchor.href = url; anchor.download = fileName; anchor.click();
    URL.revokeObjectURL(url);
  }
};

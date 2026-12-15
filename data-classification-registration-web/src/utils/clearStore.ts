/** ลบเฉพาะ keys ของ AAA (OIDC) — ไม่ลบ keys ของ Auth2 */
export const clearStore = () => {
  // ลบ OIDC token
  // note: keys ในรูปแบบ oidc.user:{domain}:{client_id} หาเฉพาะที่ตรง pattern
  const keysToRemove: string[] = [];
  for (let i = 0; i < localStorage.length; i++) {
    const key = localStorage.key(i);
    if (key?.startsWith("oidc.user:")) {
      keysToRemove.push(key);
    }
  }
  keysToRemove.forEach((k) => {
    localStorage.removeItem(k);
  });
  localStorage.removeItem("employee");
  localStorage.removeItem("lastLogin");
  sessionStorage.clear();
};

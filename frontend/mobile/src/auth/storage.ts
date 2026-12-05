// Small values kept in the browser (session, language) using localStorage.
// Every call is wrapped in try/catch: private windows or blocked site data can make localStorage throw.
export const SESSION_KEY = "treeo.auth";
export const LANG_KEY = "treeo.lang";

export async function getItem(key: string): Promise<string | null> {
  try {
    return localStorage.getItem(key);
  } catch {
    return null;
  }
}

export async function setItem(key: string, value: string) {
  try {
    localStorage.setItem(key, value);
  } catch {
    // localStorage blocked: the value still works for this session
  }
}

export async function removeItem(key: string) {
  try {
    localStorage.removeItem(key);
  } catch {
    // ignore
  }
}

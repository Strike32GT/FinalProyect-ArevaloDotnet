const apiBaseUrl = import.meta.env.VITE_API_BASE_URL?.replace(/\/$/, '') ?? ''
const tokenKey = 'riku.access-token'

export function getAccessToken() {
  return window.sessionStorage.getItem(tokenKey)
}

export function setAccessToken(token: string | null) {
  if (token) window.sessionStorage.setItem(tokenKey, token)
  else window.sessionStorage.removeItem(tokenKey)
}

type ApiProblem = { title?: string; detail?: string; code?: string; errors?: Record<string, string[]> }

export async function apiRequest<T>(path: string, options: RequestInit = {}): Promise<T> {
  const headers = new Headers(options.headers)
  if (options.body && !(options.body instanceof FormData)) headers.set('Content-Type', 'application/json')
  const token = getAccessToken()
  if (token) headers.set('Authorization', `Bearer ${token}`)

  let response: Response
  try {
    response = await fetch(`${apiBaseUrl}/api${path}`, { ...options, headers })
  } catch (cause) {
    throw new Error('No se pudo conectar con Riku API. Inicia el backend en http://localhost:5181.', { cause })
  }

  if (response.status === 204) return undefined as T
  const payload: unknown = await response.json().catch(() => null)
  if (!response.ok) {
    const problem = payload as ApiProblem | null
    const validation = problem?.errors ? Object.values(problem.errors).flat().join(' ') : ''
    throw new Error(validation || problem?.detail || problem?.title || `La API respondió HTTP ${response.status}.`)
  }
  return payload as T
}

export function jsonBody(value: unknown) {
  return JSON.stringify(value)
}

export class ApiError extends Error {
  constructor(public status: number, message: string) {
    super(message)
  }
}

export async function api<T>(url: string, init?: RequestInit): Promise<T> {
  const response = await fetch(url, { ...init, credentials: 'same-origin' })
  if (!response.ok) {
    const problem = await response.json().catch(() => null)
    const message = response.status === 401 ? 'A sessão terminou ou as credenciais estão incorretas.'
      : response.status === 403 ? 'Não tens permissões para esta ação.'
      : response.status === 404 ? 'Não encontrámos o registo.'
      : response.status === 429 ? 'Demasiadas tentativas. Tenta novamente daqui a um minuto.'
      : response.status >= 500 ? 'O serviço está indisponível. Tenta novamente.'
      : problem?.detail || 'Não foi possível concluir o pedido. Verifica os dados introduzidos.'
    throw new ApiError(response.status, message)
  }
  if (response.status === 204) return undefined as T
  return response.json() as Promise<T>
}

export type Session = { username: string | null; role: 'Admin' | 'User' | null; csrfToken: string }

let sessionRequest: Promise<Session> | undefined

export function getSession() {
  sessionRequest ??= api<Session>('/api/auth/session').finally(() => { sessionRequest = undefined })
  return sessionRequest
}

export async function write<T>(url: string, method: 'POST' | 'PUT' | 'DELETE', body?: unknown) {
  const { csrfToken } = await getSession()
  return api<T>(url, {
    method,
    headers: { 'X-CSRF-TOKEN': csrfToken, ...(body === undefined ? {} : { 'Content-Type': 'application/json' }) },
    body: body === undefined ? undefined : JSON.stringify(body),
  })
}

export const messageOf = (error: unknown) =>
  error instanceof ApiError ? error.message : 'Não foi possível ligar à API. Verifica a ligação e tenta novamente.'

export type Page<T> = { items: T[]; page: number; pageSize: number; totalCount: number }

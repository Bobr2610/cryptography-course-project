let token = '';
export function setToken(value) { token = value; }

export async function request(path, options = {}) {
  const headers = new Headers(options.headers);
  if (token) headers.set('Authorization', 'Bearer ' + token);
  const response = await fetch('/api/' + path, { ...options, headers, cache: 'no-store' });
  if (response.ok) return response;
  const messages = {
    400: 'Проверьте введённые данные.', 401: 'Проверьте логин и пароль или войдите снова.',
    404: 'Файл не найден.', 409: 'Такое имя уже занято.', 413: 'Файл слишком большой.'
  };
  throw new Error(messages[response.status] || 'Сервер не смог завершить операцию.');
}

export function account(path, login, password) {
  return request(path, { method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ login, password }) });
}

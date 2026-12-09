import { renderFiles } from './file-list.js';
import { account, request, setToken } from './api.js';
import { profiles } from './profiles.js';
import { generateKey, importKeyFile, saveFile } from './key-file.js';
import { transformFile } from './transfer.js';

const byId = id => document.getElementById(id);
let register = false, key = null, active = null, maxBytes = 0;
for (const item of profiles) byId('suite').add(new Option(item.title, item.id));

function status(text, error = false) {
  byId('status').textContent = text;
  byId('status').classList.toggle('error', error);
}

async function action(callback, transfer = false) {
  if (active) return;
  active = new AbortController();
  const controls = document.querySelectorAll('button:not(#cancel), input, select');
  controls.forEach(control => control.disabled = true);
  byId('cancel').hidden = !transfer;
  try { await callback(active.signal); }
  catch (error) { status(error.name === 'AbortError' ? 'Операция отменена.' : error.message, true); }
  finally {
    controls.forEach(control => control.disabled = false);
    byId('cancel').hidden = true;
    active = null;
  }
}
byId('cancel').onclick = () => active?.abort();

function showSession(login) {
  byId('access').hidden = Boolean(login);
  byId('workspace').hidden = !login;
  byId('logout').hidden = !login;
  byId('identity').textContent = login;
}

byId('switch').onclick = () => {
  register = !register;
  byId('auth-title').textContent = register ? 'Регистрация' : 'Вход';
  byId('submit-auth').textContent = register ? 'Создать аккаунт' : 'Войти';
  byId('switch').textContent = register ? 'Вернуться ко входу' : 'Создать аккаунт';
  byId('password').autocomplete = register ? 'new-password' : 'current-password';
  byId('password').minLength = register ? 8 : 1;
  status(register ? 'Пароль должен содержать не менее 8 символов.' : '');
};

byId('auth').onsubmit = event => {
  event.preventDefault();
  action(async () => {
    const login = byId('login').value, password = byId('password').value;
    if (register) await account('accounts', login, password);
    const session = await (await account('sessions', login, password)).json();
    setToken(session.token);
    maxBytes = (await (await request('settings')).json()).maxBytes;
    byId('password').value = '';
    showSession(login);
    await refresh();
    status('');
  });
};

function clearKey() {
  key?.fill(0);
  key = null;
  byId('key').value = '';
  byId('key-state').textContent = 'Выберите ключ или сохраните новый.';
}

byId('logout').onclick = () => {
  clearKey();
  setToken('');
  byId('source').value = '';
  byId('files').replaceChildren();
  showSession('');
  status('');
};

byId('generate').onclick = () => action(async () => {
  if (key && !confirm('Заменить текущий ключ новым?')) return;
  clearKey();
  key = generateKey();
  saveFile(key, 'vault-' + crypto.randomUUID().slice(0, 8) + '.key');
  byId('key-state').textContent = 'Новый ключ выбран. Сохраните файл для расшифрования.';
});

byId('key').onchange = () => action(async () => {
  const file = byId('key').files[0];
  if (!file) return;
  clearKey();
  key = await importKeyFile(file);
  byId('key-state').textContent = file.name;
  status('');
});

function requireKey() {
  if (!key) throw new Error('Сначала откройте или создайте ключ.');
}

byId('upload').onsubmit = event => {
  event.preventDefault();
  action(async signal => {
    requireKey();
    const file = byId('source').files[0];
    if (file.size > maxBytes) throw new Error('Допустимый размер файла: ' + maxBytes + ' байт.');
    status('Шифрование…');
    const encrypted = await transformFile(new Uint8Array(await file.arrayBuffer()), key,
      Number(byId('suite').value), false, signal);
    status('Загрузка…');
    try {
      await request('files?name=' + encodeURIComponent(file.name), { method: 'POST', body: encrypted, signal });
    } finally { await refresh(); }
    byId('source').value = '';
    status('Файл загружен.');
  }, true);
};

async function download(file, signal) {
  requireKey();
  status('Расшифрование…');
  const response = await request('files/' + file.id, { signal });
  const result = await transformFile(new Uint8Array(await response.arrayBuffer()), key, 0, true, signal);
  saveFile(result, file.path.slice(1));
  status('Файл расшифрован.');
}

async function remove(file) {
  if (!confirm('Удалить ' + file.path + '?')) return;
  await request('files/' + file.id, { method: 'DELETE' });
  await refresh();
  status('Файл удалён.');
}

function refresh() {
  return renderFiles(file => action(signal => download(file, signal), true),
    file => action(() => remove(file)));
}

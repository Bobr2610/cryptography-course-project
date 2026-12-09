import { request } from './api.js';
function rowButton(text, callback) {
  const button = document.createElement('button');
  button.className = 'quiet';
  button.textContent = text;
  button.onclick = callback;
  return button;
}

export async function renderFiles(download, remove) {
  const files = await (await request('files')).json();
  const list = document.getElementById('files');
  list.replaceChildren();
  if (!files.length) {
    const empty = document.createElement('li');
    empty.textContent = 'Файлов пока нет.';
    list.append(empty);
  }
  for (const file of files) {
    const row = document.createElement('li');
    const label = document.createElement('span');
    label.textContent = file.path + ' · ' + file.size + ' байт на сервере';
    row.append(label, rowButton('Скачать', () => download(file)),
      rowButton('Удалить', () => remove(file)));
    list.append(row);
  }
}


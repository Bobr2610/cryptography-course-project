export function generateKey() {
  return crypto.getRandomValues(new Uint8Array(32));
}

export async function importKeyFile(file) {
  if (file?.size !== 32) throw new Error('Выберите ключевой файл размером 32 байта.');
  return new Uint8Array(await file.arrayBuffer());
}

export function saveFile(bytes, name) {
  const link = document.createElement('a');
  const url = URL.createObjectURL(new Blob([bytes]));
  link.href = url;
  link.download = name;
  link.click();
  setTimeout(() => URL.revokeObjectURL(url), 30000);
}

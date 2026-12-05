export const profiles = [
  { id: 1, title: 'MAGENTA · 128', keyBytes: 16, block: 16 },
  { id: 2, title: 'MAGENTA · 192', keyBytes: 24, block: 16 },
  { id: 3, title: 'MAGENTA · 256', keyBytes: 32, block: 16 },
  { id: 4, title: 'RC5 · 32/12/16', keyBytes: 16, block: 8 }
];

export function profile(id) {
  const match = profiles.find(item => item.id === id);
  if (!match) throw new Error('Неизвестный алгоритм.');
  return match;
}

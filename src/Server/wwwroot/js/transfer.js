export function transformFile(bytes, key, suite, decrypt, signal) {
  return new Promise((resolve, reject) => {
    signal.throwIfAborted();
    const worker = new Worker(new URL('./crypto-worker.js', import.meta.url), { type: 'module' });
    function finish(callback, value) {
      worker.terminate();
      signal.removeEventListener('abort', cancel);
      callback(value);
    }
    function cancel() { finish(reject, new Error('Операция отменена.')); }
    signal.addEventListener('abort', cancel, { once: true });
    worker.onerror = event => finish(reject, new Error(event.message || 'Ошибка запуска шифра.'));
    worker.onmessage = ({ data }) => data.error
      ? finish(reject, new Error(data.error)) : finish(resolve, data.result);
    worker.postMessage({ bytes, key, suite, decrypt }, [bytes.buffer]);
  });
}

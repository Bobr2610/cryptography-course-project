import { dotnet } from '../_framework/dotnet.js';
import { seal, open } from './envelope.js';

async function loadCipher() {
  const runtime = await dotnet.create();
  const exports = await runtime.getAssemblyExports('Web.dll');
  return exports.Program.Transform;
}

const cipher = loadCipher();
self.onmessage = async ({ data }) => {
  try {
    const transform = await cipher;
    const result = data.decrypt
      ? await open(transform, data.key, data.bytes)
      : await seal(transform, data.key, data.suite, data.bytes);
    self.postMessage({ result }, [result.buffer]);
  } catch (error) {
    self.postMessage({ error: error.message });
  }
};

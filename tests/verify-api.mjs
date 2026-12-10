import { DatabaseSync } from 'node:sqlite';
import { createHash } from 'node:crypto';
import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import { once } from 'node:events';
import { mkdtemp } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const url = 'http://127.0.0.1:5189/api/';
const directory = await mkdtemp(join(tmpdir(), 'variant23-api-'));
let server;
async function start() {
  server = spawn('dotnet', ['bin/Release/net10.0/Server.dll','--urls',new URL(url).origin], {
    cwd:'src/Server', env:{...process.env,DataDirectory:directory}, windowsHide:true,stdio:'ignore'
  });
  for (let attempt=0; attempt<100; attempt++) {
    try { if ((await fetch(url+'settings')).ok) return; } catch {}
    await new Promise(resolve => setTimeout(resolve,100));
  }
  throw new Error('Server did not start');
}
async function stop() {
  if (!server || server.exitCode !== null) return;
  const stopped = once(server,'exit');
  server.kill();
  await stopped;
}
function credentials(path,login,password='test-password') {
  return fetch(url+path,{method:'POST',headers:{'Content-Type':'application/json'},
    body:JSON.stringify({login,password})});
}
function call(path,token,method='GET',body) {
  return fetch(url+path,{method,headers:{Authorization:'Bearer '+token},body});
}
try {
  await start();
  assert.equal((await fetch(url+'files')).status,401);
  const race = await Promise.all(['First','first'].map(login=>credentials('accounts',login)));
  assert.deepEqual(race.map(r=>r.status).sort(),[201,409]);
  assert.equal((await credentials('sessions','FIRST','incorrect')).status,401);
  const first = (await (await credentials('sessions','first')).json()).token;
  await credentials('accounts','second');
  const second = (await (await credentials('sessions','second')).json()).token;
  const bytes = Buffer.from('opaque test data');
  const files = await Promise.all([1,2].map(()=>call('files?name=Demo.bin',first,'POST',bytes)));
  assert.deepEqual(files.map(r=>r.status).sort(),[201,409]);
  const {id} = await files.find(r=>r.status===201).json();
  assert.equal((await call('files?name=..%2Ffile',first,'POST',bytes)).status,400);
  assert.equal((await call('files/'+id,second)).status,404);
  assert.equal((await call('files/'+id,second,'DELETE')).status,404);
  assert.deepEqual(await (await call('files',second)).json(),[]);
  const {maxBytes} = await (await fetch(url+'settings')).json();
  assert.equal((await call('files?name=large',first,'POST',Buffer.alloc(maxBytes+1024))).status,413);
  const database = new DatabaseSync(join(directory, 'files.sqlite'));
  const passwordHashes = database.prepare('SELECT hash FROM accounts').all();
  assert.equal(passwordHashes.length, 2);
  assert.notEqual(passwordHashes[0].hash,passwordHashes[1].hash);
  for (const {hash} of passwordHashes) {
    const record = Buffer.from(hash,'base64');
    assert.equal(record[0],1); // Identity V3
    assert.ok(record.readUInt32BE(9) >= 16); // salt length
    assert.ok(record.length >= 13 + record.readUInt32BE(9) + 16);
  }
  const digest = createHash('sha256').update(Buffer.from(second,'hex')).digest();
  assert.equal(database.prepare('UPDATE sessions SET expires=0 WHERE digest=?').run(digest).changes,1);
  database.close();
  assert.equal((await call('files',second)).status,401);
  await stop();
  await start();
  assert.deepEqual(await (await call('files',first)).json(),[{id,path:'/Demo.bin',size:bytes.length}]);
  assert.deepEqual(Buffer.from(await (await call('files/'+id,first)).arrayBuffer()),bytes);
  assert.equal((await call('files/'+id,first,'DELETE')).status,204);
  assert.deepEqual(await (await call('files',first)).json(),[]);
  console.log('API authorization, concurrency, limits and restart checks passed.');
} finally { await stop(); }


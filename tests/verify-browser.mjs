// Run from the repository root after the release build and npm ci.
import { chromium } from 'playwright';
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';

import { spawn } from 'node:child_process';
import { mkdtemp } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const url = process.env.TEST_URL || 'http://127.0.0.1:5187';
const server = process.env.TEST_URL ? null : spawn('dotnet', ['bin/Release/net10.0/Server.dll',
  '--urls',url], {
  env:{...process.env,DataDirectory:await mkdtemp(join(tmpdir(),'course-storage-'))},
  cwd:'src/Server',windowsHide:true,stdio:'ignore'
});
const browser = await chromium.launch({channel: 'chrome'});
try {
  const page = await browser.newPage({ignoreHTTPSErrors:true});
  for (let attempt = 0; attempt < 50; attempt++) {
    try { if ((await fetch(url + '/api/settings')).ok) break; } catch {}
    await new Promise(resolve => setTimeout(resolve,200));
  }
  page.on('pageerror', error => console.error(error.message));
  page.on('console', message => { if (message.type() === 'error') console.error(message.text()); });
  await page.goto(url);
  await page.locator('#switch').click();
  await page.locator('#login').fill('browser-' + Date.now());
  await page.locator('#password').fill('test-password-123');
  await page.locator('#submit-auth').click();
  const saved = page.waitForEvent('download');
  await page.locator('#generate').click();
  const key = await readFile(await (await saved).path());
  assert.equal(key.length, 32);
  await page.locator('#key').setInputFiles({name:'demo.key',mimeType:'application/octet-stream',buffer:key});
  for (const id of ['1','2','3','4']) {
    const input = Buffer.from('Курсовой проект ' + id);
    const filename = 'example-' + id + '.txt';
    await page.locator('#suite').selectOption(id);
    await page.locator('#source').setInputFiles({name:filename,mimeType:'text/plain',buffer:input});
    if (id === '1') {
      await page.locator('#upload button').click();
      await page.locator('#cancel').click();
      await page.locator('#status').filter({hasText:'отменена'}).waitFor();
      const uploadRoute = '**/api/files?name=*';
      await page.route(uploadRoute, route => route.abort('internetdisconnected'));
      await page.locator('#upload button').click();
      await page.locator('#status.error').filter({hasText:/fetch|network/i}).waitFor();
      await page.unroute(uploadRoute);
      assert.equal(await page.locator('#files li').filter({hasText:filename}).count(),0);
    }
    const upload = page.waitForRequest(r => r.method() === 'POST' && r.url().includes('/api/files?'));
    await page.locator('#upload button').click();
    const sent = (await upload).postDataBuffer();
    assert.equal(sent.subarray(0,4).toString(),'V23F');
    assert.equal(sent.includes(key),false);
    assert.equal(sent.includes(input),false);
    const row = page.locator('#files li').filter({hasText:filename});
    await row.waitFor({timeout:60000}).catch(async error => { throw new Error(await page.locator('#status').textContent(), {cause:error}); });
    if (id === '1') {
      if (process.env.REPORT_SCREENSHOT) await page.screenshot({path:process.env.REPORT_SCREENSHOT});
      await page.locator('#key').setInputFiles({name:'wrong.key',mimeType:'application/octet-stream',buffer:Buffer.alloc(32)});
      await row.getByText('Скачать').click();
      await page.locator('#status').filter({hasText:'Проверьте ключ'}).waitFor();
      await page.locator('#key').setInputFiles({name:'original.key',mimeType:'application/octet-stream',buffer:key});
    }
    const result = page.waitForEvent('download');
    await row.getByText('Скачать').click();
    assert.deepEqual(await readFile(await (await result).path()), input);
    page.once('dialog', dialog => dialog.accept());
    await row.getByText('Удалить').click();
    await row.waitFor({state:'detached'});
  }
  await page.setViewportSize({width:375,height:720});
  assert.ok(await page.evaluate(()=>document.documentElement.scrollWidth <= innerWidth));
  const checked = await page.evaluate(async () => {
    const { transformFile } = await import('/js/transfer.js');
    const master = crypto.getRandomValues(new Uint8Array(32));
    const signal = new AbortController().signal;
    for (const [suite,size] of [[1,0],[1,15],[1,16],[1,17],[4,7],[4,8],[4,9],[4,16*1024*1024]]) {
      const plain = new Uint8Array(size).fill(0x61);
      const sealed = await transformFile(plain,master,suite,false,signal);
      const copy = sealed.slice();
      const opened = await transformFile(sealed,master,0,true,signal);
      if (opened.length !== size || opened.some(v=>v!==0x61)) return false;
      copy[22] ^= 1;
      try { await transformFile(copy,master,0,true,signal); return false; } catch {}
    }
    return true;
  });
  assert.equal(checked,true);
  console.log('Four profiles, wrong key, authenticated headers, block boundaries, 16 MiB and mobile layout passed.');
} finally { await browser.close(); server?.kill(); }






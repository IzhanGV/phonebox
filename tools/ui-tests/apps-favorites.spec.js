const { test, expect } = require('@playwright/test');

// The All apps widget: favourites kept on the phone, and with two screens a tap asks which one to open on.
async function show(page, screens) {
  await page.addInitScript((screens) => {
    const config = JSON.stringify({
      night: { enabled: false }, rules: [], shortcuts: [],
      pages: [{ id: 'ap', title: 'Apps', widgets: [{ id: 'a', type: 'apps', x: 0, y: 0, w: 12, h: 6 }] }],
    });
    localStorage.setItem('cfg', config);
    localStorage.setItem('pb-demo-config', config);
    window.__opened = [];
    // the demo replaces fetch when it loads: the answers here stay in front of whatever it sets
    let inner = window.fetch;
    const json = (v) => Promise.resolve(new Response(JSON.stringify(v), { headers: { 'Content-Type': 'application/json' } }));
    const mine = (url, opts = {}) => {
      const u = String(url);
      if (u.includes('/apps/open')) { window.__opened.push(u.split('?')[1]); return json({ ok: true }); }
      if (u.includes('/apps/icon')) return Promise.resolve(new Response('', { status: 404 }));
      if (/\/apps($|\?)/.test(u)) return json({ supported: true, canOpen: true, screens, apps: [{ id: 'aaa', name: 'Brave' }, { id: 'bbb', name: 'Steam' }] });
      return inner.call(window, url, opts);
    };
    Object.defineProperty(window, 'fetch', { configurable: true, get: () => mine, set: (f) => { inner = f; } });
  }, screens);
  await page.goto('/panel/');
  await expect(page.locator('.ap-tile').first()).toBeVisible();
}
const two = [{ n: 1, primary: true }, { n: 2, primary: false }];

test('a starred app is listed under Favorites and kept after a reload', async ({ page }) => {
  await show(page, two);
  await expect(page.locator('.ap-tile')).toHaveCount(2); // no favourites yet: every app
  await page.getByRole('button', { name: 'Add Steam to favorites' }).click();
  await page.locator('.ap-tab[data-view="fav"]').click();
  await expect(page.locator('.ap-tile')).toHaveText(['Steam']);
  await page.reload();
  await expect(page.locator('.ap-tile')).toHaveText(['Steam']);
});

test('with two screens a tap asks which one, and cancel opens nothing', async ({ page }) => {
  await show(page, two);
  await page.locator('.ap-tile', { hasText: 'Brave' }).click();
  await page.locator('.ap-cancel').click();
  expect(await page.evaluate(() => window.__opened)).toEqual([]);
  await page.locator('.ap-tile', { hasText: 'Brave' }).click();
  await page.locator('.ap-screen', { hasText: 'Screen 2' }).click();
  await expect.poll(() => page.evaluate(() => window.__opened)).toEqual(['id=aaa&screen=2']);
});

test('with one screen the second tap opens the app, with no screen asked for', async ({ page }) => {
  await show(page, [{ n: 1, primary: true }]);
  await page.locator('.ap-tile', { hasText: 'Brave' }).click();
  await page.locator('.ap-tile.armed').click();
  await expect.poll(() => page.evaluate(() => window.__opened)).toEqual(['id=aaa']);
});

const { test, expect } = require('@playwright/test');

// The GitHub widget follows repositories: their latest release, a dot while it is new, and a tap opens it on the phone.
const PAGES = [{ id: 'gh', title: 'GitHub', icon: '', enabled: true, widgets: [{ id: 'g', type: 'github', x: 0, y: 0, w: 12, h: 8, options: { repos: ['https://github.com/Acme/api/'] } }] }];

test('a followed repository shows its release, marks a new one and opens it', async ({ page }) => {
  await page.addInitScript(() => {
    window.__opened = [];
    window.Android = { openGitHubRelease: (key, repo) => { window.__opened.push(repo); return true; }, haptic: () => {} };
    if (!localStorage.getItem('pb-gh-seen')) localStorage.setItem('pb-gh-seen', JSON.stringify({ 'acme/api': 'v1.0.0' }));
  });
  await page.goto('/panel/');
  await page.evaluate((pages) => {
    const cfg = JSON.parse(localStorage.getItem('pb-demo-config') || 'null') || {};
    localStorage.setItem('pb-demo-config', JSON.stringify({ ...cfg, pages, rules: [], shortcuts: cfg.shortcuts || [] }));
  }, PAGES);
  await page.reload();
  const row = page.locator('.gh-rel .gh-pr');
  await expect(row).toHaveCount(1);
  await expect(row).toContainText('v2.1.0');
  await expect(row.locator('.ci')).toHaveText('●');
  await row.click();
  expect(await page.evaluate(() => window.__opened)).toEqual(['acme/api']);
  await expect(row.locator('.ci')).toHaveText('◇');
});

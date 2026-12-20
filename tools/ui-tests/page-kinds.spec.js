const { test, expect } = require('@playwright/test');

// Settings: how a page appears (normal, popup, layout), the rule cards, and what the phone does with them.
const pages = [
  { id: 'home', title: 'Home', icon: '🏠', widgets: [{ id: 'c', type: 'clock', x: 0, y: 0, w: 6, h: 3, options: {} }] },
  { id: 'pop', title: 'Pop', icon: '💬', popup: true, widgets: [{ id: 'p', type: 'clock', x: 0, y: 0, w: 6, h: 3, options: {} }] },
];

async function open(page, extra = {}) {
  await page.setViewportSize({ width: 1280, height: 900 });
  await page.goto('/panel/');
  await page.evaluate((config) => {
    localStorage.clear();
    localStorage.setItem('pb-demo-config', JSON.stringify(config));
  }, { night: { enabled: false }, shortcuts: [], rules: [], display: { language: 'en' }, pages, ...extra });
  await page.goto('/settings/#pages');
}

test('a popup page gets a size, a closing time and a rule that opens it', async ({ page }) => {
  await open(page);
  await page.locator('.ptab').nth(1).click();
  await expect(page.locator('.kind[data-kind="popup"]')).toHaveAttribute('aria-pressed', 'true');
  await page.locator('#popupSize [data-size="medium"]').click();
  await expect(page.locator('#popupSize [data-size="medium"]')).toHaveAttribute('aria-pressed', 'true');
  await page.locator('#popupClose [data-sec="30"]').click();
  await expect(page.locator('#popupCloseSec')).toHaveValue('30');
  await page.locator('#pagePopupRule').click();
  await expect(page.locator('#peShow .rsentence')).toContainText(/switch the phone to .Pop./);
});

test('another layout of a page comes with its own condition, which can be extended and negated', async ({ page }) => {
  await open(page);
  await page.locator('#pageAddLayout').click();
  await expect(page.locator('.kind[data-kind="layout"]')).toHaveAttribute('aria-pressed', 'true');
  await expect(page.locator('.ptab.sub')).toHaveCount(1);
  const card = page.locator('#pageRule .rule');
  await card.locator('input.technical-input').first().fill('Discord');
  await expect(card.locator('.rsentence')).toContainText(/an app is in front \(matching Discord\)/);
  await card.getByRole('button', { name: '+ Condition' }).click();
  await card.locator(':scope > .rgroup > .line').nth(1).getByLabel('not', { exact: true }).check();
  await card.locator('select.rjoin').first().selectOption('any');
  await expect(card.locator('.rsentence')).toContainText(' or it is not true that ');
  // the base page lists it
  await page.locator('#pageReplaces').waitFor();
});

test('a rule can open a popup page on the panel, with its size, and a tap outside closes it', async ({ page }) => {
  await open(page, { pages: [pages[0], { ...pages[1], popupSize: 'medium' }] });
  await page.goto('/panel/');
  await expect(page.locator('[data-page="home"], .w-clock').first()).toBeVisible();
  await page.evaluate(() => fetch('/api/rules/test', { method: 'POST', body: JSON.stringify({ id: 'r', then: 'goto', page: 'pop' }) }));
  await expect(page.locator('#popup')).toHaveClass(/size-medium/);
  await expect(page.locator('#popup')).toBeVisible();
  await page.locator('#popup').click({ position: { x: 8, y: 180 } });
  await expect(page.locator('#popup')).toBeHidden();
});

test('a widget that asks for its own data loads inside a popup page', async ({ page }) => {
  const pop = { id: 'dc', title: 'Dc', icon: '💬', popup: true, widgets: [
    { id: 'f', type: 'discord', x: 0, y: 0, w: 6, h: 6, options: { layout: 'focus' } },
    { id: 'l', type: 'discord', x: 6, y: 0, w: 6, h: 6, options: {} }] };
  await open(page, { pages: [pages[0], pop] });
  await page.goto('/panel/');
  await expect(page.locator('.w-clock').first()).toBeVisible();
  await page.evaluate(() => fetch('/api/rules/test', { method: 'POST', body: JSON.stringify({ id: 'r', then: 'goto', page: 'dc' }) }));
  await expect(page.locator('#popup')).toBeVisible();
  await expect(page.locator('#popup .dcf')).toBeVisible();
  await expect(page.locator('#popup .dc-top')).toBeVisible();
});

import { test, expect, type Page } from '@playwright/test';

async function signIn(page: Page, password = process.env.DEMO_PASSWORD!) {
  await page.goto('/devices');
  await expect(page.getByText('TerraScope IoT')).toBeVisible();
  await expect(page).toHaveURL(/\/login/);
  await page.getByLabel('Username').fill(process.env.DEMO_USER!);
  await page.getByLabel('Password').fill(password);
  await page.getByRole('button', { name: 'Sign in' }).click();
}

async function capture(page: Page, file: string) {
  await page.mouse.move(1, 1);
  await page.evaluate(() => document.fonts.ready);
  await expect(page.locator('header .brand img')).toHaveCSS(
    'width',
    file === '04-mobile' ? '31px' : '39px',
  );
  expect(
    await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth),
  ).toBeTruthy();
  if (process.env.CAPTURE)
    await page.screenshot({ path: '../docs/portfolio/' + file + '.png', animations: 'disabled' });
}

test.beforeEach(async ({ page, baseURL }) => {
  await page.route('**/*', (route) =>
    new URL(route.request().url()).origin === baseURL ? route.continue() : route.abort(),
  );
});

test('protected routes, invalid credentials, invalid input, unavailability and logout', async ({
  page,
  request,
}) => {
  expect((await request.get('/api/device')).status()).toBe(401);
  await signIn(page, 'invalid');
  await expect(page.getByRole('alert')).toContainText('Incorrect');
  await signIn(page);
  await expect(page.locator('.device')).toHaveCount(5);
  await page.getByLabel('Availability').selectOption('false');
  await expect(page.locator('.device')).toHaveCount(1);
  await page.getByText('Secondary Field Sensor').click();
  await expect(page.getByText('Device unavailable')).toBeVisible();
  await expect(page.getByText('Run command')).toHaveCount(0);
  await page.getByText('Device inventory').click();
  await page.getByLabel('Search devices').fill('valve');
  await page.locator('.device').click();
  await page.getByText('Set irrigation timer').click();
  await page.getByLabel('Duration (minutes)').fill('121');
  await expect(page.getByText('Enter a whole number', { exact: false })).toBeVisible();
  await expect(page.getByText('Run command')).toBeDisabled();
  const token = await page.evaluate(() => sessionStorage.getItem('jwt_token'));
  const headers = { Authorization: 'Bearer ' + token };
  for (const parameters of [{ unit: 'kelvin' }, { unit: 'celsius', extra: 'foo' }, {}]) {
    const res = await request.post('/api/device/sensor-temp-01/execute-command', {
      headers,
      data: { command: 'READ_TEMP', parameters },
    });
    expect(res.status()).toBe(400);
    expect((await res.json()).isSuccess).toBe(false);
  }
  expect(
    (
      await request.post('/api/device/sensor-secondary-01/execute-command', {
        headers,
        data: { command: 'GET_STATUS' },
      })
    ).status(),
  ).toBe(503);
  await page.getByRole('button', { name: 'Sign out' }).click();
  await expect(page).toHaveURL(/login/);
  expect(await page.evaluate(() => sessionStorage.getItem('jwt_token'))).toBeNull();
});

test('live session expires', async ({ page }) => {
  await page.clock.install();
  await signIn(page);
  await expect(page.locator('.device')).toHaveCount(5);
  await page.clock.fastForward('01:01:00');
  await expect(page).toHaveURL(/login/);
  expect(await page.evaluate(() => sessionStorage.getItem('jwt_token'))).toBeNull();
});

for (const mobile of [false, true]) {
  test('temperature reading ' + (mobile ? 'mobile' : 'desktop'), async ({ page }) => {
    if (mobile) await page.setViewportSize({ width: 390, height: 844 });
    await signIn(page);
    await expect(page.locator('.device')).toHaveCount(5);
    await expect(page.getByText('Simulation mode')).toBeVisible();
    await capture(page, mobile ? '04-mobile' : '01-dashboard');
    await page.getByText('Greenhouse A — Temperature Sensor').click();
    await page.getByLabel('Temperature unit').selectOption('celsius');
    if (!mobile) await capture(page, '02-device-details');
    await page.getByText('Run command').click();
    await expect(page.locator('.result strong')).toHaveText('24.5 °C');
    await expect(page.locator('time')).toContainText('UTC');
    await expect(page.locator('.result .badge')).toHaveText('Simulated');
    await expect(page.locator('.result p')).toHaveText(/unit = celsius · \d+ ms/);
    if (!mobile) await capture(page, '03-command-result');
    await page.getByText('Technical response').click();
    await expect(page.locator('pre')).toContainText('sensor-temp-01');
  });
}

test('every available catalog command returns a structured simulated result', async ({
  page,
  request,
}) => {
  await signIn(page);
  await expect(page.locator('.device')).toHaveCount(5);
  const token = await page.evaluate(() => sessionStorage.getItem('jwt_token'));
  const headers = { Authorization: 'Bearer ' + token };
  const { value: catalog } = await (await request.get('/api/device', { headers })).json();
  const executed = new Set<string>();
  for (const id of catalog.identifiers) {
    const path = '/api/device/' + id;
    const { value: device } = await (await request.get(path, { headers })).json();
    if (!device.available) continue;
    expect(device.simulated).toBe(true);
    for (const action of device.commands) {
      const parameters: Record<string, string> = {};
      for (const field of action.command.parameters) {
        parameters[field.name] = field.options[0] ?? (field.type === 'time' ? '08:30' : '30');
      }
      const res = await request.post(path + '/execute-command', {
        headers,
        data: { deviceId: id, command: action.operation, parameters },
      });
      expect(res.status()).toBe(200);
      const { value } = await res.json();
      expect(value.data.simulated).toBe(true);
      expect(value.data.value).toBeDefined();
      expect(Date.parse(value.data.timestamp)).toBeGreaterThan(0);
      expect(JSON.parse(value.response)).toEqual(value.data);
      executed.add(action.operation);
    }
  }
  expect(executed.size).toBe(12);
});

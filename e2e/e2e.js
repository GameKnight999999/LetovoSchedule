const { chromium } = require('playwright');
const BASE = process.env.BASE_URL || 'http://localhost:5102';
const uniq = Date.now();
(async () => {
  const browser = await chromium.launch({ executablePath: '/home/stepa/.cache/ms-playwright/chromium-1259/chrome-linux64/chrome', headless: true });
  const ctx = await browser.newContext();
  const page = await ctx.newPage();
  const results = [];
  const ok = (name, cond) => { results.push(`${cond ? 'PASS' : 'FAIL'}: ${name}`); };
  const errors = [];
  page.on('console', m => { if (m.type() === 'error') errors.push(m.text()); });

  // 1. Anon home calendar
  await page.goto(BASE + '/');
  await page.waitForSelector('.calendar-grid');
  await page.waitForTimeout(1000);
  ok('calendar grid shown by default', await page.locator('.calendar-grid').count() === 1);
  // go to Dec 2026 where seeded events are
  const title = await page.locator('.calendar-month-title').innerText();
  ok('month title ru', /[А-Яа-я]+ 2026/.test(title));
  // click list toggle
  await page.click('button:has-text("Список")');
  await page.waitForTimeout(800);
  await page.waitForSelector('table', { timeout: 10000 });
  let body = await page.textContent('body');
  ok('anon sees school events', body.includes('Открытый день'));
  ok('preview strips markdown', !body.includes('**Начало'));
  ok('anon sees no add buttons', !body.includes('Добавить личное событие'));

  // calendar day click -> panel
  await page.click('button:has-text("Календарь")');
  await page.waitForTimeout(800);
  await page.waitForSelector('.calendar-grid', { timeout: 10000 });
  // find a cell with an event
  const cell = page.locator('.calendar-cell', { hasText: 'Новогодний концерт' }).first();
  ok('seeded event in calendar', await cell.count() > 0);
  await cell.click();
  await page.waitForSelector('.calendar-day-panel');
  ok('day panel appears', await page.locator('.calendar-day-panel').isVisible());
  ok('day panel has event', (await page.locator('.calendar-day-panel').innerText()).includes('Новогодний концерт'));
  // month nav
  const before = await page.locator('.calendar-month-title').innerText();
  await page.click('button[aria-label="Следующий месяц"]');
  await page.waitForTimeout(900);
  const after = await page.locator('.calendar-month-title').innerText();
  ok('month navigation works', before !== after);
  await page.click('button:has-text("Сегодня")');
  await page.waitForTimeout(900);

  // 2. Detail page markdown
  await page.goto(BASE + '/events/2');
  await page.waitForSelector('.event-description');
  const descHtml = await page.innerHTML('.event-description');
  ok('markdown bold rendered', descHtml.includes('<strong>Начало в 18:00</strong>'));
  ok('anon detail has no edit', !(await page.content()).includes('events/2/edit'));

  // 3. Register A
  const emailA = `userA${uniq}@test.local`;
  const emailB = `userB${uniq}@test.local`;
  await page.goto(BASE + '/Account/Register');
  await page.waitForSelector('#Input\\.Email');
  await page.waitForTimeout(400);
  await page.fill('#Input\\.Email', emailA);
  await page.fill('#Input\\.Password', 'User123!Xyz');
  await page.fill('#Input\\.ConfirmPassword', 'User123!Xyz');
  await page.click('main button[type=submit]');
  await page.waitForTimeout(1500);
  await page.goto(BASE + '/Account/Login');
  await page.waitForSelector('#Input\\.Email');
  await page.waitForTimeout(300);
  await page.fill('#Input\\.Email', emailA);
  await page.fill('#Input\\.Password', 'User123!Xyz');
  await page.click('main button[type=submit]');
  await page.waitForTimeout(1500);
  await page.goto(BASE + '/');
  await page.waitForSelector('.calendar-grid');
  await page.waitForTimeout(1000);
  body = await page.textContent('body');
  ok('A logged in sees add personal button', body.includes('Добавить личное событие'));
  ok('A does not see add school button', !body.includes('Добавить общешкольное'));
  // switch to list to check no edit buttons
  await page.click('button:has-text("Список")');
  await page.waitForTimeout(800);
  await page.waitForSelector('table', { timeout: 10000 });
  body = await page.textContent('body');
  ok('A does not see edit on school events', !body.includes('Изменить'));

  // 4. A adds personal event 2027-02-10 via add form
  await page.goto(BASE + '/events/add?scope=personal');
  await page.waitForSelector('#startsAt');
  await page.waitForTimeout(400);
  await page.fill('#startsAt', '2027-02-10T12:00');
  await page.fill('#title', `Личное ${uniq}`);
  await page.fill('#description', '## Моя подготовка\n\n- **повторить** теорию\n- <script>alert(1)</script>');
  await page.click('main button[type=submit]');
  await page.waitForTimeout(1200);
  // should be calendar on Feb 2027 with selected day panel
  ok('redirect opens Feb 2027 calendar', (await page.locator('.calendar-month-title').innerText()).includes('Февраль 2027'));
  body = await page.textContent('body');
  ok('A sees own personal event in panel', body.includes(`Личное ${uniq}`));
  ok('personal badge shown', body.includes('Личное'));
  await page.click('.calendar-day-panel a:has-text("Подробнее")');
  await page.waitForSelector('.event-description');
  const html = await page.innerHTML('.event-description');
  ok('personal markdown h2 rendered', html.includes('<h2>Моя подготовка</h2>'));
  ok('personal markdown list rendered', html.includes('<li><strong>повторить</strong> теорию</li>'));
  ok('xss escaped', !html.includes('<script>alert(1)</script>') && html.includes('&lt;script&gt;'));
  const personalUrl = page.url();
  ok('owner sees edit/delete', (await page.content()).includes('/edit') && (await page.content()).includes('Удалить'));

  // 5. logout A via menu, register/login B
  await page.locator('.menu-button').click();
  await page.click('.menu-dropdown button[type=submit]');
  await page.waitForTimeout(800);
  await page.goto(BASE + '/Account/Register');
  await page.waitForSelector('#Input\\.Email');
  await page.waitForTimeout(400);
  await page.fill('#Input\\.Email', emailB);
  await page.fill('#Input\\.Password', 'User123!Xyz');
  await page.fill('#Input\\.ConfirmPassword', 'User123!Xyz');
  await page.click('main button[type=submit]');
  await page.waitForTimeout(1500);
  await page.goto(BASE + '/Account/Login');
  await page.waitForSelector('#Input\\.Email');
  await page.waitForTimeout(300);
  await page.fill('#Input\\.Email', emailB);
  await page.fill('#Input\\.Password', 'User123!Xyz');
  await page.click('main button[type=submit]');
  await page.waitForTimeout(1500);
  await page.goto(BASE + '/?date=2027-02-10');
  await page.waitForSelector('.calendar-grid');
  await page.waitForTimeout(1000);
  body = await page.textContent('body');
  ok('B does not see A personal event', !body.includes(`Личное ${uniq}`));
  await page.goto(personalUrl);
  await page.waitForTimeout(500);
  body = await page.textContent('body');
  ok('B cannot open A personal event by URL', body.includes('не найдено или недоступно'));
  await page.goto(BASE + '/events/1/edit');
  await page.waitForTimeout(500);
  body = await page.textContent('body');
  ok('B denied editing school event', body.includes('Недостаточно прав'));

  // 6. Admin
  await page.goto(BASE + '/Account/Login');
  await page.waitForSelector('#Input\\.Email');
  await page.waitForTimeout(300);
  await page.fill('#Input\\.Email', 'admin@letovoschedule.local');
  await page.fill('#Input\\.Password', 'Admin123!');
  await page.click('main button[type=submit]');
  await page.waitForTimeout(1500);
  await page.goto(BASE + '/');
  await page.waitForSelector('.calendar-grid');
  await page.waitForTimeout(1000);
  body = await page.textContent('body');
  ok('admin sees add school button', body.includes('Добавить общешкольное мероприятие'));
  // admin calendar shows both seeded events in Dec 2026 (current month per system Dec 2026)
  ok('admin calendar shows school event', body.includes('Новогодний концерт'));

  const schoolTitle = `Школьное ${uniq}`;
  await page.goto(BASE + '/events/add?scope=school');
  await page.waitForSelector('#startsAt');
  await page.waitForTimeout(400);
  await page.fill('#startsAt', '2027-03-01T15:00');
  await page.fill('#title', schoolTitle);
  await page.fill('#description', '**Важно**\n\n1. Первый пункт\n2. Второй пункт');
  await page.click('main button[type=submit]');
  await page.waitForTimeout(1200);
  ok('redirect opens Mar 2027 calendar', (await page.locator('.calendar-month-title').innerText()).includes('Март 2027'));
  body = await page.textContent('body');
  ok('admin sees created school event', body.includes(schoolTitle));
  await page.click('.calendar-day-panel a:has-text("Подробнее")');
  await page.waitForSelector('.event-description');
  const schoolHtml = await page.innerHTML('.event-description');
  ok('school markdown ordered list', schoolHtml.includes('<li>Первый пункт</li>'));
  await page.click('a:has-text("Изменить")');
  await page.waitForSelector('#title');
  await page.fill('#title', schoolTitle + ' (изм.)');
  await page.click('main button[type=submit]');
  await page.waitForTimeout(1200);
  body = await page.textContent('body');
  ok('school event edited', body.includes(schoolTitle + ' (изм.)'));
  ok('edited event in calendar grid', (await page.locator('.calendar-grid').innerText()).includes(schoolTitle + ' (изм.)'));
  // delete it
  await page.click('.calendar-day-panel a:has-text("Подробнее")');
  await page.waitForSelector('button:has-text("Удалить")');
  await page.click('button:has-text("Удалить")');
  await page.waitForTimeout(1200);
  body = await page.textContent('body');
  ok('school event deleted', !body.includes(schoolTitle));
  // personal event deletion by A later maybe skip

  // 7 validation
  await page.goto(BASE + '/events/add');
  await page.waitForSelector('#title');
  await page.waitForTimeout(400);
  await page.fill('#title', '');
  await page.fill('#description', '');
  await page.click('main button[type=submit]');
  await page.waitForTimeout(500);
  body = await page.textContent('body');
  ok('validation messages shown on empty form', body.includes('Укажите название'));

  // 8 live search in list view
  await page.goto(BASE + '/');
  await page.waitForSelector('.calendar-grid');
  await page.click('button:has-text("Список")');
  await page.waitForTimeout(800);
  await page.waitForSelector('table', { timeout: 10000 });
  await page.fill('input[type=search]', 'концерт');
  await page.waitForTimeout(900);
  body = await page.textContent('body');
  ok('live search filters events', body.includes('Новогодний концерт') && !body.includes('Открытый день'));

  // 9 live search in calendar view
  await page.click('button:has-text("Календарь")');
  await page.waitForTimeout(800);
  await page.waitForSelector('.calendar-grid', { timeout: 10000 });
  ok('calendar search result shown', (await page.locator('.calendar-grid').innerText()).includes('Новогодний концерт'));

  console.log(results.join('\n'));
  if (errors.length) console.log('CONSOLE ERRORS:', errors.slice(0, 5));
  await browser.close();
  if (results.some(r => r.startsWith('FAIL'))) process.exit(1);
})();

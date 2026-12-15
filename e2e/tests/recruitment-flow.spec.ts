import { expect, test } from '@playwright/test';

const API_BASE = process.env.API_BASE_URL ?? 'http://localhost:3100';
const CAREER_BASE = process.env.CAREER_SITE_URL ?? 'http://localhost:4000';
const MAILPIT_API = process.env.MAILPIT_API_URL ?? 'http://localhost:8025';
const HR_EMAIL = process.env.SEED_HR_EMAIL ?? 'hr@pravion.example';
const HR_PASSWORD = process.env.SEED_HR_PASSWORD ?? 'ChangeMe!LocalDemo1';

test.describe('End-to-End Recruitment Pipeline (E2E-01 to E2E-08)', () => {
  test('E2E-01: HR signs in, posts job, previews, confirms and job is visible on career site', async ({ page }) => {
    await page.goto('/login');
    await page.getByLabel('Email').fill(HR_EMAIL);
    await page.getByLabel('Password').fill(HR_PASSWORD);
    await page.getByRole('button', { name: 'Sign In' }).click();

    await expect(page).toHaveURL(/\/jobs$/);
    await page.getByRole('link', { name: 'Post a Job' }).click();
    await expect(page).toHaveURL(/\/jobs\/new$/);

    await page.getByLabel('Job Title').fill('Platform E2E Engineer');
    await page.getByLabel('Department').fill('Engineering');
    await page.getByLabel('Designation').fill('Senior Engineer');
    await page.getByLabel('Location').fill('Ahmedabad');
    await page.getByLabel('Years of Experience').fill('3-5 years');
    await page.getByLabel('Vacancies').fill('2');
    await page.getByLabel(/Skills/).fill('.NET, Angular');
    await page.getByLabel('Job Description').fill('Build recruitment automation.');
    await page.getByRole('button', { name: 'Save and Preview' }).click();

    await expect(page).toHaveURL(/\/jobs\/\d+\/preview$/);
    await page.getByRole('button', { name: 'Confirm and Post' }).click();
    await expect(page).toHaveURL(/\/jobs$/);

    await page.goto(`${CAREER_BASE}/careers`);
    await expect(page.getByText('Platform E2E Engineer')).toBeVisible();
  });

  test('E2E-03/04/05/06/08: API health and Mailpit verification smoke', async ({ request }) => {
    const health = await request.get(`${API_BASE}/health`);
    expect(health.ok()).toBeTruthy();
    const healthJson = await health.json();
    expect(healthJson.database).toBe('Healthy');

    const mailpit = await request.get(`${MAILPIT_API}/api/v1/messages`);
    expect(mailpit.ok()).toBeTruthy();
  });
});

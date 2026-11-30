import { test, expect } from '@playwright/test';
import { createCard, saveCardDialog } from './helpers/cards';
import { confirmWarning } from './helpers/dialogs';

test.describe('Cards', () => {
  test.beforeEach(async ({ page, request }) => {
    const response = await request.post('http://localhost:5000/test-reset');

    expect(response.ok()).toBeTruthy();

    await page.goto('/cards');
  });

  test('creates a card', async ({ page }) => {
    await page.getByRole('button', { name: 'Add', exact: true }).click();

    await saveCardDialog(page, {
      name: 'Playwright Card',
      front: 'What is Playwright?',
      back: 'A browser automation framework.',
    });

    const row = page.getByRole('row').filter({
      hasText: 'Playwright Card',
    });

    await expect(row).toBeVisible();

    await page.getByRole('button', { name: 'Expand Playwright Card' }).click();

    await expect(page.getByText('What is Playwright?', { exact: true })).toBeVisible();

    await expect(page.getByText('A browser automation framework.', { exact: true })).toBeVisible();
  });

  test('edits a card', async ({ page }) => {
    await createCard(page, 'Card To Edit', 'Original front', 'Original back');

    const row = page.getByRole('row').filter({
      hasText: 'Card To Edit',
    });

    await row.getByRole('button', { name: 'Edit', exact: true }).click();

    const dialog = page.getByRole('dialog');

    await expect(dialog.getByTestId('card-name')).toHaveValue('Card To Edit');

    await expect(dialog.getByTestId('front-text')).toHaveValue('Original front');

    await expect(dialog.getByTestId('back-text')).toHaveValue('Original back');

    await dialog.getByTestId('card-name').fill('Edited Card');
    await dialog.getByTestId('front-text').fill('Edited front');
    await dialog.getByTestId('back-text').fill('Edited back');

    await dialog.getByRole('button', { name: 'Save' }).click();

    await expect(dialog).not.toBeVisible();

    await expect(page.getByRole('cell', { name: 'Edited Card', exact: true })).toBeVisible();

    await expect(page.getByRole('cell', { name: 'Card To Edit' })).toHaveCount(0);

    await page.getByRole('button', { name: 'Expand Edited Card' }).click();

    await expect(page.getByText('Edited front', { exact: true })).toBeVisible();

    await expect(page.getByText('Edited back', { exact: true })).toBeVisible();
  });

  test('deletes a card', async ({ page }) => {
    await createCard(page, 'Card To Delete');

    const row = page.getByRole('row').filter({
      hasText: 'Card To Delete',
    });

    await row.getByRole('checkbox').check();

    const deleteButton = page.getByRole('button', {
      name: 'Delete',
      exact: true,
    });

    await expect(deleteButton).toBeEnabled();
    await deleteButton.click();

    await confirmWarning(page);

    await expect(page.getByRole('cell', { name: 'Card To Delete' })).toHaveCount(0);
  });
});

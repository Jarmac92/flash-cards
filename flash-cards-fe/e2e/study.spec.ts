import { test, expect, Page } from '@playwright/test';
import { createCard } from './helpers/cards';
import { createDeck } from './helpers/decks';
import { confirmWarning } from './helpers/dialogs';

async function createStudyDeck(page: Page) {
  await page.goto('/decks');

  await createDeck(page, 'Study Deck', 'Deck used for study tests');

  await page.goto('/cards');

  await createCard(page, 'Study Card', 'Study front', 'Study back', ['Study Deck']);
}

async function selectStudyDeck(page: Page, deckName: string) {
  await page.getByTestId('study-deck-select').click();

  await page
    .getByRole('option', {
      name: deckName,
      exact: true,
    })
    .click();
}

test.describe('Study', () => {
  test.beforeEach(async ({ page, request }) => {
    const response = await request.post('http://localhost:5000/test-reset');

    expect(response.ok()).toBeTruthy();

    await page.clock.install({
      time: new Date('2026-10-07T12:00:00'),
    });

    await createStudyDeck(page);

    await page.goto('/study');
  });

  test('reviews a card', async ({ page }) => {
    await selectStudyDeck(page, 'Study Deck');

    await expect(page.getByText('Study Card', { exact: true })).toBeVisible();

    await expect(page.getByText('Study front', { exact: true })).toBeVisible();

    await page
      .getByRole('button', {
        name: 'Day',
        exact: true,
      })
      .click();

    await expect(
      page.getByText('No cards to study.', {
        exact: true,
      }),
    ).toBeVisible();
  });

  test('resets the deck', async ({ page }) => {
    await page.clock.install({
      time: new Date('2026-10-07T12:00:00'),
    });

    await selectStudyDeck(page, 'Study Deck');

    await expect(page.getByText('Study Card', { exact: true })).toBeVisible();

    await page
      .getByRole('button', {
        name: 'Day',
        exact: true,
      })
      .click();

    await expect(page.getByText('No cards to study.', { exact: true })).toBeVisible();

    await page
      .getByRole('button', {
        name: 'Reset',
        exact: true,
      })
      .click();

    await confirmWarning(page);

    await expect(page.getByText('No cards to study.', { exact: true })).toBeVisible();

    await page.clock.fastForward('24:00:01');

    await page.reload();

    await expect(page.getByText('Study Card', { exact: true })).toBeVisible();

    await expect(page.getByText('Study front', { exact: true })).toBeVisible();
  });
});

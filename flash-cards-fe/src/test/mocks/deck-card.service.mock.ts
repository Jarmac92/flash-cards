export function createMockDeckCardService() {
    return {
        refresh: vi.fn(),
        getDeckCardsByCard: vi.fn(),
        getDeckCardsByDeck: vi.fn()
    }
}
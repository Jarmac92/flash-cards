export function createMockSyncService(){
    return {
        requestSync: vi.fn(),
        runSync: vi.fn(),
        getCurrentSequence: vi.fn(),
        setCurrentSequence: vi.fn(),
        getChanges: vi.fn(),
        handleSyncUpdate: vi.fn(),
        handlePull: vi.fn(),
        handleDelete: vi.fn(),
        fullSync: vi.fn(),
        getQueue: vi.fn(),
        addToQueue: vi.fn(),
        deleteFromQueue: vi.fn(),
        syncQueue: vi.fn(),
        handleRequest: vi.fn(),
    }
}
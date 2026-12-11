import { apiClient } from '../api/client.ts';
import { WordStorage } from './WordStorage.ts';
import { StoredWord } from './types.ts';

export class ApiWordStorage implements WordStorage {
  async add(word: StoredWord): Promise<void> {
    await this.addMany([word]);
  }

  async addMany(words: StoredWord[], deckId?: string): Promise<number> {
    if (words.length === 0) return 0;
    const { data } = await apiClient.post<{ importedCount: number }>('/api/collection/import', words, {
      params: deckId ? { deckId } : undefined,
    });
    return data.importedCount;
  }

  async getAll(): Promise<StoredWord[]> {
    const { data } = await apiClient.get<StoredWord[]>('/api/collection');

    return data.map((card) => ({
      ...card,
      id: card.externalId,
      addedAt: card.addedAt ?? '',
    }));
  }

  async remove(_id: string): Promise<void> {
    throw new Error('Removing cloud cards is not implemented yet.');
  }
}

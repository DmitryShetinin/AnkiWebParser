import React, { useEffect, useMemo, useState } from 'react';
import { apiClient } from '../../api/client.ts';
import { CollectionCardDto } from './types';

interface LibraryMeaning extends CollectionCardDto { selectedForStudy: boolean }

const VocabularyLibrarySection: React.FC = () => {
  const [meanings, setMeanings] = useState<LibraryMeaning[]>([]);
  const [expanded, setExpanded] = useState<string | null>(null);
  const [query, setQuery] = useState('');
  const [error, setError] = useState('');

  const load = async () => {
    try { const { data } = await apiClient.get<LibraryMeaning[]>('/api/collection/library'); setMeanings(data); setError(''); }
    catch { setError('Не удалось загрузить библиотеку. Войдите в аккаунт и проверьте подключение.'); }
  };
  useEffect(() => { void load(); }, []);

  const groups = useMemo(() => {
    const filtered = meanings.filter(item => item.word.toLowerCase().includes(query.trim().toLowerCase()));
    return Object.entries(filtered.reduce<Record<string, LibraryMeaning[]>>((acc, item) => { (acc[item.word] ??= []).push(item); return acc; }, {}));
  }, [meanings, query]);

  const toggle = async (meaning: LibraryMeaning) => {
    const next = !meaning.selectedForStudy;
    setMeanings(prev => prev.map(item => item.externalId === meaning.externalId ? { ...item, selectedForStudy: next } : item));
    try {
      await apiClient.put(`/api/collection/library/${encodeURIComponent(meaning.externalId)}/selection`, next);
      window.dispatchEvent(new CustomEvent('vocabulary-selection-changed'));
    } catch { setMeanings(prev => prev.map(item => item.externalId === meaning.externalId ? { ...item, selectedForStudy: !next } : item)); setError('Не удалось сохранить выбор значения.'); }
  };

  return <section style={{ padding: '1.5rem', color: 'var(--text)', background: 'var(--surface)', borderRadius: '16px', minHeight: '70vh' }}>
    <h1 style={{ marginTop: 0 }}>Моя библиотека слов</h1>
    <input value={query} onChange={e => setQuery(e.target.value)} placeholder="Поиск слов…" style={{ width: '100%', padding: '0.8rem', boxSizing: 'border-box', marginBottom: '1rem' }} />
    {error && <p role="alert">{error}</p>}
    {groups.map(([word, entries]) => <article key={word} style={{ borderBottom: '1px solid var(--border)', padding: '0.5rem 0' }}>
      <button onClick={() => setExpanded(expanded === word ? null : word)} aria-expanded={expanded === word} style={{ display: 'flex', width: '100%', justifyContent: 'space-between', padding: '0.8rem', border: 0, background: 'transparent', color: 'var(--text)', cursor: 'pointer', fontSize: '1.1rem' }}>
        <strong>{expanded === word ? '▼' : '▶'} {word}</strong><span>{entries.filter(x => x.selectedForStudy).length} / {entries.length} выбрано</span>
      </button>
      {expanded === word && <div style={{ display: 'grid', gap: '0.65rem', padding: '0.25rem 1rem 1rem' }}>{entries.map((meaning, index) => <label key={meaning.externalId} style={{ display: 'flex', gap: '0.75rem', alignItems: 'flex-start', padding: '0.8rem', borderRadius: '10px', background: meaning.selectedForStudy ? 'color-mix(in srgb, var(--primary) 12%, var(--surface))' : 'var(--bg)' }}>
        <input type="checkbox" checked={meaning.selectedForStudy} onChange={() => void toggle(meaning)} />
        <span><b>{index + 1}. {meaning.partOfSpeech}</b><br />{meaning.definition}{meaning.examples?.[0] && <small style={{ display: 'block', color: 'var(--text-secondary)', marginTop: '0.35rem' }}>{meaning.examples[0]}</small>}</span>
      </label>)}</div>}
    </article>)}
    {!error && groups.length === 0 && <p>Пока нет слов. Найдите слово, чтобы добавить его в библиотеку.</p>}
  </section>;
};
export default VocabularyLibrarySection;

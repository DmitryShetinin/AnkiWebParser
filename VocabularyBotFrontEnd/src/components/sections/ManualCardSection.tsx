import React, { useState } from 'react';
import type { DictionaryCard } from '../../words/types.ts';

const empty = { word: '', partOfSpeech: 'noun', definition: '', example: '', synonyms: '', antonyms: '', relatedWords: '' };

const ManualCardSection: React.FC<{ onSave: (card: DictionaryCard) => Promise<number> }> = ({ onSave }) => {
  const [form, setForm] = useState(empty);
  const [saving, setSaving] = useState(false);
  const [message, setMessage] = useState('');
  const update = (field: keyof typeof empty, value: string) => setForm(current => ({ ...current, [field]: value }));
  const save = async (event: React.FormEvent) => {
    event.preventDefault();
    if (!form.word.trim() || !form.definition.trim()) return;
    setSaving(true); setMessage('');
    const list = (value: string) => value.split(',').map(part => part.trim()).filter(Boolean);
    try {
      const count = await onSave({
        word: form.word.trim(), partOfSpeech: form.partOfSpeech, definition: form.definition.trim(),
        externalId: `manual-${Date.now()}-${Math.random().toString(36).slice(2)}`,
        examples: form.example.trim() ? [form.example.trim()] : [], synonyms: list(form.synonyms),
        antonyms: list(form.antonyms), relatedWords: list(form.relatedWords),
      });
      setMessage(count ? 'Карточка добавлена в коллекцию.' : 'Карточка уже есть в коллекции.');
      if (count) setForm(empty);
    } catch { setMessage('Не удалось сохранить карточку. Проверь подключение и вход в аккаунт.'); }
    finally { setSaving(false); }
  };
  return <section className="manual-card-page">
    <header className="page-header"><div><h1 className="page-title">Добавить карточку</h1><p className="page-subtitle">Заполни слово и его данные</p></div></header>
    <form className="manual-card-editor" onSubmit={save}>
      <label>Слово<input required value={form.word} onChange={e => update('word', e.target.value)} placeholder="например, appreciate" /></label>
      <label>Part of speech<select value={form.partOfSpeech} onChange={e => update('partOfSpeech', e.target.value)}>{['noun','verb','adjective','adverb','pronoun','preposition','conjunction','interjection','other'].map(p => <option key={p}>{p}</option>)}</select></label>
      <label className="manual-full">Значение<textarea required value={form.definition} onChange={e => update('definition', e.target.value)} /></label>
      <label className="manual-full">Пример<textarea value={form.example} onChange={e => update('example', e.target.value)} /></label>
      <label>Синонимы<input value={form.synonyms} onChange={e => update('synonyms', e.target.value)} placeholder="через запятую" /></label>
      <label>Антонимы<input value={form.antonyms} onChange={e => update('antonyms', e.target.value)} placeholder="через запятую" /></label>
      <label className="manual-full">Связанные слова<input value={form.relatedWords} onChange={e => update('relatedWords', e.target.value)} placeholder="через запятую" /></label>
      <div className="manual-full manual-form-footer">{message && <span role="status">{message}</span>}<button className="ui-primary-button" disabled={saving}>{saving ? 'Сохраняю…' : 'Сохранить карточку'}</button></div>
    </form>
  </section>;
};
export default ManualCardSection;

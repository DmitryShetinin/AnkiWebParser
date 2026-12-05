import React, { useMemo } from 'react';
import type { StoredWord } from '../../words/types.ts';

interface StatisticsSectionProps { cards: StoredWord[]; deckCount: number | null; }

const StatisticsSection: React.FC<StatisticsSectionProps> = ({ cards, deckCount }) => {
  const parts = useMemo(() => {
    const counts = new Map<string, number>();
    cards.forEach(card => {
      const key = card.partOfSpeech?.trim() || 'Не указано';
      counts.set(key, (counts.get(key) ?? 0) + 1);
    });
    return [...counts.entries()].sort((a, b) => b[1] - a[1]);
  }, [cards]);
  const uniqueWords = useMemo(() => new Set(cards.map(card => card.word.trim().toLocaleLowerCase())).size, [cards]);
  const maxCount = Math.max(1, ...parts.map(([, count]) => count));

  return (
    <section className="statistics-page">
      <header className="page-header"><div><h1 className="page-title">Статистика</h1><p className="page-subtitle">Сводка по карточкам, которые ты выбрал для изучения</p></div></header>
      <div className="statistics-overview">
        <article className="statistics-card ui-panel"><span className="dashboard-stat-icon purple">▤</span><small>Карточек на доске</small><strong>{cards.length}</strong></article>
        <article className="statistics-card ui-panel"><span className="dashboard-stat-icon blue">◈</span><small>Уникальных слов</small><strong>{uniqueWords}</strong></article>
        <article className="statistics-card ui-panel"><span className="dashboard-stat-icon green">▱</span><small>Колоды</small><strong>{deckCount ?? '—'}</strong></article>
      </div>
      <section className="statistics-breakdown ui-panel">
        <div><h2 className="ui-panel-title">Части речи</h2><p>Распределение карточек на доске</p></div>
        {parts.length ? <div className="statistics-bars">{parts.map(([part, count]) => <div className="statistics-bar-row" key={part}>
          <span>{part}</span><div className="statistics-bar-track"><div style={{ width: `${(count / maxCount) * 100}%` }} /></div><strong>{count}</strong>
        </div>)}</div> : <div className="dashboard-recent-empty">Добавь слова, чтобы увидеть статистику.</div>}
      </section>
    </section>
  );
};

export default StatisticsSection;

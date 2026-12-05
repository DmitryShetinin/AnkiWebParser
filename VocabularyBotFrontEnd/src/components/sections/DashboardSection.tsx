import React from 'react';
import { StoredWord } from '../../words/types.ts';
import type { Deck } from './DeckManagerSection.tsx';

interface DashboardSectionProps {
  cards: StoredWord[];
  notificationCount: number;
  isAuthenticated: boolean;
  decks: Deck[];
  userName?: string;
  onNavigate: (id: string) => void;
  onOpenDeck: (id: string) => void;
}

const DashboardSection: React.FC<DashboardSectionProps> = ({ cards, notificationCount, isAuthenticated, decks, userName, onNavigate, onOpenDeck }) => {
  return (
    <section className="dashboard-page">
      <header className="page-header">
        <div>
          <h1 className="page-title">Добро пожаловать{userName ? `, ${userName}` : ''} 👋</h1>
          <p className="page-subtitle">Продолжим пополнять словарь и повторять изученное?</p>
        </div>
        <button className="ui-secondary-button dashboard-search-shortcut" onClick={() => onNavigate('search')}>⌕ <span>Найти слово</span></button>
      </header>

      <div className="dashboard-stats">
        <article className="dashboard-stat ui-panel">
          <div className="dashboard-stat-label"><span className="dashboard-stat-icon purple">▤</span>Карточек на доске</div>
          <div className="dashboard-stat-value">{cards.length}</div>
          <button className="ui-primary-button" onClick={() => onNavigate('flashcards')} disabled={cards.length === 0}>Начать обучение <span>→</span></button>
        </article>
        <article className="dashboard-stat ui-panel">
          <div className="dashboard-stat-label"><span className="dashboard-stat-icon blue">▱</span>Мои колоды</div>
          <div className="dashboard-stat-value">{isAuthenticated ? decks.length : '—'}</div>
          <button className="ui-secondary-button" onClick={() => onNavigate('decks')}>Открыть колоды <span>→</span></button>
        </article>
        <article className="dashboard-stat ui-panel">
          <div className="dashboard-stat-label"><span className="dashboard-stat-icon green">✦</span>Событий в истории</div>
          <div className="dashboard-stat-value">{notificationCount}</div>
          <span className="dashboard-stat-note">Поиск слов и действия за сеанс</span>
        </article>
      </div>

      <div className="dashboard-middle">
        <section className="dashboard-panel ui-panel">
          <div className="dashboard-panel-heading">
            <div><h2 className="ui-panel-title">Продолжить обучение</h2><p>Выбери карточку и проверь, что помнишь</p></div>
            <button className="text-action" onClick={() => onNavigate('flashcards')}>Открыть <span>→</span></button>
          </div>
          {cards.length > 0 ? (
            <button className="dashboard-study-card" onClick={() => onNavigate('flashcards')}>
              <span className="dashboard-study-label">СЛЕДУЮЩЕЕ СЛОВО</span>
              <strong>{cards[0].word}</strong>
              <span>{cards[0].partOfSpeech || 'Карточка для повторения'}</span>
              <span className="dashboard-study-arrow">→</span>
            </button>
          ) : (
            <div className="dashboard-empty"><span>✦</span><strong>Пока нечего повторять</strong><p>Найди первое слово — его карточка появится здесь.</p><button className="ui-primary-button" onClick={() => onNavigate('search')}>Найти слово</button></div>
          )}
        </section>

        <section className="dashboard-panel ui-panel dashboard-actions-panel">
          <h2 className="ui-panel-title">Быстрые действия</h2>
          <button className="dashboard-action" onClick={() => onNavigate('search')}><span className="dashboard-action-icon purple">＋</span><span><strong>Добавить слово</strong><small>Найти значение и примеры</small></span><b>→</b></button>
          <button className="dashboard-action" onClick={() => onNavigate('decks')}><span className="dashboard-action-icon blue">▱</span><span><strong>Мои колоды</strong><small>Просмотреть сохранённое</small></span><b>→</b></button>
          <button className="dashboard-action" onClick={() => onNavigate('stats')}><span className="dashboard-action-icon green">↗</span><span><strong>Статистика</strong><small>Посмотреть состав словаря</small></span><b>→</b></button>
        </section>
      </div>

      <section className="dashboard-recent">
        <div className="dashboard-panel-heading">
          <div><h2 className="ui-panel-title">Недавние колоды</h2><p>{isAuthenticated ? 'Твои наборы слов' : 'Войди в аккаунт, чтобы хранить колоды в облаке'}</p></div>
          {decks.length > 0 && <button className="text-action" onClick={() => onNavigate('decks')}>Все колоды <span>→</span></button>}
        </div>
        {decks.length > 0 ? <div className="dashboard-deck-grid">
          {decks.slice(0, 4).map((deck, index) => (
            <button key={deck.id} className="dashboard-deck-card" onClick={() => onOpenDeck(deck.id)}>
              <span className={`dashboard-deck-icon tone-${index % 4}`}>▱</span>
              <strong>{deck.name}</strong>
              <small>{deck.cards.length} {deck.cards.length === 1 ? 'карточка' : 'карточек'}</small>
            </button>
          ))}
        </div> : <div className="dashboard-recent-empty">{isAuthenticated ? 'Колоды появятся здесь после добавления слов.' : 'Добавляй слова локально или войди, чтобы пользоваться облачными колодами.'}</div>}
      </section>
    </section>
  );
};

export default DashboardSection;

import React, { useState, useMemo, useCallback, useEffect, useRef } from 'react';
import { styles } from '../sections/styles/DeckManagerSection.styles.ts';
import './DeckManagerSection.css';
import { apiClient } from '../../api/client.ts';

// ─── Типы ─────────────────────────────────────────────────────────────────────
export interface DeckCard {
  id: string;
  word: string;
  partOfSpeech: string;
  definition: string;
  externalId?: string;
  examples: string[];
  synonyms: string[];
  antonyms: string[];
  relatedWords: string[];
  addedAt?: string;
  selectedForStudy?: boolean;
}

export interface Deck {
  id: string;
  name: string;
  description?: string;
  cards: DeckCard[];
}

// ─── Моковые данные ─────────────────────────────────────────────────────────
const PAGE_SIZE_OPTIONS = [6, 12, 24];
const MEANINGS_PAGE_SIZE = 4;

// ─── Компонент ───────────────────────────────────────────────────────────────
interface DeckManagerSectionProps {
  isActive?: boolean;
  openDeckId?: string | null;
  onDeckOpened?: () => void;
}

const DeckManagerSection: React.FC<DeckManagerSectionProps> = ({ isActive = true, openDeckId, onDeckOpened }) => {
  const [decks, setDecks] = useState<Deck[]>([]);
  const [activeDeckId, setActiveDeckId] = useState<string | null>(null);
  const [searchQuery, setSearchQuery] = useState('');
  const [currentPage, setCurrentPage] = useState(1);
  const [pageSize, setPageSize] = useState(6);
  const cardsWrapperRef = useRef<HTMLDivElement>(null);
  const [showOnlyMarked, setShowOnlyMarked] = useState(false);
  const [openMeaningGroup, setOpenMeaningGroup] = useState<DeckCard[] | null>(null);
  const [meaningPage, setMeaningPage] = useState(1);
  const [studyCardIds, setStudyCardIds] = useState<Set<string>>(new Set());
  const [pendingMeaningIds, setPendingMeaningIds] = useState<Set<string>>(new Set());
  const [selectionError, setSelectionError] = useState<string | null>(null);
  const [isCreatingDeck, setIsCreatingDeck] = useState(false);
  const [newDeckName, setNewDeckName] = useState('');
  const [newDeckDescription, setNewDeckDescription] = useState('');
  const [deckCreateError, setDeckCreateError] = useState<string | null>(null);
  const [isSavingDeck, setIsSavingDeck] = useState(false);
  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  useEffect(() => {
    if (!isActive) return;
    let cancelled = false;
    let requestVersion = 0;

    const loadDecks = async () => {
      const version = ++requestVersion;
      try {
        const { data } = await apiClient.get<Deck[]>('/api/decks');
        if (cancelled || version !== requestVersion) return;
        setDecks(data);
        setLoadError(null);
      } catch (error) {
        if (cancelled || version !== requestVersion) return;
        setLoadError(error.response?.status === 401
          ? 'Войдите в аккаунт, чтобы открыть колоды из базы данных.'
          : 'Не удалось загрузить колоды из базы данных. Проверьте подключение к серверу.');
      } finally {
        if (!cancelled && version === requestVersion) setIsLoading(false);
      }
    };

    void loadDecks();
    window.addEventListener('vocabulary-decks-changed', loadDecks);

    return () => {
      cancelled = true;
      window.removeEventListener('vocabulary-decks-changed', loadDecks);
    };
  }, [isActive]);

  useEffect(() => {
    let cancelled = false;
    apiClient.get<Array<{ externalId: string }>>('/api/collection')
      .then(({ data }) => {
        if (!cancelled) setStudyCardIds(new Set(data.map(card => card.externalId)));
      })
      .catch(error => {
        if (!cancelled) {
          console.error('Could not load cards currently on the study board:', error);
          setSelectionError('Не удалось загрузить карточки доски для синхронизации отметок.');
        }
      });
    return () => { cancelled = true; };
  }, []);

  // Активная колода
  const activeDeck = useMemo(
    () => decks.find((deck) => deck.id === activeDeckId) || null,
    [activeDeckId, decks]
  );

  useEffect(() => {
    if (!isActive || !openDeckId || !decks.some(deck => deck.id === openDeckId)) return;
    setActiveDeckId(openDeckId);
    setSearchQuery('');
    setShowOnlyMarked(false);
    setCurrentPage(1);
    onDeckOpened?.();
  }, [decks, isActive, onDeckOpened, openDeckId]);

  // Фильтрация карточек
  const filteredGroups = useMemo(() => {
    if (!activeDeck) return [];

    const grouped = new Map<string, DeckCard[]>();
    [...activeDeck.cards].sort((a, b) => (a.addedAt ?? '').localeCompare(b.addedAt ?? '')).forEach((card) => {
      const key = card.word.trim().toLocaleLowerCase();
      const group = grouped.get(key) ?? [];
      group.push(card);
      grouped.set(key, group);
    });

    const query = searchQuery.trim().toLowerCase();
    return [...grouped.values()].filter((group) => {
      const matchesQuery = !query || group.some((card) => card.word.toLowerCase().includes(query)
        || card.definition.toLowerCase().includes(query)
        || card.examples?.some((example) => example.toLowerCase().includes(query)));
      const mainCardId = group[0].externalId ?? group[0].id;
      const matchesMarked = !showOnlyMarked || studyCardIds.has(mainCardId);
      return matchesQuery && matchesMarked;
    });
  }, [activeDeck, searchQuery, showOnlyMarked, studyCardIds]);

  // Пагинация
  const totalPages = Math.max(1, Math.ceil(filteredGroups.length / pageSize));

  useEffect(() => {
    setCurrentPage(page => Math.min(page, totalPages));
  }, [totalPages]);

  // Сброс страницы при изменении фильтров
  const resetPage = useCallback(() => {
    setCurrentPage(1);
  }, []);

  const handleSearchChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    setSearchQuery(e.target.value);
    resetPage();
  };

  const handleClearSearch = () => {
    setSearchQuery('');
    resetPage();
  };

  const handleDeckClick = (deckId: string) => {
    if (activeDeckId === deckId) {
      setActiveDeckId(null);
      setSearchQuery('');
      setShowOnlyMarked(false);
    } else {
      setActiveDeckId(deckId);
      setSearchQuery('');
      setShowOnlyMarked(false);
    }
    resetPage();
  };

  const handleCreateDeck = async (event: React.FormEvent) => {
    event.preventDefault();
    const name = newDeckName.trim();
    if (!name || isSavingDeck) return;
    setIsSavingDeck(true);
    setDeckCreateError(null);
    try {
      const { data: createdDeck } = await apiClient.post<Deck>('/api/decks', {
        name,
        description: newDeckDescription.trim() || null,
      });
      setDecks(current => [...current, createdDeck].sort((a, b) => a.name.localeCompare(b.name)));
      setActiveDeckId(createdDeck.id);
      setNewDeckName('');
      setNewDeckDescription('');
      setIsCreatingDeck(false);
      window.dispatchEvent(new CustomEvent('vocabulary-decks-changed'));
    } catch (error) {
      const response = (error as { response?: { status?: number; data?: { message?: string } } }).response;
      setDeckCreateError(response?.status === 409
        ? 'Колода с таким названием уже есть.'
        : response?.data?.message ?? 'Не удалось создать колоду. Проверь подключение и вход в аккаунт.');
    } finally {
      setIsSavingDeck(false);
    }
  };

  // Текущие карточки для отображения
  const paginatedGroups = useMemo(() => {
    const start = (currentPage - 1) * pageSize;
    return filteredGroups.slice(start, start + pageSize);
  }, [filteredGroups, currentPage, pageSize]);

  const goToPage = (page: number) => {
    setCurrentPage(Math.max(1, Math.min(totalPages, page)));
    cardsWrapperRef.current?.scrollTo({ top: 0, behavior: 'smooth' });
  };

  const openMeanings = (group: DeckCard[]) => {
    setMeaningPage(1);
    setOpenMeaningGroup(group);
  };

  const setMeaningSelected = async (card: DeckCard, selected: boolean) => {
    const externalId = card.externalId ?? card.id;
    if (pendingMeaningIds.has(externalId)) return;

    setSelectionError(null);
    setPendingMeaningIds(current => new Set(current).add(externalId));
    try {
      const savedDestinationId = localStorage.getItem('decks.destinationId');
      const destinationDeckId = decks.some(deck => deck.id === savedDestinationId) ? savedDestinationId : null;
      await apiClient.put(`/api/collection/library/${encodeURIComponent(externalId)}/selection`, { selected, deckId: destinationDeckId });
      const { data: boardCards } = await apiClient.get<Array<{ externalId: string }>>('/api/collection');
      const selectedIds = new Set(boardCards.map(item => item.externalId));
      setStudyCardIds(selectedIds);
      const updateFromBoard = (item: DeckCard) => ({
        ...item,
        selectedForStudy: selectedIds.has(item.externalId ?? item.id),
      });
      setOpenMeaningGroup(group => group?.map(updateFromBoard) ?? null);
      setDecks(current => current.map(deck => ({ ...deck, cards: deck.cards.map(updateFromBoard) })));
      window.dispatchEvent(new CustomEvent('vocabulary-selection-changed'));
    } catch (error) {
      console.error('Could not update meaning selection:', error);
      const response = (error as { response?: { status?: number; data?: { detail?: string; title?: string } } }).response;
      const reason = response?.data?.detail ?? response?.data?.title;
      setSelectionError(response
        ? `Сервер отклонил выбор (HTTP ${response.status ?? 'ошибка'}).${reason ? ` ${reason}` : ''}`
        : 'Сервер недоступен. Проверьте, что бэкенд запущен.');
    } finally {
      setPendingMeaningIds(current => {
        const next = new Set(current);
        next.delete(externalId);
        return next;
      });
    }
  };

  const otherMeanings = openMeaningGroup?.slice(1) ?? [];
  const meaningTotalPages = Math.max(1, Math.ceil(otherMeanings.length / MEANINGS_PAGE_SIZE));
  const paginatedMeanings = otherMeanings.slice((meaningPage - 1) * MEANINGS_PAGE_SIZE, meaningPage * MEANINGS_PAGE_SIZE);

  useEffect(() => {
    setMeaningPage(page => Math.min(page, meaningTotalPages));
  }, [meaningTotalPages]);

  if (!activeDeck) return (
    <section className="decks-overview-page">
      <header className="decks-overview-header">
        <div><h1>Мои колоды</h1><p>Выбери колоду, чтобы открыть карточки</p></div>
        <button type="button" className="decks-create-button" onClick={() => { setIsCreatingDeck(value => !value); setDeckCreateError(null); }}>
          {isCreatingDeck ? 'Отмена' : '+ Новая колода'}
        </button>
      </header>
      {isCreatingDeck && <form className="decks-create-form" onSubmit={handleCreateDeck}>
        <label>Название колоды<input autoFocus maxLength={120} required value={newDeckName} onChange={event => setNewDeckName(event.target.value)} placeholder="Например, English B2" /></label>
        <label>Описание<input maxLength={500} value={newDeckDescription} onChange={event => setNewDeckDescription(event.target.value)} placeholder="Необязательно" /></label>
        {deckCreateError && <p className="decks-create-error" role="alert">{deckCreateError}</p>}
        <button type="submit" className="decks-create-submit" disabled={isSavingDeck}>{isSavingDeck ? 'Создаю…' : 'Создать колоду'}</button>
      </form>}
      {isLoading && <div className="decks-overview-message">Загружаю колоды…</div>}
      {loadError && <div className="decks-overview-message">{loadError}</div>}
      {!isLoading && !loadError && decks.length === 0 && <div className="decks-overview-message">Сохрани первую карточку, чтобы появилась колода.</div>}
      <div className="decks-overview-grid">
        {decks.map((deck, index) => <button key={deck.id} className="decks-overview-card" onClick={() => handleDeckClick(deck.id)}>
          <span className={`decks-overview-icon tone-${index % 4}`}>{index % 2 ? '▤' : '#'}</span>
          <span className="decks-overview-copy"><strong>{deck.name}</strong><small>{deck.cards.length} карточек</small></span>
          <span className="decks-overview-badge">{deck.cards.length}</span>
        </button>)}
      </div>
    </section>
  );

  return (
    <div className="deck-manager-root" style={styles.container}>
      {/* Основная область */}
      <main style={styles.main}>
        {!activeDeck ? (
          <div style={styles.placeholder}>
            <div style={styles.placeholderIcon}>🃏</div>
            <div style={styles.placeholderText}>
              {loadError || (isLoading
                ? 'Загружаю колоды…'
                : decks.length > 0
                  ? 'Выберите колоду слева, чтобы увидеть карточки'
                  : 'Сохраните первую карточку, чтобы создать колоду.')}
            </div>
          </div>
        ) : (
          <div style={styles.deckContent}>
            {/* Заголовок колоды */}
            <div className="deck-header" style={styles.deckHeader}>
              <div>
                <button type="button" className="deck-back-button" onClick={() => handleDeckClick(activeDeck.id)}>← Вернуться к списку колод</button>
                <h1 style={styles.deckTitle}>{activeDeck.name}</h1>
                <p style={styles.deckSubtitle}>{activeDeck.description || ''}</p>
              </div>
              <label className="filter-checkbox" style={styles.filterCheckbox}>
                <input
                  type="checkbox"
                  checked={showOnlyMarked}
                  onChange={(e) => {
                    setShowOnlyMarked(e.target.checked);
                    resetPage();
                  }}
                />
                Показывать только на доске
              </label>
            </div>

            {/* Поиск */}
            <div style={styles.searchBox}>
              <input
                type="text"
                placeholder="Поиск по слову, определению или примеру..."
                value={searchQuery}
                onChange={handleSearchChange}
                style={styles.searchInput}
              />
              {searchQuery && (
                <button style={styles.clearButton} onClick={handleClearSearch}>
                  ✕
                </button>
              )}
            </div>

            {/* Информация о количестве */}
            <div style={styles.resultsInfo}>
              Найдено: {filteredGroups.length} слов из {activeDeck.cards.length} значений
            </div>

            {/* Обёртка для списка карточек с прокруткой */}
            <div ref={cardsWrapperRef} className="decks-cards-scroll" style={styles.cardsWrapper}>
              <div className="deck-cards-list" style={styles.cardsList}>
                {paginatedGroups.length === 0 ? (
                  <div style={styles.noResults}>Ничего не найдено</div>
                ) : (
                  paginatedGroups.map((group) => {
                    const card = group[0];
                    return <div key={card.id} role={group.length > 1 ? 'button' : undefined} tabIndex={group.length > 1 ? 0 : undefined}
                      onClick={() => group.length > 1 && openMeanings(group)}
                      onKeyDown={(event) => { if (group.length > 1 && (event.key === 'Enter' || event.key === ' ')) openMeanings(group); }}
                      className={`deck-flashcard${studyCardIds.has(card.externalId ?? card.id) ? ' deck-flashcard-selected' : ''}`}
                      style={{ ...styles.cardItem, cursor: group.length > 1 ? 'pointer' : 'default' }}>
                      <span className="deck-flashcard-count" aria-label={`${group.length} значений`}>{group.length}</span>
                      <div className="deck-flashcard-top" style={styles.cardTop}>
                        <input
                          type="checkbox"
                          className="deck-flashcard-checkbox"
                          checked={studyCardIds.has(card.externalId ?? card.id)}
                          disabled={pendingMeaningIds.has(card.externalId ?? card.id)}
                          onClick={(event) => event.stopPropagation()}
                          onChange={(event) => void setMeaningSelected(card, event.target.checked)}
                        />
                        <span style={styles.cardWord}>{card.word}</span>
                        <span style={styles.cardPos}>{card.partOfSpeech || ''}</span>
                      </div>
                      <div className="deck-flashcard-definition" style={styles.cardDefinition}>{card.definition}</div>
                    </div>;
                  })
                )}
              </div>
            </div>

            {/* Пагинация – всегда внизу */}
            <div style={styles.pagination} aria-label="Страницы колоды">
                <label className="deck-pagination-size" style={styles.pageSizeControl}>
                  На странице
                  <select
                    value={pageSize}
                    onChange={event => {
                      setPageSize(Number(event.target.value));
                      setCurrentPage(1);
                    }}
                    style={styles.pageSizeSelect}
                    aria-label="Количество карточек на странице"
                  >
                    {PAGE_SIZE_OPTIONS.map(size => <option key={size} value={size}>{size}</option>)}
                  </select>
                </label>
                <div className="deck-pagination-center">
                  <button className="deck-page-arrow" disabled={currentPage <= 1} onClick={() => goToPage(currentPage - 1)} aria-label="Предыдущая страница">‹</button>
                  <span className="deck-page-indicator" aria-live="polite">{currentPage} <span>/</span> {totalPages}</span>
                  <button className="deck-page-arrow" disabled={currentPage >= totalPages} onClick={() => goToPage(currentPage + 1)} aria-label="Следующая страница">›</button>
                </div>
                <span className="deck-pagination-summary">{filteredGroups.length} карточек</span>
            </div>
          </div>
        )}
      </main>
      {openMeaningGroup && <div role="presentation" onMouseDown={(event) => { if (event.target === event.currentTarget) setOpenMeaningGroup(null); }} style={{ position: 'fixed', inset: 0, zIndex: 2000, background: 'rgba(15, 23, 42, 0.58)', display: 'flex', alignItems: 'center', justifyContent: 'center', padding: '1rem' }}>
        <section className="meaning-dialog" role="dialog" aria-modal="true" aria-labelledby="meaning-group-title" style={{ width: 'min(720px, 100%)', height: 'min(85vh, 800px)', background: 'var(--surface)', color: 'var(--text)', borderRadius: '16px', padding: '1.5rem', boxShadow: '0 24px 80px rgba(0,0,0,.28)' }}>
          <header style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: '1rem', borderBottom: '1px solid var(--border)', paddingBottom: '1rem', marginBottom: '1rem' }}>
            <h2 id="meaning-group-title" style={{ margin: 0 }}>{openMeaningGroup[0].word}</h2>
            <button aria-label="Закрыть" onClick={() => setOpenMeaningGroup(null)} style={styles.pageButton}>✕</button>
          </header>
          <div className="meaning-dialog-content">
          <article style={{ ...styles.cardItem, marginBottom: '1.25rem' }}>
            <label style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: '1rem' }}>
              <strong>Главное значение · {openMeaningGroup[0].partOfSpeech}</strong>
              <input
                type="checkbox"
                aria-label="Добавить основное значение на доску"
                checked={studyCardIds.has(openMeaningGroup[0].externalId ?? openMeaningGroup[0].id)}
                disabled={pendingMeaningIds.has(openMeaningGroup[0].externalId ?? openMeaningGroup[0].id)}
                onChange={event => void setMeaningSelected(openMeaningGroup[0], event.target.checked)}
              />
            </label>
            <div>{openMeaningGroup[0].definition}</div>
          </article>
          <div className="meaning-section-heading">
            <div>
              <h3 id="other-meanings-title">Другие значения</h3>
              <p>{otherMeanings.length} дополнительных значений</p>
            </div>
            {otherMeanings.length > 0 && <span>{meaningPage} / {meaningTotalPages}</span>}
          </div>
          {selectionError && <p role="alert" style={{ color: 'var(--danger, #b42318)' }}>{selectionError}</p>}
          {otherMeanings.length === 0 ? (
            <div className="meaning-empty">У этого слова пока нет других значений.</div>
          ) : (
            <div className="meaning-cards-grid">{paginatedMeanings.map((card, index) => {
              const meaningNumber = (meaningPage - 1) * MEANINGS_PAGE_SIZE + index + 2;
              return <article key={card.id} className="meaning-card">
                <label className="meaning-card-label">
                  <span><span className="meaning-card-number">{String(meaningNumber).padStart(2, '0')}</span><strong>{card.partOfSpeech || `Значение ${meaningNumber}`}</strong></span>
                  <input type="checkbox" aria-label={`Добавить значение ${meaningNumber} на доску`} checked={studyCardIds.has(card.externalId ?? card.id)} disabled={pendingMeaningIds.has(card.externalId ?? card.id)} onChange={event => void setMeaningSelected(card, event.target.checked)} />
                </label>
                <div className="meaning-card-definition">{card.definition}</div>
                {card.examples[0] && <div className="meaning-card-example">{card.examples[0]}</div>}
              </article>;
            })}</div>
          )}
          </div>
          {otherMeanings.length > 0 && <nav className="meaning-pagination" aria-label="Страницы других значений">
            <button type="button" disabled={meaningPage <= 1} onClick={() => setMeaningPage(page => Math.max(1, page - 1))}>Назад</button>
            <span>Страница {meaningPage} из {meaningTotalPages}</span>
            <button type="button" disabled={meaningPage >= meaningTotalPages} onClick={() => setMeaningPage(page => Math.min(meaningTotalPages, page + 1))}>Далее</button>
          </nav>}
        </section>
      </div>}
    </div>
  );
};

export default DeckManagerSection;

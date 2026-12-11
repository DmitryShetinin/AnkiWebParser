import React, { useCallback, useEffect, useMemo, useState } from 'react';

import Sidebar from '../components/Sidebar.tsx';
import ProgramSection from '../components/sections/ProgramSection.tsx';
import SettingsSection from '../components/sections/SettingsSection.tsx';
import AboutSection from '../components/sections/AboutSection.tsx';
import RegistrationSection from '../components/sections/RegistrationSection.tsx';
import InstructionSection from '../components/sections/InstructionSection.tsx';
import { useAuth } from '../auth/AuthProvider.tsx';

import FlashcardBoard from '../components/sections/FlashcardBoard.tsx';
import type { Flashcard } from '../components/sections/FlashcardBoard.tsx';
import { apiClient } from '../api/client.ts';
import { LocalWordStorage } from '../words/LocalWordStorage.ts';
import { ApiWordStorage } from '../words/ApiWordStorage.ts';
import type { DictionaryCard, StoredWord } from '../words/types.ts';
import DeckManagerSection from '../components/sections/DeckManagerSection.tsx';
import type { Deck } from '../components/sections/DeckManagerSection.tsx';
import DashboardSection from '../components/sections/DashboardSection.tsx';
import StatisticsSection from '../components/sections/StatisticsSection.tsx';
import ManualCardSection from '../components/sections/ManualCardSection.tsx';

const wordStorage = new LocalWordStorage();
const apiWordStorage = new ApiWordStorage();

const firstMeaningPerWord = (cards: StoredWord[]): StoredWord[] => {
  const firstByWord = new Map<string, StoredWord>();
  cards.forEach((card) => {
    const key = card.word.trim().toLocaleLowerCase();
    if (!firstByWord.has(key)) firstByWord.set(key, card);
  });
  return [...firstByWord.values()];
};

export interface Notification {
  id: number;
  word: string;
  type: 'success' | 'error' | 'info';
  time: string;
  message: string;
  details?: string[];
}

export interface MenuItem {
  id: string;
  title: string;
  emoji: string;
  component: React.ReactNode;
  badge?: number;
}

interface StudyCardResponse extends DictionaryCard {
  state: string;
  step: number | null;
  stability: number | null;
  difficulty: number | null;
  due: string;
  lastReview: string | null;
  retrievability: number;
}

function WordSearch() {
  const { isAuthenticated, user } = useAuth();
  const [notifications, setNotifications] = useState<Notification[]>([]);
  const [collection, setCollection] = useState<StoredWord[]>([]);
  const [dueCards, setDueCards] = useState<StoredWord[]>([]);
  const [decks, setDecks] = useState<Deck[]>([]);
  const [requestedDeckId, setRequestedDeckId] = useState<string | null>(null);
  const [activeMenu, setActiveMenu] = useState<string>('home');
  const [sidebarCollapsed, setSidebarCollapsed] = useState(() => window.matchMedia('(max-width: 680px)').matches);

  const refreshDueCards = useCallback(async () => {
    if (!isAuthenticated) {
      setDueCards([]);
      return;
    }
    const { data } = await apiClient.get<StudyCardResponse[]>('/api/study/due');
    setDueCards(data.map(({ externalId, ...card }) => ({
      ...card,
      externalId,
      id: externalId,
      addedAt: '',
    })));
  }, [isAuthenticated]);

  useEffect(() => {
    const savedTheme = localStorage.getItem('theme');
    document.documentElement.dataset.theme = savedTheme === 'light' ? 'light' : 'dark';
  }, []);

  useEffect(() => {
    if (!isAuthenticated) {
      setDecks([]);
      return;
    }
    let cancelled = false;
    const loadDecks = () => {
      void apiClient.get<Deck[]>('/api/decks')
        .then(({ data }) => { if (!cancelled) setDecks(data); })
        .catch((error) => console.error('Не удалось загрузить колоды:', error));
    };
    loadDecks();
    window.addEventListener('vocabulary-decks-changed', loadDecks);
    return () => {
      cancelled = true;
      window.removeEventListener('vocabulary-decks-changed', loadDecks);
    };
  }, [isAuthenticated]);

  useEffect(() => {
    const loadCollection = async () => {
      if (!isAuthenticated) {
        setCollection(firstMeaningPerWord(await wordStorage.getAll()));
        return;
      }

      setCollection(await apiWordStorage.getAll());
    };

    void loadCollection();
  }, [isAuthenticated]);

  useEffect(() => {
    if (!isAuthenticated) return;

    const refreshStudyCollection = () => {
      void apiWordStorage.getAll()
        .then(setCollection)
        .catch((error) => console.error('Не удалось обновить карточки для изучения:', error));
    };

    window.addEventListener('vocabulary-selection-changed', refreshStudyCollection);
    return () => window.removeEventListener('vocabulary-selection-changed', refreshStudyCollection);
  }, [isAuthenticated]);

  useEffect(() => {
    if (!isAuthenticated) {
      setDueCards([]);
      return;
    }
    const reloadDueCards = () => {
      void refreshDueCards().catch(error => console.error('Не удалось загрузить очередь повторения:', error));
    };
    reloadDueCards();
    window.addEventListener('vocabulary-selection-changed', reloadDueCards);
    return () => window.removeEventListener('vocabulary-selection-changed', reloadDueCards);
  }, [isAuthenticated, refreshDueCards]);

  useEffect(() => {
    if (isAuthenticated && activeMenu === 'auth') {
      setActiveMenu('home');
    }
  }, [activeMenu, isAuthenticated]);

  const addCardsToCollection = async (cards: DictionaryCard[]) => {
    if (isAuthenticated) {
      const savedDestinationId = localStorage.getItem('decks.destinationId');
      const destinationDeckId = decks.some(deck => deck.id === savedDestinationId) ? savedDestinationId ?? undefined : undefined;
      const importedCount = await apiWordStorage.addMany(cards.map((card) => ({
        ...card,
        id: card.externalId,
        addedAt: new Date().toISOString(),
      })), destinationDeckId);
      const studyCards = await apiWordStorage.getAll();
      setCollection(studyCards);
      await refreshDueCards();
      window.dispatchEvent(new CustomEvent('vocabulary-decks-changed'));
      return importedCount;
    }

    const storedBeforeImport = await wordStorage.getAll();
    const existingIds = new Set(storedBeforeImport.map((card) => card.externalId));
    const cardsToAdd = cards
      .filter((card) => !existingIds.has(card.externalId))
      .map((card) => ({
        ...card,
        id: card.externalId,
        addedAt: new Date().toISOString(),
      }));
    await Promise.all(cardsToAdd.map((card) => wordStorage.add(card)));
    const storedCards = await wordStorage.getAll();
    setCollection(firstMeaningPerWord(storedCards));
    return cardsToAdd.length;
  };

  const flashcards: Flashcard[] = useMemo(() => (isAuthenticated ? dueCards : collection).map((card) => ({
    id: card.id,
    front: card.word,
    back: {
      meaning: card.definition,
      example: card.examples[0],
      partOfSpeech: card.partOfSpeech,
      synonyms: card.synonyms,
      antonyms: card.antonyms,
      relatedWords: card.relatedWords,
    },
  })), [collection, dueCards, isAuthenticated]);

  const reviewFlashcard = async (cardId: string, rating: 'again' | 'hard' | 'good' | 'easy', reviewDurationMs: number) => {
    await apiClient.post('/api/study/reviews', { externalId: cardId, rating, reviewDurationMs });
    await refreshDueCards();
  };

  const addNotification = (
    notification: Omit<Notification, 'id' | 'time'>
  ) => {
    const newNotification: Notification = {
      id: Date.now(),
      time: new Date().toLocaleTimeString(),
      ...notification,
    };

    setNotifications((prev) => [newNotification, ...prev]);
  };

  const clearNotifications = () => {
    setNotifications([]);
  };

  const toggleSidebar = () => {
    setSidebarCollapsed((prev) => !prev);
  };

  const openDeck = (deckId: string) => {
    setRequestedDeckId(deckId);
    setActiveMenu('decks');
  };

  const menuItems: MenuItem[] = [
    {
      id: 'home',
      title: 'Главная',
      emoji: '⌂',
      component: <DashboardSection
        cards={collection}
        notificationCount={notifications.length}
        decks={decks}
        isAuthenticated={isAuthenticated}
        userName={user?.username}
        onNavigate={setActiveMenu}
        onOpenDeck={openDeck}
      />,
    },
    {
      id: 'flashcards',
      title: 'Обучение',
      emoji: '◉',
      component: <FlashcardBoard cards={flashcards} onAddWords={() => setActiveMenu('search')} onCardReviewed={isAuthenticated ? reviewFlashcard : undefined} />,
    },
    {
      id: 'decks',
      title: 'Колоды',
      emoji: '▱',
      component: null,
    },
    {
      id: 'search',
      title: 'Поиск слов',
      emoji: '⌕',
      component: (
        <ProgramSection
          notifications={notifications}
          addNotification={addNotification}
          clearNotifications={clearNotifications}
          api={apiClient}
          onAddCards={addCardsToCollection}
        />
      ),
      badge: notifications.length > 0 ? notifications.length : undefined,
    },
    { id: 'add-card', title: 'Добавить карточку', emoji: '＋', component: <ManualCardSection onSave={async card => addCardsToCollection([card])} /> },
    {
      id: 'stats',
      title: 'Статистика',
      emoji: '▥',
      component: <StatisticsSection cards={collection} deckCount={isAuthenticated ? decks.length : null} />,
    },

    // 👇 НОВЫЙ ПУНКТ МЕНЮ — КАРТОЧКИ


    {
      id: 'settings',
      title: 'Настройки',
      emoji: '⚙',
      component: (
        <SettingsSection
          decks={decks}
          api={apiClient}
          isAuthenticated={isAuthenticated}
        />
      ),
    },


    ...(!isAuthenticated ? [{
      id: 'auth',
      title: 'Войти / Регистрация',
      emoji: '👤',
      component: <RegistrationSection />,
    }] : []),

  ];

  const activeComponent = menuItems.find(
    (item) => item.id === activeMenu
  )?.component;

  return (
    <div className="workspace-shell">

      <Sidebar
        menuItems={menuItems}
        activeMenu={activeMenu}
        setActiveMenu={setActiveMenu}
        collapsed={sidebarCollapsed}
        onToggle={toggleSidebar}
      />

      <main className={`workspace-main${sidebarCollapsed ? ' is-collapsed' : ''}`}>
        <button className={`workspace-sidebar-toggle${sidebarCollapsed ? ' is-collapsed' : ''}`} onClick={toggleSidebar} title={sidebarCollapsed ? 'Показать меню' : 'Скрыть меню'} aria-label={sidebarCollapsed ? 'Показать меню' : 'Скрыть меню'}>
          {sidebarCollapsed ? '☰' : '‹'}
        </button>

        <div className={`workspace-page${activeMenu === 'decks' || activeMenu === 'flashcards' ? ' is-full-height' : ''}${activeMenu === 'search' ? ' program-page' : ''}${activeMenu === 'settings' ? ' settings-page' : ''}${['instructions', 'about', 'auth'].includes(activeMenu) ? ' utility-page' : ''}`}>
          <div className="deck-route-slot" hidden={activeMenu !== 'decks'}>
            <DeckManagerSection
              isActive={activeMenu === 'decks'}
              openDeckId={requestedDeckId}
              onDeckOpened={() => setRequestedDeckId(null)}
            />
          </div>
          {activeMenu !== 'decks' && activeComponent}
        </div>

      </main>

    </div>
  );
}

export default WordSearch;

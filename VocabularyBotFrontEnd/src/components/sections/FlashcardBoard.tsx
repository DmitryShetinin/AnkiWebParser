import React, { useState, useEffect, useRef, useCallback } from 'react';
import './FlashcardBoard.css';

export interface Flashcard {
  id: string;
  front: string;
  back: {
    meaning: string;
    example?: string;
    partOfSpeech?: string;
    synonyms?: string[];
    antonyms?: string[];
    relatedWords?: string[];
  };
}

type StudyMode = 'active' | 'passive';
type StudyRating = 'again' | 'hard' | 'good' | 'easy';

interface FlashcardBoardProps {
  cards: Flashcard[];
  onAddWords?: () => void;
  onCardReviewed?: (cardId: string, rating: StudyRating, reviewDurationMs: number) => Promise<void>;
}

const modeStorageKey = 'study.mode';

const FlashcardBoard: React.FC<FlashcardBoardProps> = ({ cards, onAddWords, onCardReviewed }) => {
  const [currentIndex, setCurrentIndex] = useState(0);
  const [isFlipped, setIsFlipped] = useState(false);
  const [isCompleted, setIsCompleted] = useState(false);
  const [isSavingReview, setIsSavingReview] = useState(false);
  const [reviewError, setReviewError] = useState('');
  const [studyMode, setStudyMode] = useState<StudyMode>(() =>
    localStorage.getItem(modeStorageKey) === 'active' ? 'active' : 'passive'
  );
  const reviewStartedAt = useRef(Date.now());

  const currentCard = cards[currentIndex];
  const back = currentCard?.back;
  const progress = cards.length > 0 ? ((currentIndex + (isFlipped ? 0.5 : 0)) / cards.length) * 100 : 0;

  useEffect(() => {
    setCurrentIndex(0);
    setIsFlipped(false);
    setIsCompleted(false);
    setReviewError('');
  }, [cards]);

  useEffect(() => {
    reviewStartedAt.current = Date.now();
  }, [currentCard?.id]);

  const handleFlip = useCallback(() => {
    if (!isFlipped) setIsFlipped(true);
  }, [isFlipped]);

  const handleModeChange = (mode: StudyMode) => {
    setStudyMode(mode);
    localStorage.setItem(modeStorageKey, mode);
    setIsFlipped(false);
    reviewStartedAt.current = Date.now();
  };

  const handleRating = useCallback(async (rating: StudyRating) => {
    if (!currentCard || isSavingReview) return;
    setReviewError('');
    if (onCardReviewed) {
      setIsSavingReview(true);
      try {
        await onCardReviewed(currentCard.id, rating, Date.now() - reviewStartedAt.current);
      } catch (error) {
        console.error('Не удалось сохранить повторение:', error);
        setReviewError('Не удалось сохранить ответ. Попробуй ещё раз.');
      } finally {
        setIsSavingReview(false);
      }
      return;
    }

    if (currentIndex < cards.length - 1) {
      setCurrentIndex(index => index + 1);
      setIsFlipped(false);
    } else {
      setIsCompleted(true);
    }
  }, [cards.length, currentCard, currentIndex, isSavingReview, onCardReviewed]);

  const reset = () => {
    setCurrentIndex(0);
    setIsFlipped(false);
    setIsCompleted(false);
  };

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if (cards.length === 0 || isCompleted || ['INPUT', 'TEXTAREA', 'SELECT', 'BUTTON'].includes((event.target as HTMLElement)?.tagName)) return;
      if (event.code === 'Space') {
        event.preventDefault();
        handleFlip();
      } else if (isFlipped && event.key === '1') void handleRating('again');
      else if (isFlipped && event.key === '2') void handleRating('hard');
      else if (isFlipped && event.key === '3') void handleRating('good');
      else if (isFlipped && event.key === '4') void handleRating('easy');
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [cards.length, handleFlip, handleRating, isCompleted, isFlipped]);

  if (!cards || cards.length === 0) {
    return (
      <div className="study-empty-state">
        <div aria-hidden="true">✦</div>
        <h1>Пока нечего повторять</h1>
        <p>Сейчас нет карточек, срок повторения которых наступил.</p>
        {onAddWords && <button className="study-primary-button" onClick={onAddWords}>Найти слово <span>→</span></button>}
      </div>
    );
  }

  if (isCompleted) {
    return (
      <div className="study-completed-card">
        <div className="study-completed-icon" aria-hidden="true">🎉</div>
        <h2>Поздравляю!</h2>
        <p>Все карточки пройдены. Отличная работа!</p>
        <button className="study-primary-button" onClick={reset}>Начать заново</button>
      </div>
    );
  }

  return (
    <div className="study-board-root">
      <header className="study-view-header">
        <div>
          <h1>Текущая сессия</h1>
          <p>Вспоминай значение и повторяй в своём темпе</p>
        </div>
        <div className="study-header-controls">
          <div className="study-mode-toggle" role="group" aria-label="Режим обучения">
            <button type="button" className={studyMode === 'active' ? 'is-selected' : ''} aria-pressed={studyMode === 'active'} onClick={() => handleModeChange('active')}>Активный запас</button>
            <button type="button" className={studyMode === 'passive' ? 'is-selected' : ''} aria-pressed={studyMode === 'passive'} onClick={() => handleModeChange('passive')}>Пассивный</button>
          </div>
          <span className="study-view-count">{cards.length} {cards.length === 1 ? 'карточка' : 'карточек'}</span>
        </div>
      </header>

      <main className="study-session-panel">
        <div className="study-session-topline">
          <div className="study-session-title"><span aria-hidden="true">◈</span> Карточка {currentIndex + 1}</div>
          <div className="study-progress-count">{currentIndex + 1} / {cards.length}</div>
        </div>
        <div className="study-progress-track" aria-label={`Прогресс ${currentIndex + 1} из ${cards.length}`}>
          <div className="study-progress-fill" style={{ width: `${progress}%` }} />
        </div>

        <section className={`study-question-box${isFlipped ? ' is-answer' : ''}`} onClick={isFlipped ? undefined : handleFlip} aria-label={isFlipped ? 'Ответ карточки' : 'Вопрос карточки'}>
          <span className="study-question-tag">{isFlipped ? 'Ответ' : 'Вопрос'}</span>
          {!isFlipped && studyMode === 'active' && back && (
            <div className="study-prompt study-prompt-meaning">
              <span className="study-prompt-caption">Meaning</span>
              <div>{back.meaning}</div>
            </div>
          )}
          {!isFlipped && studyMode === 'passive' && currentCard && back && (
            <div className="study-prompt study-prompt-passive">
              <div className="study-prompt-word">{currentCard.front}</div>
              {back.example && <div className="study-prompt-example" dangerouslySetInnerHTML={{ __html: back.example }} />}
            </div>
          )}
          {isFlipped && currentCard && back && (
            <div className="study-answer-content">
              {studyMode === 'active' && <h2 className="study-answer-word">{currentCard.front}</h2>}
              {studyMode === 'active' && back.partOfSpeech && <span className="study-answer-pos">{back.partOfSpeech}</span>}
              {studyMode === 'passive' && (
                <div className="study-answer-block">
                  <div className="study-answer-label">📖 Meaning</div>
                  <div className="study-answer-meaning">{back.meaning}</div>
                </div>
              )}
              {studyMode === 'passive' && back.partOfSpeech && (
                <div className="study-answer-block">
                  <div className="study-answer-label">Part of speech</div>
                  <div className="study-answer-meaning">{back.partOfSpeech}</div>
                </div>
              )}
              {studyMode === 'active' && back.example && (
                <div className="study-answer-block">
                  <div className="study-answer-label">✎ Example</div>
                  <div className="study-answer-example" dangerouslySetInnerHTML={{ __html: back.example }} />
                </div>
              )}
              {back.synonyms && back.synonyms.length > 0 && <div className="study-answer-block"><div className="study-answer-label">🔄 Synonyms</div><div className="study-answer-chips">{back.synonyms.map(word => <span className="synonym" key={word}>{word}</span>)}</div></div>}
              {back.antonyms && back.antonyms.length > 0 && <div className="study-answer-block"><div className="study-answer-label">⚡ Antonyms</div><div className="study-answer-chips">{back.antonyms.map(word => <span className="antonym" key={word}>{word}</span>)}</div></div>}
              {back.relatedWords && back.relatedWords.length > 0 && <div className="study-answer-block"><div className="study-answer-label">🔗 Related words</div><div className="study-answer-chips">{back.relatedWords.map(word => <span className="related" key={word}>{word}</span>)}</div></div>}
            </div>
          )}
        </section>

        {!isFlipped && <button className="study-reveal-button" onClick={handleFlip}><span aria-hidden="true">◉</span> Показать ответ <kbd>Space</kbd></button>}

        <div className="study-rating-buttons" aria-label="Оцени ответ">
          <button type="button" className="study-rate-button rate-again" disabled={!isFlipped || isSavingReview} onClick={() => void handleRating('again')}>Снова <kbd>1</kbd></button>
          <button type="button" className="study-rate-button rate-hard" disabled={!isFlipped || isSavingReview} onClick={() => void handleRating('hard')}>Трудно <kbd>2</kbd></button>
          <button type="button" className="study-rate-button rate-good" disabled={!isFlipped || isSavingReview} onClick={() => void handleRating('good')}>Нормально <kbd>3</kbd></button>
          <button type="button" className="study-rate-button rate-easy" disabled={!isFlipped || isSavingReview} onClick={() => void handleRating('easy')}>Легко <kbd>4</kbd></button>
        </div>
        {reviewError && <p className="study-review-error" role="alert">{reviewError}</p>}
      </main>
    </div>
  );
};

export default FlashcardBoard;

// src/components/FlashcardBoard.tsx
import React, { useState, useEffect, useRef, useCallback } from 'react';
import { styles } from '../../components/sections/styles/FlashcardBoard.styles.ts';
import { CardStyle, getFlashcardTheme } from '../flashcardTheme.ts';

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

interface FlashcardBoardProps {
  cards: Flashcard[];
  cardStyle: CardStyle;
  onAddWords?: () => void;
  onCardReviewed?: (cardId: string, rating: 'again' | 'hard' | 'good' | 'easy', reviewDurationMs: number) => Promise<void>;
}

const FlashcardBoard: React.FC<FlashcardBoardProps> = ({ cards, cardStyle, onAddWords, onCardReviewed }) => {
  const [currentIndex, setCurrentIndex] = useState(0);
  const [isFlipped, setIsFlipped] = useState(false);
  const [isCompleted, setIsCompleted] = useState(false);
  const [isSavingReview, setIsSavingReview] = useState(false);
  const [reviewError, setReviewError] = useState('');
  const reviewStartedAt = useRef(Date.now());

  const currentCard = cards[currentIndex];
  const theme = getFlashcardTheme(cardStyle);
  const themeVariables = {
    '--card-background': theme.background,
    '--card-text': theme.textColor,
    '--card-meaning': theme.meaningColor,
    '--card-accent': theme.accentColor,
    '--card-secondary': theme.secondaryAccent,
    '--card-border': theme.border,
    '--card-shadow': theme.boxShadow,
    '--card-radius': theme.borderRadius,
    '--card-decor-top': theme.decorTop,
    '--card-decor-bottom': theme.decorBottom,
    '--card-badge-background': theme.badgeBg,
    '--card-badge-border': theme.badgeBorder,
    '--card-badge-color': theme.badgeColor,
    '--card-syn-background': theme.chipSynBg,
    '--card-syn-border': theme.chipSynBorder,
    '--card-syn-color': theme.chipSynColor,
    '--card-ant-background': theme.chipAntBg,
    '--card-ant-border': theme.chipAntBorder,
    '--card-ant-color': theme.chipAntColor,
    '--card-rel-background': theme.chipRelBg,
    '--card-rel-border': theme.chipRelBorder,
    '--card-rel-color': theme.chipRelColor,
  } as React.CSSProperties;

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

  const handleRating = useCallback(async (rating: 'again' | 'hard' | 'good' | 'easy') => {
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
      setCurrentIndex(currentIndex + 1);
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
      } else if (isFlipped && event.key === '1') handleRating('again');
      else if (isFlipped && event.key === '2') handleRating('hard');
      else if (isFlipped && event.key === '3') handleRating('good');
      else if (isFlipped && event.key === '4') handleRating('easy');
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [cards.length, currentCard?.id, handleFlip, handleRating, isCompleted, isFlipped]);

  if (!cards || cards.length === 0) {
    return (
      <div className="study-empty-state" style={styles.emptyState}>
        <div style={styles.emptyIcon}>✦</div>
        <h1>Пока нечего повторять</h1>
        <p style={styles.emptyText}>Сейчас нет карточек, срок повторения которых наступил.</p>
        {onAddWords && <button className="ui-primary-button" onClick={onAddWords}>Найти слово <span>→</span></button>}
      </div>
    );
  }

  if (isCompleted) {
    return (
      <div style={{ ...styles.completedContainer, ...themeVariables }}>
        <div style={styles.completedIcon}>🎉</div>
        <h2 style={styles.completedTitle}>Поздравляю!</h2>
        <p style={styles.completedText}>Все карточки пройдены. Отличная работа!</p>
        <button onClick={reset} style={styles.resetButton}>
          Начать заново
        </button>
      </div>
    );
  }

  const back = currentCard.back;
  const progress = ((currentIndex + (isFlipped ? 0.5 : 0)) / cards.length) * 100;

  return (
    <div className="study-board-root" style={{ ...styles.container, ...themeVariables }}>
      {/* Прогресс */}
      <header className="study-view-header">
        <div><h1>Обучение</h1><p>Повторяй слова в своём темпе</p></div>
        <span className="study-view-count">{cards.length} {cards.length === 1 ? 'карточка' : 'карточек'}</span>
      </header>

      <div style={styles.progressContainer}>
        <div style={styles.progressHeader}>
          <span style={styles.progressLabel}>Прогресс</span>
          <span style={styles.progressText}>
            {currentIndex + 1} / {cards.length}
          </span>
        </div>
        <div style={styles.progressBar}>
          <div style={{ ...styles.progressFill, width: `${progress}%` }} />
        </div>
      </div>

      {/* Карточка */}
      <div style={styles.cardWrapper} onClick={handleFlip}>
        <div style={styles.cardInner}>
          {/* ЛИЦЕВАЯ СТОРОНА */}
          <div style={{ ...styles.cardFront, display: isFlipped ? 'none' : 'flex' }}>
            <div style={styles.frontDecorTop} />
            <div style={styles.frontDecorBottom} />
            <div style={styles.frontContent}>
              <div style={styles.cardWord}>{currentCard.front}</div>

              {back.partOfSpeech && (
                <div style={styles.frontPosBadge}>{back.partOfSpeech}</div>
              )}

              {back.example && (
                <div
                  dangerouslySetInnerHTML={{ __html: back.example }}
                  style={styles.frontExample}
                />
              )}

              <div style={styles.flipHint}>👆 Нажми, чтобы перевернуть</div>
            </div>
          </div>

          {/* ОБРАТНАЯ СТОРОНА */}
          <div style={{ ...styles.cardBack, display: isFlipped ? 'flex' : 'none' }}>
            <div style={styles.backHeader}>
              <div style={styles.backWord}>{currentCard.front}</div>
              {back.partOfSpeech && (
                <div style={styles.backPosBadge}>{back.partOfSpeech}</div>
              )}
            </div>

            <div style={styles.backScroll}>
              <div style={styles.block}>
                <div style={styles.label}>
                  <span style={styles.labelIcon}>📖</span>
                  <span>Meaning</span>
                </div>
                <div style={styles.meaningText}>{back.meaning}</div>
              </div>

              {back.synonyms && back.synonyms.length > 0 && (
                <div style={styles.block}>
                  <div style={styles.label}>
                    <span style={styles.labelIcon}>🔄</span>
                    <span>Synonyms</span>
                  </div>
                  <div style={styles.chipContainer}>
                    {back.synonyms.map((syn) => (
                      <span key={syn} style={styles.chipSyn}>
                        {syn}
                      </span>
                    ))}
                  </div>
                </div>
              )}

              {back.antonyms && back.antonyms.length > 0 && (
                <div style={styles.block}>
                  <div style={styles.label}>
                    <span style={styles.labelIcon}>⚡</span>
                    <span>Antonyms</span>
                  </div>
                  <div style={styles.chipContainer}>
                    {back.antonyms.map((ant) => (
                      <span key={ant} style={styles.chipAnt}>
                        {ant}
                      </span>
                    ))}
                  </div>
                </div>
              )}

              {back.relatedWords && back.relatedWords.length > 0 && (
                <div style={styles.block}>
                  <div style={styles.label}>
                    <span style={styles.labelIcon}>🔗</span>
                    <span>Related Words</span>
                  </div>
                  <div style={styles.chipContainer}>
                    {back.relatedWords.map((rel) => (
                      <span key={rel} style={styles.chipRel}>
                        {rel}
                      </span>
                    ))}
                  </div>
                </div>
              )}
            </div>
          </div>
        </div>
      </div>

      {!isFlipped && <button className="study-reveal-button" onClick={handleFlip}>Показать ответ <kbd>Space</kbd></button>}

      {/* Кнопки управления */}
      <div style={styles.actionsContainer}>
        <button
          style={styles.btnAgain}
          disabled={!isFlipped || isSavingReview}
          onClick={() => handleRating('again')}
        >
          <span style={styles.btnIcon}>🔄</span>
          <span>Снова <kbd>1</kbd></span>
        </button>
        <button
          style={styles.btnBad}
          disabled={!isFlipped || isSavingReview}
          onClick={() => handleRating('hard')}
        >
          <span style={styles.btnIcon}>⚡</span>
          <span>Трудно <kbd>2</kbd></span>
        </button>
        <button
          style={styles.btnGood}
          disabled={!isFlipped || isSavingReview}
          onClick={() => handleRating('good')}
        >
          <span style={styles.btnIcon}>✅</span>
          <span>Знаю <kbd>3</kbd></span>
        </button>
        <button
          style={{ ...styles.btnGood, background: 'linear-gradient(135deg, #3b82f6 0%, #1d4ed8 100%)' }}
          disabled={!isFlipped || isSavingReview}
          onClick={() => handleRating('easy')}
        >
          <span style={styles.btnIcon}>🚀</span>
          <span>Легко <kbd>4</kbd></span>
        </button>
      </div>
      {reviewError && <p role="alert" style={{ color: '#ef4444', textAlign: 'center' }}>{reviewError}</p>}
    </div>
  );
};

export default FlashcardBoard;

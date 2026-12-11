import React, { useState } from 'react';
import { styles } from './styles/SettingsSection.styles.ts';
import CardPreview from '../CardPreview.tsx';
import { CardStyle, getSavedCardStyle } from '../flashcardTheme.ts';

interface SettingsSectionProps {
  onCardStyleChange: (style: CardStyle) => void;
  fullWidth?: boolean;
}

const SettingsSection: React.FC<SettingsSectionProps> = ({
  onCardStyleChange,
  fullWidth = false,
}) => {
  const [settings, setSettings] = useState({
    synonymsLimit: Number(localStorage.getItem('dictionary.maxSynonyms') ?? 5),
    antonymsLimit: Number(localStorage.getItem('dictionary.maxAntonyms') ?? 3),
    relatedLimit: Number(localStorage.getItem('dictionary.maxRelatedWords') ?? 5),
    examplesLimit: Number(localStorage.getItem('dictionary.maxExamples') ?? 2),
    cardStyle: getSavedCardStyle() as CardStyle,
    theme: localStorage.getItem('theme') === 'light' ? 'Light' : 'Dark',
  });

  const [isSaved, setIsSaved] = useState(false);

  const handleChange = (field: string, value: any) => {
    setSettings((prev) => ({ ...prev, [field]: value }));
    setIsSaved(false);
  };

  const handleSave = () => {
    localStorage.setItem('dictionary.maxSynonyms', String(settings.synonymsLimit));
    localStorage.setItem('dictionary.maxAntonyms', String(settings.antonymsLimit));
    localStorage.setItem('dictionary.maxRelatedWords', String(settings.relatedLimit));
    localStorage.setItem('dictionary.maxExamples', String(settings.examplesLimit));
    setIsSaved(true);
    setTimeout(() => setIsSaved(false), 3000);
  };

  const handleThemeChange = (theme: string) => {
    handleChange('theme', theme);
    const themeValue = theme === 'Dark' ? 'dark' : theme === 'Light' ? 'light' : 'light';
    document.documentElement.dataset.theme = themeValue;
    localStorage.setItem('theme', themeValue);
  };

  return (
    <section className="settings-layout">
      <header className="page-header settings-heading">
        <div><h1 className="page-title">Настройки</h1><p className="page-subtitle">Настрой словарь и внешний вид карточек</p></div>
      </header>
      <div className="settings-card" style={styles.container(fullWidth)}>

      {/* Dictionary Section */}
      <div style={styles.section}>
        <h3 style={styles.sectionTitle}>Словарь</h3>
        <div style={styles.row}>
          <span style={styles.label}>Синонимы</span>
          <input
            type="number"
            min="0"
            max="50"
            value={settings.synonymsLimit}
            onChange={(e) => handleChange('synonymsLimit', parseInt(e.target.value) || 0)}
            style={styles.numberInput}
          />
        </div>
        <div style={styles.row}>
          <span style={styles.label}>Антонимы</span>
          <input
            type="number"
            min="0"
            max="50"
            value={settings.antonymsLimit}
            onChange={(e) => handleChange('antonymsLimit', parseInt(e.target.value) || 0)}
            style={styles.numberInput}
          />
        </div>
        <div style={styles.row}>
          <span style={styles.label}>Связанные слова</span>
          <input
            type="number"
            min="0"
            max="50"
            value={settings.relatedLimit}
            onChange={(e) => handleChange('relatedLimit', parseInt(e.target.value) || 0)}
            style={styles.numberInput}
          />
        </div>
        <div style={styles.row}>
          <span style={styles.label}>Примеры</span>
          <input
            type="number"
            min="0"
            max="20"
            value={settings.examplesLimit}
            onChange={(e) => handleChange('examplesLimit', parseInt(e.target.value) || 0)}
            style={styles.numberInput}
          />
        </div>
      </div>

      {/* Appearance Section */}
      <div style={styles.section}>
        <h3 style={styles.sectionTitle}>Внешний вид</h3>

        <div style={styles.row}>
          <span style={styles.label}>Тема</span>
          <select
            value={settings.theme}
            onChange={(e) => handleThemeChange(e.target.value)}
            style={styles.select}
          >
            <option value="Dark">Тёмная</option>
            <option value="Light">Светлая</option>
          </select>
        </div>

        <div style={styles.row}>
          <span style={styles.label}>Стиль карточек</span>
          <select
            value={settings.cardStyle}
            onChange={(e) => {
              const style = e.target.value as CardStyle;
              handleChange('cardStyle', style);
              localStorage.setItem('cardStyle', style);
              onCardStyleChange(style);
            }}
            style={styles.select}
          >
            <option value="Cyberpunk">Cyberpunk</option>
            <option value="Tokyo">Tokyo</option>
            <option value="Coffee">Coffee</option>
          </select>
        </div>

        <div style={styles.centerContainer}>
          <CardPreview variant={settings.cardStyle} />
        </div>
      </div>

      {/* Save Button */}
      <div style={styles.saveRow}>
        {isSaved && <span style={styles.savedBadge}>✅ Сохранено</span>}
        <button
          className="settings-save-button"
          onClick={handleSave}
          style={styles.saveButton}
        >
          💾 Сохранить
        </button>
      </div>
      </div>
    </section>
  );
};

export default SettingsSection;

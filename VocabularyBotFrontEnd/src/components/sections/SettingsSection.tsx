import React, { useEffect, useState } from 'react';
import './SettingsSection.css';

interface SettingsSectionProps {
  decks?: Array<{ id: string; name: string }>;
  fullWidth?: boolean;
  api?: any;
  isAuthenticated?: boolean;
}

const SettingsSection: React.FC<SettingsSectionProps> = ({
  decks = [],
  fullWidth = false,
  api,
  isAuthenticated = false,
}) => {
  const [settings, setSettings] = useState({
    synonymsLimit: Number(localStorage.getItem('dictionary.maxSynonyms') ?? 5),
    antonymsLimit: Number(localStorage.getItem('dictionary.maxAntonyms') ?? 3),
    relatedLimit: Number(localStorage.getItem('dictionary.maxRelatedWords') ?? 5),
    examplesLimit: Number(localStorage.getItem('dictionary.maxExamples') ?? 2),
    theme: localStorage.getItem('theme') === 'light' ? 'Light' : 'Dark',
    destinationDeckId: localStorage.getItem('decks.destinationId') ?? '',
  });
  const [isSaved, setIsSaved] = useState(false);
  const [saveError, setSaveError] = useState('');
  const [settingsLoaded, setSettingsLoaded] = useState(!isAuthenticated);
  const [cloudSync, setCloudSync] = useState(localStorage.getItem('cloudSync.enabled') === 'true');

  useEffect(() => {
    let active = true;
    if (!isAuthenticated || !api) {
      setSettingsLoaded(true);
      return () => { active = false; };
    }

    setSettingsLoaded(false);
    api.get('/api/profile/dictionary-settings').then(({ data }: { data: {
      maxSynonyms: number;
      maxAntonyms: number;
      maxRelatedWords: number;
      maxExamples: number;
    } }) => {
      if (!active) return;
      setSettings(previous => ({
        ...previous,
        synonymsLimit: data.maxSynonyms,
        antonymsLimit: data.maxAntonyms,
        relatedLimit: data.maxRelatedWords,
        examplesLimit: data.maxExamples,
      }));
      localStorage.setItem('dictionary.maxSynonyms', String(data.maxSynonyms));
      localStorage.setItem('dictionary.maxAntonyms', String(data.maxAntonyms));
      localStorage.setItem('dictionary.maxRelatedWords', String(data.maxRelatedWords));
      localStorage.setItem('dictionary.maxExamples', String(data.maxExamples));
    }).catch((error: unknown) => {
      console.error('Unable to load dictionary settings:', error);
      if (active) setSaveError('Не удалось загрузить настройки словаря из аккаунта.');
    }).finally(() => {
      if (active) setSettingsLoaded(true);
    });

    return () => { active = false; };
  }, [api, isAuthenticated]);

  const handleChange = (field: keyof typeof settings, value: string | number) => {
    setSettings(previous => ({ ...previous, [field]: value }));
    setIsSaved(false);
  };

  const handleSave = async () => {
    setSaveError('');
    const destinationDeckId = decks.some(deck => deck.id === settings.destinationDeckId)
      ? settings.destinationDeckId
      : '';
    try {
      if (isAuthenticated && api) {
        await api.put('/api/profile/dictionary-settings', {
          maxSynonyms: settings.synonymsLimit,
          maxAntonyms: settings.antonymsLimit,
          maxRelatedWords: settings.relatedLimit,
          maxExamples: settings.examplesLimit,
        });
      }
    } catch (error) {
      console.error('Unable to save dictionary settings:', error);
      setIsSaved(false);
      setSaveError('Не удалось сохранить настройки словаря. Проверь подключение и войди в аккаунт заново.');
      return;
    }

    localStorage.setItem('dictionary.maxSynonyms', String(settings.synonymsLimit));
    localStorage.setItem('dictionary.maxAntonyms', String(settings.antonymsLimit));
    localStorage.setItem('dictionary.maxRelatedWords', String(settings.relatedLimit));
    localStorage.setItem('dictionary.maxExamples', String(settings.examplesLimit));
    localStorage.setItem('decks.destinationId', destinationDeckId);
    setIsSaved(true);
    setSaveError('');
    window.setTimeout(() => setIsSaved(false), 3000);
  };

  const setTheme = (enabled: boolean) => {
    const theme = enabled ? 'Dark' : 'Light';
    handleChange('theme', theme);
    const themeValue = enabled ? 'dark' : 'light';
    document.documentElement.dataset.theme = themeValue;
    localStorage.setItem('theme', themeValue);
  };

  const setCloudSyncEnabled = (enabled: boolean) => {
    setCloudSync(enabled);
    localStorage.setItem('cloudSync.enabled', String(enabled));
  };

  return (
    <section className="settings-layout">
      <header className="page-header settings-heading">
        <div>
          <h1 className="page-title">Настройки</h1>
          <p className="page-subtitle">Настрой словарь и внешний вид карточек</p>
        </div>
      </header>

      <div className={`settings-container${fullWidth ? ' is-full-width' : ''}`}>
        <section className="settings-section" aria-labelledby="dictionary-settings-title">
          <h2 className="section-title" id="dictionary-settings-title">Словарь</h2>
          <div className="dictionary-grid">
            <label className="dict-item">
              <span className="dict-label">Синонимы</span>
              <input className="dict-input" type="number" min="0" max="50" value={settings.synonymsLimit} onChange={event => handleChange('synonymsLimit', Number.parseInt(event.target.value, 10) || 0)} />
            </label>
            <label className="dict-item">
              <span className="dict-label">Антонимы</span>
              <input className="dict-input" type="number" min="0" max="50" value={settings.antonymsLimit} onChange={event => handleChange('antonymsLimit', Number.parseInt(event.target.value, 10) || 0)} />
            </label>
            <label className="dict-item">
              <span className="dict-label">Связанные</span>
              <input className="dict-input" type="number" min="0" max="50" value={settings.relatedLimit} onChange={event => handleChange('relatedLimit', Number.parseInt(event.target.value, 10) || 0)} />
            </label>
            <label className="dict-item">
              <span className="dict-label">Примеры</span>
              <input className="dict-input" type="number" min="0" max="20" value={settings.examplesLimit} onChange={event => handleChange('examplesLimit', Number.parseInt(event.target.value, 10) || 0)} />
            </label>
          </div>
        </section>

        <section className="settings-section" aria-labelledby="destination-settings-title">
          <h2 className="section-title" id="destination-settings-title">Добавление карточек</h2>
          <div className="setting-row">
            <label className="setting-label" htmlFor="destination-deck">Колода по умолчанию</label>
            <div className="select-wrapper">
              <select
                id="destination-deck"
                className="custom-select"
                value={decks.some(deck => deck.id === settings.destinationDeckId) ? settings.destinationDeckId : ''}
                onChange={event => handleChange('destinationDeckId', event.target.value)}
              >
                <option value="">My vocabulary</option>
                {decks.map(deck => <option key={deck.id} value={deck.id}>{deck.name}</option>)}
              </select>
              <span className="select-chevron" aria-hidden="true">⌄</span>
            </div>
          </div>
          {decks.length === 0 && <p className="settings-help-text">Создай колоду в разделе «Колоды», чтобы выбрать её здесь.</p>}
        </section>

        <section className="settings-section" aria-labelledby="appearance-settings-title">
          <h2 className="section-title" id="appearance-settings-title">Внешний вид</h2>

          <div className="setting-row">
            <span className="setting-label">Темная тема</span>
            <button type="button" role="switch" aria-label="Темная тема" aria-checked={settings.theme === 'Dark'} className={`settings-switch${settings.theme === 'Dark' ? ' is-on' : ''}`} onClick={() => setTheme(settings.theme !== 'Dark')}><i /></button>
          </div>
          <div className="setting-row setting-row-cloud">
            <span className="setting-label">Синхронизация с облаком</span>
            <button type="button" role="switch" aria-label="Синхронизация с облаком" aria-checked={cloudSync} className={`settings-switch${cloudSync ? ' is-on' : ''}`} onClick={() => setCloudSyncEnabled(!cloudSync)}><i /></button>
          </div>

        </section>

        <footer className="settings-action-footer">
          {isSaved && <span className="settings-saved-badge" role="status">Сохранено</span>}
          {saveError && <span className="settings-error-message" role="alert">{saveError}</span>}
          <button type="button" className="settings-save-button" onClick={handleSave} disabled={!settingsLoaded}>Сохранить</button>
        </footer>
      </div>
    </section>
  );
};

export default SettingsSection;

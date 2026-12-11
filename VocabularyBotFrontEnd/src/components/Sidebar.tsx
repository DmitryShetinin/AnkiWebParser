import React from 'react';
import type { MenuItem } from '../pages/WordSearch.tsx';
import { useAuth } from '../auth/AuthProvider.tsx';

interface SidebarProps {
  menuItems: MenuItem[];
  activeMenu: string;
  setActiveMenu: (id: string) => void;
  collapsed: boolean;
  onToggle: () => void;
}

const Sidebar: React.FC<SidebarProps> = ({ menuItems, activeMenu, setActiveMenu, collapsed, onToggle }) => {
  const { user, logout } = useAuth();
  const navigate = (id: string) => {
    setActiveMenu(id);
    if (!collapsed && window.matchMedia('(max-width: 680px)').matches) onToggle();
  };
  const mainItems = menuItems.filter(item => ['home', 'flashcards', 'decks', 'search', 'add-card', 'stats'].includes(item.id));
  const secondaryItems = menuItems.filter(item => !['home', 'flashcards', 'decks', 'search', 'add-card', 'stats'].includes(item.id));

  return (
    <>
      {!collapsed && <button className="sidebar-backdrop" aria-label="Закрыть меню" onClick={onToggle} />}
      <aside className={`workspace-sidebar${collapsed ? ' is-collapsed' : ''}`}>
        <button className="workspace-logo" onClick={() => navigate('home')}>
          <span className="workspace-logo-mark">✦</span>
          <span>MyAnki</span>
        </button>

        <div className="workspace-nav-label">БИБЛИОТЕКА</div>
        <nav className="workspace-nav" aria-label="Основная навигация">
          {mainItems.map(item => (
            <button key={item.id} className={`workspace-nav-item${activeMenu === item.id ? ' is-active' : ''}`} onClick={() => navigate(item.id)}>
              <span className="workspace-nav-icon" aria-hidden="true">{item.emoji}</span>
              <span className="workspace-nav-text">{item.title}</span>
              {item.badge ? <span className="workspace-nav-badge">{item.badge}</span> : null}
            </button>
          ))}
        </nav>

        {secondaryItems.length > 0 && <>
          <div className="workspace-nav-label workspace-nav-label-secondary">ПРИЛОЖЕНИЕ</div>
          <nav className="workspace-nav" aria-label="Дополнительная навигация">
            {secondaryItems.map(item => (
              <button key={item.id} className={`workspace-nav-item${activeMenu === item.id ? ' is-active' : ''}`} onClick={() => navigate(item.id)}>
                <span className="workspace-nav-icon" aria-hidden="true">{item.emoji}</span>
                <span className="workspace-nav-text">{item.title}</span>
                {item.badge ? <span className="workspace-nav-badge">{item.badge}</span> : null}
              </button>
            ))}
          </nav>
        </>}

        <div className="workspace-account">
          <div className="workspace-avatar">{user?.username?.slice(0, 1).toUpperCase() ?? 'Г'}</div>
          <div className="workspace-account-copy">
            <strong>{user?.username ?? 'Гость'}</strong>
            <span>{user ? 'Личный аккаунт' : 'Локальная коллекция'}</span>
          </div>
          {user && <button className="workspace-logout" onClick={logout} title="Выйти" aria-label="Выйти">↗</button>}
        </div>
      </aside>
    </>
  );
};

export default Sidebar;

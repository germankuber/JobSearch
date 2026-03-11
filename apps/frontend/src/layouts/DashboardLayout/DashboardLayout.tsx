import type { ReactNode } from 'react';
import styles from './DashboardLayout.module.css';

interface DashboardLayoutProps {
  children: ReactNode;
}

export function DashboardLayout({ children }: DashboardLayoutProps) {
  return (
    <div className={styles.layout}>
      <header className={styles.header}>
        <div className={styles.logo}>
          <span className={styles.logoIcon}>JS</span>
          <span className={styles.logoText}>Job Search</span>
        </div>
        <nav className={styles.nav}>
          <a href="/" className={styles.navLink}>Dashboard</a>
        </nav>
      </header>
      <main className={styles.main}>{children}</main>
    </div>
  );
}

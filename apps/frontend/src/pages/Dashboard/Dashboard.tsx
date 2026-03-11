import { useState } from 'react';
import { Card, Button } from '@/components';
import { useHelloWorld } from '@/hooks/useHelloWorld';
import { useBrowserTest } from '@/hooks/useBrowserTest';
import styles from './Dashboard.module.css';

export function Dashboard() {
  const { data, isLoading, error, refetch } = useHelloWorld();
  const { data: browserData, isLoading: browserLoading, error: browserError, runTest, reset } = useBrowserTest();
  const [searchTerm, setSearchTerm] = useState('perro');

  const handleRunTest = () => {
    runTest(searchTerm);
  };

  return (
    <div className={styles.dashboard}>
      <header className={styles.header}>
        <h1 className={styles.title}>Dashboard</h1>
        <p className={styles.subtitle}>Welcome to your Job Search Dashboard</p>
      </header>

      <div className={styles.grid}>
        <Card title="API Status" className={styles.apiCard}>
          {isLoading && (
            <div className={styles.loading}>
              <div className={styles.spinner} />
              <span>Connecting to API...</span>
            </div>
          )}

          {error && (
            <div className={styles.error}>
              <span className={styles.errorIcon}>!</span>
              <span>Error: {error}</span>
            </div>
          )}

          {data && (
            <div className={styles.success}>
              <span className={styles.successIcon}>✓</span>
              <div className={styles.messageContent}>
                <span className={styles.message}>{data.message}</span>
                <span className={styles.timestamp}>
                  {data.timestamp ? new Date(data.timestamp).toLocaleString() : ''}
                </span>
              </div>
            </div>
          )}

          <Button onClick={refetch} disabled={isLoading} variant="secondary" size="sm">
            Refresh
          </Button>
        </Card>

        <Card title="Browser Test (Playwright)" className={styles.browserCard}>
          <div className={styles.browserTestForm}>
            <input
              type="text"
              value={searchTerm}
              onChange={(e) => setSearchTerm(e.target.value)}
              placeholder="Enter search term..."
              className={styles.searchInput}
              disabled={browserLoading}
            />
            <Button onClick={handleRunTest} disabled={browserLoading || !searchTerm.trim()}>
              {browserLoading ? 'Searching...' : 'Run Test'}
            </Button>
          </div>

          {browserLoading && (
            <div className={styles.loading}>
              <div className={styles.spinner} />
              <span>Running Playwright test...</span>
            </div>
          )}

          {browserError && (
            <div className={styles.error}>
              <span className={styles.errorIcon}>!</span>
              <span>Error: {browserError}</span>
            </div>
          )}

          {browserData && (
            <div className={styles.browserResult}>
              <div className={styles.resultHeader}>
                <span className={styles.successIcon}>✓</span>
                <span>Search completed in {browserData.loadTimeMs}ms</span>
              </div>
              <div className={styles.resultContent}>
                <div className={styles.resultItem}>
                  <span className={styles.resultLabel}>Search Term:</span>
                  <span className={styles.resultValue}>{browserData.searchTerm}</span>
                </div>
                <div className={styles.resultItem}>
                  <span className={styles.resultLabel}>First Result:</span>
                  <span className={styles.resultValue}>{browserData.firstResultTitle}</span>
                </div>
                <div className={styles.resultItem}>
                  <span className={styles.resultLabel}>URL:</span>
                  <a href={browserData.firstResultUrl} target="_blank" rel="noopener noreferrer" className={styles.resultLink}>
                    {browserData.firstResultUrl}
                  </a>
                </div>
                {browserData.screenshot && (
                  <div className={styles.screenshotContainer}>
                    <span className={styles.resultLabel}>Screenshot:</span>
                    <img
                      src={`data:image/png;base64,${browserData.screenshot}`}
                      alt="Browser screenshot"
                      className={styles.screenshot}
                    />
                  </div>
                )}
              </div>
              <Button onClick={reset} variant="secondary" size="sm">
                Clear Results
              </Button>
            </div>
          )}

          {!browserData && !browserLoading && !browserError && (
            <p className={styles.emptyState}>Click "Run Test" to search Google with Playwright</p>
          )}
        </Card>

        <Card title="Quick Stats">
          <div className={styles.stats}>
            <div className={styles.stat}>
              <span className={styles.statValue}>0</span>
              <span className={styles.statLabel}>Applications</span>
            </div>
            <div className={styles.stat}>
              <span className={styles.statValue}>0</span>
              <span className={styles.statLabel}>Interviews</span>
            </div>
            <div className={styles.stat}>
              <span className={styles.statValue}>0</span>
              <span className={styles.statLabel}>Offers</span>
            </div>
          </div>
        </Card>

        <Card title="Recent Activity">
          <p className={styles.emptyState}>No recent activity to show</p>
        </Card>
      </div>
    </div>
  );
}

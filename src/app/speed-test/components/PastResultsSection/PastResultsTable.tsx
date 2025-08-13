"use client";

import { PastSpeedTestResult } from '../../lib/types';

interface PastResultsTableProps {
  pastResults: PastSpeedTestResult[];
  pagination: {
    page: number;
    pageSize: number;
    totalPages: number;
    totalResults: number;
  };
  fetchPastResults: (page: number) => void;
  isFetchingPastResults: boolean;
}

export default function PastResultsTable({
  pastResults,
  pagination,
  fetchPastResults,
  isFetchingPastResults
}: PastResultsTableProps) {
  const blockSize = 10;
  const pageStart = Math.floor((pagination.page - 1) / blockSize) * blockSize + 1;
  const pageEnd = Math.min(pageStart + (blockSize - 1), pagination.totalPages);
  const pages = Array.from({ length: Math.max(0, pageEnd - pageStart + 1) }, (_, i) => pageStart + i);
  const hasPrevBlock = pageStart > 1;
  const hasNextBlock = pageEnd < pagination.totalPages;
  const prevBlockPage = Math.max(1, pageStart - blockSize);
  const nextBlockPage = Math.min(pagination.totalPages, pageEnd + 1);
  return (
    <div className="table-container">
      <table className="results-table">
        <thead>
          <tr>
            <th>Timestamp</th>
            <th>Location</th>
            <th>Download (Mbps)</th>
            <th>Upload (Mbps)</th>
            <th>Ping (ms)</th>
          </tr>
        </thead>
        <tbody>
          {pastResults.map((result) => (
            <tr key={result.id}>
              <td>{new Date(result.timestamp).toLocaleString()}</td>
              <td>{result.location}</td>
              <td>{result.download_speed.toFixed(2)}</td>
              <td>{result.upload_speed.toFixed(2)}</td>
              <td>{result.ping.toFixed(1)}</td>
            </tr>
          ))}
        </tbody>
      </table>
      <div className="pagination-controls">
        <button
          onClick={() => fetchPastResults(pagination.page - 1)}
          disabled={pagination.page <= 1 || isFetchingPastResults}
          className="btn"
        >
          Previous
        </button>
        <div className="pagination-numbers">
          <button
            onClick={() => fetchPastResults(1)}
            disabled={pagination.page === 1 || isFetchingPastResults}
            className="page-button"
            aria-label="First page"
          >
            «
          </button>
          <button
            onClick={() => fetchPastResults(prevBlockPage)}
            disabled={!hasPrevBlock || isFetchingPastResults}
            className="page-button"
            aria-label="Previous 10 pages"
          >
            …
          </button>
          {pages.map((p) => (
            <button
              key={p}
              onClick={() => fetchPastResults(p)}
              disabled={isFetchingPastResults}
              className={`page-button ${p === pagination.page ? 'active' : ''}`}
            >
              {p}
            </button>
          ))}
          <button
            onClick={() => fetchPastResults(nextBlockPage)}
            disabled={!hasNextBlock || isFetchingPastResults}
            className="page-button"
            aria-label="Next 10 pages"
          >
            …
          </button>
          <button
            onClick={() => fetchPastResults(pagination.totalPages)}
            disabled={pagination.page === pagination.totalPages || isFetchingPastResults}
            className="page-button"
            aria-label="Last page"
          >
            »
          </button>
        </div>
        <button
          onClick={() => fetchPastResults(pagination.page + 1)}
          disabled={pagination.page >= pagination.totalPages || isFetchingPastResults}
          className="btn"
        >
          Next
        </button>
      </div>
    </div>
  );
} 
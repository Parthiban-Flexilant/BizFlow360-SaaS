import React, { useEffect, useState, useCallback, useRef } from 'react';
import { Server, RefreshCw, AlertCircle, CheckCircle2 } from 'lucide-react';
import { healthService } from '../../api/services/healthService';
import type { HealthReport } from '../../api/types';

export type ConnectionState = 'connected' | 'connecting' | 'disconnected';

export interface ConnectionStatusBadgeProps {
  className?: string;
}

export const ConnectionStatusBadge: React.FC<ConnectionStatusBadgeProps> = ({ className = '' }) => {
  const [state, setState] = useState<ConnectionState>('connecting');
  const [report, setReport] = useState<HealthReport | null>(null);
  const [latencyMs, setLatencyMs] = useState<number | null>(null);
  const [isOpen, setIsOpen] = useState(false);
  const containerRef = useRef<HTMLDivElement>(null);
  const triggerRef = useRef<HTMLButtonElement>(null);

  const performHealthCheck = useCallback(async (signal?: AbortSignal) => {
    const start = performance.now();
    try {
      const result = await healthService.getHealthReport(signal);
      const elapsed = Math.round(performance.now() - start);

      if (result.success && result.data) {
        setReport(result.data);
        setLatencyMs(elapsed);
        setState('connected');
      } else {
        setState('disconnected');
      }
    } catch (err: unknown) {
      // If request was intentionally aborted (e.g., unmount), do not alter state
      if ((err as { isCanceled?: boolean })?.isCanceled) return;
      setState('disconnected');
      setReport(null);
    }
  }, []);

  const checkConnection = useCallback(
    async (signal?: AbortSignal) => {
      setState('connecting');
      await performHealthCheck(signal);
    },
    [performHealthCheck]
  );

  // Periodic polling on mount with request cancellation support
  useEffect(() => {
    const controller = new AbortController();
    void Promise.resolve().then(() => {
      if (!controller.signal.aborted) {
        void performHealthCheck(controller.signal);
      }
    });

    const interval = setInterval(() => {
      void checkConnection(controller.signal);
    }, 30000); // Check every 30 seconds

    return () => {
      controller.abort();
      clearInterval(interval);
    };
  }, [performHealthCheck, checkConnection]);

  // Close popover on outside click or Escape key
  useEffect(() => {
    const handleClickOutside = (e: MouseEvent) => {
      if (containerRef.current && !containerRef.current.contains(e.target as Node)) {
        setIsOpen(false);
      }
    };
    const handleKeyDown = (e: KeyboardEvent) => {
      if (e.key === 'Escape' && isOpen) {
        setIsOpen(false);
        triggerRef.current?.focus();
      }
    };
    document.addEventListener('mousedown', handleClickOutside);
    document.addEventListener('keydown', handleKeyDown);
    return () => {
      document.removeEventListener('mousedown', handleClickOutside);
      document.removeEventListener('keydown', handleKeyDown);
    };
  }, [isOpen]);

  const badgeConfig = {
    connected: {
      badgeBg: 'bg-emerald-50 dark:bg-emerald-950/50 text-emerald-700 dark:text-emerald-300 border-emerald-200 dark:border-emerald-800',
      dotColor: 'bg-emerald-500',
      label: latencyMs !== null ? `API Online (${latencyMs}ms)` : 'API Online',
    },
    connecting: {
      badgeBg: 'bg-amber-50 dark:bg-amber-950/50 text-amber-700 dark:text-amber-300 border-amber-200 dark:border-amber-800',
      dotColor: 'bg-amber-500 animate-pulse',
      label: 'Connecting...',
    },
    disconnected: {
      badgeBg: 'bg-rose-50 dark:bg-rose-950/50 text-rose-700 dark:text-rose-300 border-rose-200 dark:border-rose-800',
      dotColor: 'bg-rose-500',
      label: 'API Offline',
    },
  };

  const current = badgeConfig[state];

  return (
    <div ref={containerRef} className={`relative inline-flex items-center ${className}`}>
      <button
        ref={triggerRef}
        type="button"
        onClick={() => setIsOpen(!isOpen)}
        aria-expanded={isOpen}
        aria-haspopup="true"
        className={`inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-[11px] font-medium border transition-colors cursor-pointer focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-blue-600 ${current.badgeBg}`}
        title="Click to view API & Database Health details"
      >
        <span className={`w-2 h-2 rounded-full ${current.dotColor}`} />
        <span>{current.label}</span>
      </button>

      {/* Popover detailed breakdown */}
      {isOpen && (
        <div
          role="region"
          aria-label="Backend Connectivity"
          className="absolute right-0 top-full mt-2 w-72 rounded-xl bg-white dark:bg-slate-900 border border-slate-200 dark:border-slate-800 shadow-xl p-4 z-50 animate-in fade-in zoom-in-95 duration-100 text-xs"
        >
          <div className="flex items-center justify-between pb-2 border-b border-slate-100 dark:border-slate-800">
            <div className="flex items-center gap-1.5 font-semibold text-slate-900 dark:text-slate-100">
              <Server className="w-4 h-4 text-blue-600" />
              <span>Backend Connectivity</span>
            </div>
            <button
              type="button"
              onClick={() => checkConnection()}
              className="p-1 rounded text-slate-400 hover:text-slate-600 dark:hover:text-slate-200 hover:bg-slate-100 dark:hover:bg-slate-800 transition-colors cursor-pointer focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-blue-600"
              aria-label="Refresh connection status"
              title="Refresh connection status"
            >
              <RefreshCw className={`w-3.5 h-3.5 ${state === 'connecting' ? 'animate-spin' : ''}`} />
            </button>
          </div>

          <div className="py-2.5 space-y-2">
            <div className="flex justify-between items-center">
              <span className="text-slate-500 dark:text-slate-400">ASP.NET Core API:</span>
              <span className="font-semibold text-slate-800 dark:text-slate-200">
                {state === 'connected' ? 'Connected' : 'Unreachable'}
              </span>
            </div>

            {report && (
              <>
                <div className="flex justify-between items-center">
                  <span className="text-slate-500 dark:text-slate-400">Environment:</span>
                  <span className="font-semibold text-slate-800 dark:text-slate-200">{report.environment}</span>
                </div>

                <div className="flex justify-between items-center">
                  <span className="text-slate-500 dark:text-slate-400">Response Latency:</span>
                  <span className="font-mono text-emerald-600 dark:text-emerald-400 font-semibold">{latencyMs} ms</span>
                </div>

                <div className="pt-2 border-t border-slate-100 dark:border-slate-800 space-y-1.5">
                  <span className="font-semibold text-slate-700 dark:text-slate-300 block">Subsystem Checks:</span>
                  {report.checks.map((check) => (
                    <div key={check.component} className="flex items-center justify-between p-1.5 rounded bg-slate-50 dark:bg-slate-800/60">
                      <div className="flex items-center gap-1.5">
                        {check.status === 'Healthy' ? (
                          <CheckCircle2 className="w-3.5 h-3.5 text-emerald-500" />
                        ) : (
                          <AlertCircle className="w-3.5 h-3.5 text-rose-500" />
                        )}
                        <span className="font-medium text-slate-800 dark:text-slate-200">{check.component}</span>
                      </div>
                      <span className="text-[10px] text-slate-400">{Math.round(check.durationMs)}ms</span>
                    </div>
                  ))}
                </div>
              </>
            )}

            {state === 'disconnected' && (
              <div className="p-2 rounded bg-rose-50 dark:bg-rose-950/40 text-rose-700 dark:text-rose-300 text-[11px] leading-relaxed">
                The frontend cannot reach the backend API. Please ensure the ASP.NET Core server is running.
              </div>
            )}
          </div>
        </div>
      )}
    </div>
  );
};

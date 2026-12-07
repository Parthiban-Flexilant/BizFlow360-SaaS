import React from 'react';
import { Loader2 } from 'lucide-react';

export interface SpinnerProps {
  size?: 'sm' | 'md' | 'lg' | 'xl';
  className?: string;
  label?: string;
}

const sizeClasses = {
  sm: 'w-4 h-4',
  md: 'w-6 h-6',
  lg: 'w-8 h-8',
  xl: 'w-12 h-12',
};

export const Spinner: React.FC<SpinnerProps> = ({ size = 'md', className = '', label }) => {
  return (
    <div className="inline-flex flex-col items-center justify-center gap-2" role="status">
      <Loader2 className={`animate-spin text-blue-600 dark:text-blue-500 ${sizeClasses[size]} ${className}`} />
      {label && <span className="text-xs text-slate-500 dark:text-slate-400 font-medium">{label}</span>}
      <span className="sr-only">Loading...</span>
    </div>
  );
};

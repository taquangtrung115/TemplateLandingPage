import React, { useState } from 'react';
import { Utensils } from 'lucide-react';

export function Picture({ src, alt, eager = false, className = '' }) {
  const [failedSource, setFailedSource] = useState('');
  return src && src !== failedSource
    ? <img className={className} src={src} alt={alt} onError={() => setFailedSource(src)}
        loading={eager ? 'eager' : 'lazy'} fetchPriority={eager ? 'high' : 'auto'} decoding="async" referrerPolicy="no-referrer" />
    : <span aria-hidden="true" className={className + ' image-placeholder'}><Utensils size={24} /></span>;
}

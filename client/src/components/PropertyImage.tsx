import React from 'react';
import { getPropertyVisual } from '../utils/propertyVisuals';

interface PropertyImageProps {
  type: string;
  district: string;
  id: number;
  alt: string;
  className?: string;
}

/** A listing photo that falls back to a bundled image when the remote one fails to load. */
export const PropertyImage: React.FC<PropertyImageProps> = ({ type, district, id, alt, className }) => {
  const visual = getPropertyVisual(type, district, id);

  return (
    <img
      src={visual.image}
      alt={alt}
      className={className}
      loading="lazy"
      onError={(event) => {
        const img = event.currentTarget;
        if (!img.src.endsWith(visual.fallbackImage)) img.src = visual.fallbackImage;
      }}
    />
  );
};

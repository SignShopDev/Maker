"use client";

import { cn } from "@/shared/lib/utils";
import { Skeleton } from "@/shared/components/skeleton";

type LoadingPlaceholderProps = {
  lines?: number;
  className?: string;
  lineClassName?: string;
};

/**
 * Loading placeholder utilitaire basé sur Skeleton.
 * Idéal pour remplir rapidement les états de chargement dans les cartes ou sections.
 */
export function LoadingPlaceholder({ lines = 3, className, lineClassName }: LoadingPlaceholderProps) {
  return (
    <div className={cn("space-y-2", className)}>
      {Array.from({ length: lines }).map((_, idx) => (
        <Skeleton
          key={idx}
          className={cn(
            "h-4 w-full",
            idx === 0 ? "w-1/2" : undefined,
            idx === lines - 1 ? "w-3/4" : undefined,
            lineClassName,
          )}
        />
      ))}
    </div>
  );
}

export default LoadingPlaceholder;

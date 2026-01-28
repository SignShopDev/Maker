"use client";

import * as React from "react";
import { Input } from "@/shared/components/forms/input";
import { cn } from "@/shared/lib/utils";

export interface FilenameInputProps
  extends React.InputHTMLAttributes<HTMLInputElement> {
  error?: string;
}

const FilenameInput = React.forwardRef<HTMLInputElement, FilenameInputProps>(
  ({ className, error, onChange, ...props }, ref) => {
    const handleChange = (e: React.ChangeEvent<HTMLInputElement>) => {
      // Remplacer les espaces par des underscores
      // Supprimer les caractères illégaux (tout sauf lettres, chiffres, underscore et tiret)
      const value = e.target.value
        .replace(/\s+/g, "_")
        .replace(/[^a-zA-Z0-9_-]/g, "")
        .toLowerCase();

      // Créer un nouvel événement avec la valeur nettoyée
      const newEvent = {
        ...e,
        target: {
          ...e.target,
          value,
        },
      };

      onChange?.(newEvent as React.ChangeEvent<HTMLInputElement>);
    };

    return (
      <div className="relative">
        <Input
          className={cn(
            "pr-8",
            error && "border-red-500 focus-visible:ring-red-500",
            className
          )}
          onChange={handleChange}
          ref={ref}
          {...props}
        />
        {error && (
          <p className="text-sm text-red-500 mt-1">{error}</p>
        )}
      </div>
    );
  }
);

FilenameInput.displayName = "FilenameInput";

export { FilenameInput }; 

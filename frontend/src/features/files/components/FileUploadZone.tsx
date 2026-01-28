"use client";

import { useCallback, useState } from "react";
import { Button } from "@/shared/components/button";
import { UploadIcon, XIcon } from "lucide-react";
import { cn } from "@/shared/lib/utils";
import type { FileUploadZoneProps } from "../types";
import { config } from "@/shared/config/env";
import { useTranslation } from "@/shared/i18n/hooks";

export type { FileUploadZoneProps };

export function FileUploadZone({
  onFileUploaded,
  accept = config.file.acceptedTypes,
  maxSize = config.file.maxSize,
}: FileUploadZoneProps) {
  const { t } = useTranslation();
  const [isDragging, setIsDragging] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const validateFile = (file: File): string | null => {
    if (file.size > maxSize) {
      return t('file.fileTooLarge', { maxSizeMB: Math.round(maxSize / 1024 / 1024) });
    }
    return null;
  };

  const handleFiles = useCallback(
    (files: FileList | null) => {
      if (!files || files.length === 0) return;

      setError(null);
      const file = files[0];
      const validationError = validateFile(file);
      if (validationError) {
        setError(validationError);
        return;
      }

      onFileUploaded(file);
    },
    [onFileUploaded, maxSize]
  );

  const handleDrop = useCallback(
    (e: React.DragEvent) => {
      e.preventDefault();
      setIsDragging(false);
      handleFiles(e.dataTransfer.files);
    },
    [handleFiles]
  );

  const handleDragOver = useCallback((e: React.DragEvent) => {
    e.preventDefault();
    setIsDragging(true);
  }, []);

  const handleDragLeave = useCallback((e: React.DragEvent) => {
    e.preventDefault();
    setIsDragging(false);
  }, []);

  const handleFileInput = useCallback(
    (e: React.ChangeEvent<HTMLInputElement>) => {
      handleFiles(e.target.files);
      // Reset input pour permettre de re-uploader le même fichier
      e.target.value = "";
    },
    [handleFiles]
  );

  return (
    <div
      onDrop={handleDrop}
      onDragOver={handleDragOver}
      onDragLeave={handleDragLeave}
      className={cn(
        "border-2 border-dashed rounded-lg p-8 text-center transition-colors",
        isDragging
          ? "border-primary bg-primary/5"
          : "border-muted-foreground/25 hover:border-muted-foreground/50"
      )}
    >
      <input
        type="file"
        accept={accept}
        onChange={handleFileInput}
        className="hidden"
        id="file-upload"
      />
      <label htmlFor="file-upload" className="cursor-pointer">
        <UploadIcon className="mx-auto h-12 w-12 text-muted-foreground mb-4" />
        <p className="text-sm font-medium mb-2">
          {t('file.dragDrop')}
        </p>
        <p className="text-xs text-muted-foreground mb-4">
          {t('file.acceptedTypes', { maxSizeMB: Math.round(maxSize / 1024 / 1024) })}
        </p>
        <Button type="button" variant="outline" asChild>
          <span>{t('file.selectFile')}</span>
        </Button>
      </label>
      {error && (
        <div className="mt-4 p-3 bg-destructive/10 border border-destructive/20 rounded-md">
          <p className="text-sm text-destructive flex items-center gap-2">
            <XIcon className="h-4 w-4" />
            {error}
          </p>
        </div>
      )}
    </div>
  );
}

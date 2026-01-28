"use client";

import { useCallback, useState } from "react";
import { Card, CardContent, CardHeader, CardTitle } from "@/shared/components/card";
import { Button } from "@/shared/components/button";
import { UploadIcon, XIcon, Trash2Icon, FileIcon } from "lucide-react";
import { Input } from "@/shared/components/forms/input";
import { Label } from "@/shared/components/forms/label";
import { cn } from "@/shared/lib/utils";
import { config } from "@/shared/config/env";
import { useTranslation } from "@/shared/i18n/hooks";
import type { UploadedFile } from "../types";
import * as React from "react";

export interface FileManagerProps {
  /** Liste initiale des fichiers */
  files?: UploadedFile[];
  /** Callback appelé quand la liste des fichiers change */
  onFilesChange: (files: UploadedFile[]) => void;
  /** Callback appelé quand un fichier est uploadé (pour l'API) */
  onFileUploaded: (file: File) => Promise<UploadedFile>;
  /** Callback appelé quand un fichier est supprimé (pour l'API) */
  onFileDeleted?: (fileId: string) => Promise<void>;
  /** Types de fichiers acceptés */
  accept?: string;
  /** Taille maximale du fichier en octets */
  maxSize?: number;
}

export function FileManager({
  files: externalFiles,
  onFilesChange,
  onFileUploaded,
  onFileDeleted,
  accept = config.file.acceptedTypes,
  maxSize = config.file.maxSize,
}: FileManagerProps) {
  const { t } = useTranslation();
  const [isDragging, setIsDragging] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [isUploading, setIsUploading] = useState(false);

  // Utiliser l'état interne si pas de fichiers externes
  const [internalFiles, setInternalFiles] = useState<UploadedFile[]>([]);
  const files = externalFiles ?? internalFiles;
  
  const setFiles = useCallback(
    (updater: UploadedFile[] | ((prev: UploadedFile[]) => UploadedFile[])) => {
      if (externalFiles) {
        // Si fichiers externes, utiliser onFilesChange
        const newFiles =
          typeof updater === "function" ? updater(externalFiles) : updater;
        onFilesChange(newFiles);
      } else {
        // Sinon, utiliser setInternalFiles
        if (typeof updater === "function") {
          setInternalFiles(updater);
        } else {
          setInternalFiles(updater);
        }
      }
    },
    [externalFiles, onFilesChange]
  );

  const validateFile = (file: File): string | null => {
    if (file.size > maxSize) {
      return t("file.fileTooLarge", { maxSizeMB: Math.round(maxSize / 1024 / 1024) });
    }
    return null;
  };

  const handleFileUpload = useCallback(
    async (file: File) => {
      setError(null);
      const validationError = validateFile(file);
      if (validationError) {
        setError(validationError);
        return;
      }

      setIsUploading(true);
      try {
        const uploadedFile = await onFileUploaded(file);
        setFiles((prev) => [...prev, uploadedFile]);
      } catch (error) {
        setError(
          error instanceof Error ? error.message : t("file.uploadError")
        );
      } finally {
        setIsUploading(false);
      }
    },
    [onFileUploaded, maxSize, setFiles, t]
  );

  const handleFiles = useCallback(
    (files: FileList | null) => {
      if (!files || files.length === 0) return;
      const file = files[0];
      handleFileUpload(file);
    },
    [handleFileUpload]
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
    // Ne pas désactiver le drag si on sort vers un enfant
    const relatedTarget = e.relatedTarget as HTMLElement;
    if (!relatedTarget || !e.currentTarget.contains(relatedTarget)) {
      setIsDragging(false);
    }
  }, []);

  const handleFileInput = useCallback(
    (e: React.ChangeEvent<HTMLInputElement>) => {
      handleFiles(e.target.files);
      e.target.value = "";
    },
    [handleFiles]
  );

  const handleQuantityChange = useCallback(
    (fileId: string, quantity: number) => {
      setFiles((prev) =>
        prev.map((f) => (f.id === fileId ? { ...f, quantity } : f))
      );
    },
    [setFiles]
  );

  const handleRemoveFile = useCallback(
    async (fileId: string) => {
      if (onFileDeleted) {
        try {
          await onFileDeleted(fileId);
        } catch (error) {
          console.error("Erreur lors de la suppression:", error);
          return; // Ne pas supprimer de la liste si l'API échoue
        }
      }
      setFiles((prev) => prev.filter((f) => f.id !== fileId));
    },
    [onFileDeleted, setFiles]
  );

  return (
    <Card
      onDrop={handleDrop}
      onDragOver={handleDragOver}
      onDragLeave={handleDragLeave}
      className={cn(
        "transition-colors",
        isDragging && "border-primary bg-primary/5",
        isUploading && "opacity-50 pointer-events-none"
      )}
    >
      <CardHeader className="pb-3">
        <div className="flex items-center justify-between">
          <CardTitle className="text-sm">
            {files.length > 0
              ? t("file.uploadedCount", { count: files.length })
              : t("file.uploaded")}
          </CardTitle>
          <input
            type="file"
            accept={accept}
            onChange={handleFileInput}
            className="hidden"
            id="file-upload"
            disabled={isUploading}
          />
          <label htmlFor="file-upload" className="cursor-pointer">
            <Button
              type="button"
              variant="outline"
              size="sm"
              disabled={isUploading}
              asChild
            >
              <span className="flex items-center gap-2">
                <UploadIcon className="h-4 w-4" />
                {t("file.selectFile")}
              </span>
            </Button>
          </label>
        </div>
      </CardHeader>
      <CardContent className="space-y-3">
        {/* Message d'aide pour le drop */}
        {files.length === 0 && (
          <div className="border-2 border-dashed rounded-lg p-6 text-center">
            <UploadIcon className="mx-auto h-8 w-8 text-muted-foreground mb-2" />
            <p className="text-sm text-muted-foreground mb-1">
              {t("file.dragDrop")}
            </p>
            <p className="text-xs text-muted-foreground">
              {t("file.acceptedTypes", {
                maxSizeMB: Math.round(maxSize / 1024 / 1024),
              })}
            </p>
          </div>
        )}

        {/* Liste des fichiers */}
        {files.length > 0 && (
          <div className="space-y-2">
            {files.map((file) => (
              <FileItem
                key={file.id}
                file={file}
                onQuantityChange={(quantity) =>
                  handleQuantityChange(file.id, quantity)
                }
                onRemove={() => handleRemoveFile(file.id)}
              />
            ))}
          </div>
        )}

        {/* Message d'erreur */}
        {error && (
          <div className="p-2 bg-destructive/10 border border-destructive/20 rounded-md">
            <p className="text-sm text-destructive flex items-center gap-2">
              <XIcon className="h-4 w-4" />
              {error}
            </p>
          </div>
        )}
      </CardContent>
    </Card>
  );
}

function FileItem({
  file,
  onQuantityChange,
  onRemove,
}: {
  file: UploadedFile;
  onQuantityChange: (quantity: number) => void;
  onRemove: () => void;
}) {
  const { t } = useTranslation();
  const [quantity, setQuantity] = React.useState(file.quantity);

  React.useEffect(() => {
    setQuantity(file.quantity);
  }, [file.quantity]);

  const handleQuantityChange = (value: string) => {
    const numValue = Number(value);
    if (!isNaN(numValue) && numValue >= 1 && numValue <= 10000) {
      setQuantity(numValue);
      onQuantityChange(numValue);
    }
  };

  return (
    <div className="flex items-center gap-3 p-3 border rounded-md">
      <div className="text-muted-foreground">
        <FileIcon className="h-5 w-5" />
      </div>
      <div className="flex-1 min-w-0">
        <p className="text-sm font-medium truncate">{file.fileName}</p>
        <p className="text-xs text-muted-foreground">
          {(file.fileSize / 1024).toFixed(1)} KB
        </p>
      </div>
      <div className="w-24">
        <Label htmlFor={`qty-${file.id}`} className="text-xs text-muted-foreground">
          {t("file.quantity")}
        </Label>
        <Input
          id={`qty-${file.id}`}
          type="number"
          min={1}
          max={10000}
          value={quantity}
          onChange={(e) => handleQuantityChange(e.target.value)}
          className="h-8 text-sm"
        />
      </div>
      <Button
        size="icon"
        variant="ghost"
        className="h-8 w-8 text-destructive hover:text-destructive"
        onClick={onRemove}
      >
        <Trash2Icon className="h-4 w-4" />
      </Button>
    </div>
  );
}

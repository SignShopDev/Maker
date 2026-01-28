"use client";

import * as React from "react";
import { Button } from "@/shared/components/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/shared/components/card";
import { Trash2Icon, FileIcon } from "lucide-react";
import { Input } from "@/shared/components/forms/input";
import { Label } from "@/shared/components/forms/label";
import type { FileListProps, FileItemProps, UploadedFile } from "../types";
import { useTranslation } from "@/shared/i18n/hooks";

export type { UploadedFile, FileListProps };

export function FileList({ files, onQuantityChange, onRemove }: FileListProps) {
  const { t } = useTranslation();

  if (files.length === 0) {
    return (
      <Card>
        <CardHeader>
          <CardTitle className="text-sm">{t('file.uploaded')}</CardTitle>
        </CardHeader>
        <CardContent>
          <p className="text-sm text-muted-foreground text-center py-8">
            {t('file.noFiles')}
          </p>
        </CardContent>
      </Card>
    );
  }

  return (
    <Card>
      <CardHeader>
        <CardTitle className="text-sm">{t('file.uploadedCount', { count: files.length })}</CardTitle>
      </CardHeader>
      <CardContent className="space-y-2">
        {files.map((file) => (
          <FileItem
            key={file.id}
            file={file}
            onQuantityChange={(quantity) => onQuantityChange(file.id, quantity)}
            onRemove={() => onRemove(file.id)}
          />
        ))}
      </CardContent>
    </Card>
  );
}

function FileItem({ file, onQuantityChange, onRemove }: FileItemProps) {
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
          {t('file.quantity')}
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

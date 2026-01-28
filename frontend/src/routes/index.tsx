"use client";

import { createFileRoute } from "@tanstack/react-router";
import { useState, useCallback, useMemo } from "react";
import { useMutation } from "@tanstack/react-query";
import { FileManager } from "@/features/files/components/FileManager";
import { LayoutConfigForm } from "@/features/layout/components/LayoutConfigForm";
import { PdfPreview } from "@/features/files/components/PdfPreview";
import type { UploadedFile } from "@/features/files/types";
import type { LayoutConfig } from "@/features/layout/types";
import { makerApi, type LayoutRequest } from "@/api/makerApi";
import { toast } from "sonner";
import { useTranslation } from "@/shared/i18n/hooks";
import { LanguageSelector } from "@/shared/components/language-selector";
import { GithubIcon, FileDownIcon, Loader2Icon } from "lucide-react";
import { Button } from "@/shared/components/button";
import { config } from "@/shared/config/env";

export const Route = createFileRoute("/")({
  component: Index,
});

function Index() {
  const { t } = useTranslation();
  const [uploadedFiles, setUploadedFiles] = useState<UploadedFile[]>([]);
  const [layoutConfig, setLayoutConfig] = useState<LayoutConfig>({
    sheetWidthMm: 600,
    marginMm: 5,
    spacingMm: 2,
    enableCutLines: false,
    cutLineOverhangMm: 2,
  });

  const handleFileUploaded = useCallback(async (file: File) => {
    const response = await makerApi.uploadFile(file);
    toast.success(t('file.uploadSuccess'), {
      description: t('file.uploadSuccessDescription', { fileName: file.name }),
    });
    return {
      id: response.id,
      fileName: response.fileName,
      contentType: response.contentType,
      fileSize: response.fileSize,
      quantity: 1,
    };
  }, [t]);

  const handleFileDeleted = useCallback(
    async (fileId: string) => {
      const fileToRemove = uploadedFiles.find((f) => f.id === fileId);
      await makerApi.deleteFile(fileId);
      toast.success(t('file.deleteSuccess'), {
        description: fileToRemove
          ? t('file.deleteSuccessDescription', { fileName: fileToRemove.fileName })
          : t('file.deleteSuccessDescription', { fileName: t('file.uploaded') }),
      });
    },
    [uploadedFiles, t]
  );

  const handleConfigChange = useCallback((config: LayoutConfig) => {
    setLayoutConfig(config);
  }, []);

  const layoutRequest = useMemo<LayoutRequest | null>(() => {
    if (uploadedFiles.length === 0) return null;

    return {
      items: uploadedFiles.map((f) => ({
        fileId: f.id,
        quantity: f.quantity,
      })),
      ...layoutConfig,
    };
  }, [uploadedFiles, layoutConfig]);

  const generatePdfMutation = useMutation({
    mutationFn: async (request: LayoutRequest) => {
      return await makerApi.generateLayout(request);
    },
    onSuccess: () => {
      toast.success(t('layout.generateSuccess', { defaultValue: 'PDF généré avec succès' }));
    },
    onError: (error) => {
      console.error("Erreur lors de la génération du PDF:", error);
      const errorMessage = error instanceof Error ? error.message : t('common.error');
      toast.error(t('layout.generateError'), {
        description: errorMessage || t('layout.generateErrorDescription'),
        duration: 5000,
      });
    },
  });

  const handleGenerate = useCallback(() => {
    if (layoutRequest) {
      generatePdfMutation.mutate(layoutRequest);
    }
  }, [layoutRequest, generatePdfMutation]);

  return (
    <div className="min-h-screen flex flex-col bg-background">
      {/* Header amélioré */}
      <header className="border-b bg-card/50 backdrop-blur supports-[backdrop-filter]:bg-card/50">
        <div className="container mx-auto px-6 py-4">
          <div className="flex items-center justify-between">
            <div className="flex items-center gap-4">
              <div className="flex flex-col">
                <h1 className="text-3xl font-bold tracking-tight bg-gradient-to-r from-primary to-primary/60 bg-clip-text text-transparent">
                  {t('app.title')}
                </h1>
                <p className="text-sm text-muted-foreground mt-1">
                  {t('app.description')}
                </p>
              </div>
            </div>
            <div className="flex items-center gap-3">
              <Button
                variant="ghost"
                size="icon"
                className="h-9 w-9"
                asChild
              >
                <a
                  href={config.app.githubUrl}
                  target="_blank"
                  rel="noopener noreferrer"
                  aria-label="GitHub"
                  title="View on GitHub"
                >
                  <GithubIcon className="h-5 w-5" />
                </a>
              </Button>
              <LanguageSelector />
            </div>
          </div>
        </div>
      </header>

      {/* Contenu principal */}
      <div className="flex-1 container mx-auto px-6 py-6">
        <div className="h-full grid grid-cols-1 lg:grid-cols-2 gap-6">
          {/* Colonne gauche : Configuration */}
          <div className="flex flex-col gap-6 overflow-y-auto pr-2">
            <FileManager
              files={uploadedFiles}
              onFilesChange={setUploadedFiles}
              onFileUploaded={handleFileUploaded}
              onFileDeleted={handleFileDeleted}
            />
            <LayoutConfigForm
              defaultValues={layoutConfig}
              onChange={handleConfigChange}
            />
            
            {/* Bouton Générer */}
            <div className="sticky bottom-0 pt-4 bg-background/95 backdrop-blur-sm border-t">
              <Button
                onClick={handleGenerate}
                disabled={!layoutRequest || generatePdfMutation.isPending || uploadedFiles.length === 0}
                size="lg"
                className="w-full h-12 text-base font-semibold"
              >
                {generatePdfMutation.isPending ? (
                  <>
                    <Loader2Icon className="h-5 w-5 mr-2 animate-spin" />
                    {t('layout.generating')}
                  </>
                ) : (
                  <>
                    <FileDownIcon className="h-5 w-5 mr-2" />
                    {t('layout.generate', { defaultValue: 'Générer le PDF' })}
                  </>
                )}
              </Button>
            </div>
          </div>

          {/* Colonne droite : Preview PDF */}
          <div className="h-full min-h-0">
            <PdfPreview
              pdfBlob={generatePdfMutation.data || null}
              isLoading={generatePdfMutation.isPending}
            />
          </div>
        </div>
      </div>
    </div>
  );
}
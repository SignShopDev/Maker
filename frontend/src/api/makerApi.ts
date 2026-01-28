import { config } from "@/shared/config/env";
import i18n from "@/shared/i18n/config";

export interface FileUploadResponse {
  id: string;
  fileName: string;
  contentType: string;
  fileSize: number;
  uploadedAt: string;
}

export interface LayoutItemRequest {
  fileId: string;
  quantity: number;
}

export interface LayoutRequest {
  items: LayoutItemRequest[];
  sheetWidthMm: number;
  marginMm: number;
  spacingMm: number;
  enableCutLines: boolean;
  cutLineOverhangMm: number;
}

export const makerApi = {
  async uploadFile(file: File): Promise<FileUploadResponse> {
    const formData = new FormData();
    formData.append("file", file);

    const response = await fetch(`${config.api.baseURL}/api/file/upload`, {
      method: "POST",
      body: formData,
    });

    if (!response.ok) {
      const error = await response.json().catch(() => ({ error: i18n.t('file.uploadError') }));
      throw new Error(error.error || i18n.t('file.uploadError'));
    }

    return response.json();
  },

  async deleteFile(fileId: string): Promise<void> {
    const response = await fetch(`${config.api.baseURL}/api/file/${fileId}`, {
      method: "DELETE",
    });

    if (!response.ok) {
      throw new Error(i18n.t('file.deleteError'));
    }
  },

  async generateLayout(request: LayoutRequest): Promise<Blob> {
    const response = await fetch(`${config.api.baseURL}/api/layout`, {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
      },
      body: JSON.stringify(request),
    });

    if (!response.ok) {
      const error = await response.json().catch(() => ({ error: i18n.t('layout.generateError') }));
      throw new Error(error.error || i18n.t('layout.generateError'));
    }

    return response.blob();
  },
};

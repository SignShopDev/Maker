/**
 * Types et interfaces pour la feature Files
 */

/**
 * Représente un fichier uploadé dans l'application
 */
export interface UploadedFile {
  /** Identifiant unique du fichier */
  id: string;
  /** Nom du fichier */
  fileName: string;
  /** Type MIME du fichier */
  contentType: string;
  /** Taille du fichier en octets */
  fileSize: number;
  /** Quantité d'exemplaires à générer */
  quantity: number;
}

/**
 * Props pour le composant FileList
 */
export type FileListProps = {
  /** Liste des fichiers uploadés */
  files: UploadedFile[];
  /** Callback appelé quand la quantité d'un fichier change */
  onQuantityChange: (fileId: string, quantity: number) => void;
  /** Callback appelé quand un fichier est supprimé */
  onRemove: (fileId: string) => void;
};

/**
 * Props pour le composant FileUploadZone
 */
export type FileUploadZoneProps = {
  /** Callback appelé quand un fichier est uploadé */
  onFileUploaded: (file: File) => void;
  /** Types de fichiers acceptés (format HTML accept) */
  accept?: string;
  /** Taille maximale du fichier en octets */
  maxSize?: number;
};

/**
 * Props pour le composant FileItem (interne)
 */
export type FileItemProps = {
  /** Fichier à afficher */
  file: UploadedFile;
  /** Callback appelé quand la quantité change */
  onQuantityChange: (quantity: number) => void;
  /** Callback appelé quand le fichier est supprimé */
  onRemove: () => void;
};

/**
 * Props pour le composant PdfPreview
 */
export type PdfPreviewProps = {
  /** Blob PDF à afficher */
  pdfBlob: Blob | null;
  /** Indique si le PDF est en cours de génération */
  isLoading?: boolean;
};

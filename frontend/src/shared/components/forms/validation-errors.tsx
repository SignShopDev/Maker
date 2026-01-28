"use client";

import { AlertCircle, X } from "lucide-react";
import { Alert, AlertDescription } from "@/shared/components/alert";
import { Button } from "@/shared/components/button";
import { cn } from "@/shared/lib/utils";

// Interface pour les erreurs de validation du backend .NET
export interface ValidationError {
  errors?: Record<string, string[]>;
  title?: string;
  status?: number;
  traceId?: string;
  type?: string;
  // Support pour les formats d'erreur alternatifs
  message?: string;
  detail?: string;
}

interface ValidationErrorsProps {
  error: ValidationError | string | null;
  onDismiss?: () => void;
  className?: string;
  variant?: "destructive" | "warning" | "default";
  showTitle?: boolean;
}

export function ValidationErrors({ 
  error, 
  onDismiss, 
  className,
  variant = "destructive",
  showTitle = true
}: ValidationErrorsProps) {
  if (!error) return null;

  // Si c'est juste une string
  if (typeof error === "string") {
    return (
      <Alert variant={variant} className={cn("relative", className)}>
        <AlertCircle className="h-4 w-4" />
        <AlertDescription>{error}</AlertDescription>
        {onDismiss && (
          <Button
            variant="ghost"
            size="sm"
            className="absolute right-2 top-2 h-6 w-6 p-0"
            onClick={onDismiss}
          >
            <X className="h-3 w-3" />
          </Button>
        )}
      </Alert>
    );
  }

  // Extraire les erreurs
  const errorMessages: string[] = [];
  
  if (error.errors) {
    // Format .NET ModelState errors
    Object.entries(error.errors).forEach(([field, messages]) => {
      if (Array.isArray(messages)) {
        messages.forEach(msg => {
          // Formatter le nom du champ pour être plus lisible
          const fieldLabel = formatFieldName(field);
          const translatedMessage = translateErrorMessage(msg);
          errorMessages.push(`${fieldLabel}: ${translatedMessage}`);
        });
      }
    });
  }

  // Ajouter le message général si présent
  if (error.message && !errorMessages.length) {
    errorMessages.push(error.message);
  }

  if (error.detail && !errorMessages.length) {
    errorMessages.push(error.detail);
  }

  // Message par défaut si aucune erreur spécifique
  if (!errorMessages.length) {
    errorMessages.push(error.title || "Une erreur de validation s'est produite");
  }

  return (
    <Alert variant={variant} className={cn("relative", className)}>
      <AlertCircle className="h-4 w-4" />
      <div className="flex flex-col gap-1">
        {showTitle && error.title && (
          <div className="font-medium text-sm">{error.title}</div>
        )}
        <AlertDescription>
          {errorMessages.length === 1 ? (
            <span>{errorMessages[0]}</span>
          ) : (
            <ul className="list-disc list-inside space-y-1">
              {errorMessages.map((message, index) => (
                <li key={index} className="text-sm">{message}</li>
              ))}
            </ul>
          )}
        </AlertDescription>
      </div>
      {onDismiss && (
        <Button
          variant="ghost"
          size="sm"
          className="absolute right-2 top-2 h-6 w-6 p-0"
          onClick={onDismiss}
        >
          <X className="h-3 w-3" />
        </Button>
      )}
    </Alert>
  );
}

// Helper pour formater les noms de champs
function formatFieldName(fieldName: string): string {
  // Enlever les préfixes comme "dto." ou "model."
  const cleanName = fieldName.replace(/^(dto|model|request)\.?/i, '');
  
  // Mapper les noms de champs communs vers le français
  const fieldMappings: Record<string, string> = {
    'File': 'Fichier',
    'FileName': 'Nom du fichier',
    'Description': 'Description',
    'Email': 'Adresse e-mail',
    'Password': 'Mot de passe',
    'Name': 'Nom',
    'FirstName': 'Prénom',
    'LastName': 'Nom de famille',
    'PhoneNumber': 'Numéro de téléphone',
    'Address': 'Adresse',
    'City': 'Ville',
    'PostalCode': 'Code postal',
    'Country': 'Pays',
    'Province': 'Province',
    'State': 'État',
    'CompanyName': 'Nom de l\'entreprise',
    'Title': 'Titre',
    'Content': 'Contenu',
    'Message': 'Message',
    'Subject': 'Sujet',
    'Category': 'Catégorie',
    'Type': 'Type',
    'Status': 'Statut',
    'Priority': 'Priorité',
    'DueDate': 'Date d\'échéance',
    'StartDate': 'Date de début',
    'EndDate': 'Date de fin',
    'CreatedAt': 'Date de création',
    'UpdatedAt': 'Date de modification',
    'IsActive': 'Actif',
    'IsPublic': 'Public',
    'IsRequired': 'Requis',
  };

  return fieldMappings[cleanName] || cleanName;
}

// Helper pour traduire les messages d'erreur communs
function translateErrorMessage(message: string): string {
  const messageMappings: Record<string, string> = {
    'The File field is required.': 'Le champ Fichier est requis.',
    'The Email field is not a valid e-mail address.': 'Le champ Email n\'est pas une adresse e-mail valide.',
    'The Password field is required.': 'Le champ Mot de passe est requis.',
    'The Name field is required.': 'Le champ Nom est requis.',
    'The FirstName field is required.': 'Le champ Prénom est requis.',
    'The LastName field is required.': 'Le champ Nom de famille est requis.',
    'The field is required.': 'Ce champ est requis.',
    'The field must be a string.': 'Ce champ doit être du texte.',
    'The field must be a number.': 'Ce champ doit être un nombre.',
    'The field must be a valid date.': 'Ce champ doit être une date valide.',
    'The field must not be empty.': 'Ce champ ne peut pas être vide.',
    'The field is too long.': 'Ce champ est trop long.',
    'The field is too short.': 'Ce champ est trop court.',
    'The field must be between': 'Ce champ doit être entre',
    'and': 'et',
    'characters.': 'caractères.',
  };

  // Recherche exacte d'abord
  if (messageMappings[message]) {
    return messageMappings[message] || message;
  }

  // Recherche partielle pour les messages avec paramètres
  for (const [englishPattern, frenchPattern] of Object.entries(messageMappings)) {
    if (message.includes(englishPattern)) {
      return message.replace(englishPattern, frenchPattern);
    }
  }

  // Si aucune traduction trouvée, retourner le message original
  return message;
}

// Hook pour gérer les erreurs de validation
export function useValidationErrors() {
  const [validationError, setValidationError] = React.useState<ValidationError | null>(null);

  const setError = (error: any) => {
    if (error?.response?.data) {
      // Erreur Axios avec données de réponse
      setValidationError(error.response.data);
    } else if (error?.data) {
      // Erreur avec propriété data
      setValidationError(error.data);
    } else if (typeof error === 'object' && (error.errors || error.title || error.message)) {
      // Objet d'erreur direct
      setValidationError(error);
    } else if (typeof error === 'string') {
      // Message d'erreur simple
      setValidationError({ message: error });
    } else {
      // Erreur générique
      setValidationError({ 
        message: error?.message || "Une erreur inattendue s'est produite" 
      });
    }
  };

  const clearError = () => setValidationError(null);

  return {
    validationError,
    setError,
    clearError,
    hasError: !!validationError
  };
}

// Import React pour le hook
import React from "react";

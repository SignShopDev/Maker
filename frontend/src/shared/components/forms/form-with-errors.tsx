"use client";

import React from "react";
import { ValidationErrors, useValidationErrors } from "@/shared/components/forms/validation-errors";
import type { ValidationError } from "@/shared/components/forms/validation-errors";
import { Button } from "@/shared/components/button";
import { cn } from "@/shared/lib/utils";

interface FormWithErrorsProps extends Omit<React.FormHTMLAttributes<HTMLFormElement>, 'onSubmit'> {
  children: React.ReactNode;
  onSubmit: (e: React.FormEvent<HTMLFormElement>, helpers: {
    setError: (error: any) => void;
    clearError: () => void;
    setLoading: (loading: boolean) => void;
  }) => Promise<void> | void;
  submitButtonText?: string;
  submitButtonProps?: React.ComponentProps<typeof Button>;
  showSubmitButton?: boolean;
  errorClassName?: string;
  loadingText?: string;
}

export function FormWithErrors({
  children,
  onSubmit,
  submitButtonText = "Soumettre",
  submitButtonProps,
  showSubmitButton = true,
  errorClassName,
  loadingText = "Traitement...",
  className,
  ...formProps
}: FormWithErrorsProps) {
  const { validationError, setError, clearError } = useValidationErrors();
  const [isLoading, setLoading] = React.useState(false);

  const handleSubmit = async (e: React.FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    setLoading(true);
    clearError();

    try {
      await onSubmit(e, { setError, clearError, setLoading });
    } catch (error) {
      setError(error);
    } finally {
      setLoading(false);
    }
  };

  return (
    <form
      {...formProps}
      className={cn("space-y-4", className)}
      onSubmit={handleSubmit}
    >
      {/* Affichage des erreurs en haut du formulaire */}
      <ValidationErrors
        error={validationError}
        onDismiss={clearError}
        className={errorClassName}
      />

      {children}

      {showSubmitButton && (
        <Button
          type="submit"
          disabled={isLoading}
          {...submitButtonProps}
          className={cn(submitButtonProps?.className)}
        >
          {isLoading ? loadingText : submitButtonText}
        </Button>
      )}
    </form>
  );
}

// Hook pour les formulaires avec gestion d'erreurs simplifiée
type UseFormErrorsResult = {
  validationError: ValidationError | string | null;
  setError: ReturnType<typeof useValidationErrors>["setError"];
  clearError: ReturnType<typeof useValidationErrors>["clearError"];
  isLoading: boolean;
  setLoading: React.Dispatch<React.SetStateAction<boolean>>;
  handleAsync: (asyncFn: () => Promise<any>) => Promise<any>;
  ErrorDisplay: React.FC<{ className?: string }>;
};

export function useFormErrors(): UseFormErrorsResult {
  const { validationError, setError, clearError } = useValidationErrors();
  const [isLoading, setLoading] = React.useState(false);

  const handleAsync = React.useCallback(async (asyncFn: () => Promise<any>) => {
    setLoading(true);
    clearError();
    
    try {
      const result = await asyncFn();
      return result;
    } catch (error) {
      setError(error);
      throw error; // Re-throw pour permettre aux composants de gérer l'erreur si nécessaire
    } finally {
      setLoading(false);
    }
  }, [setError, clearError]);

  return {
    validationError,
    setError,
    clearError,
    isLoading,
    setLoading,
    handleAsync,
    ErrorDisplay: ({ className }: { className?: string }) => (
      <ValidationErrors
        error={validationError}
        onDismiss={clearError}
        className={className}
      />
    )
  };
}

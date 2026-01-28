import { z } from 'zod';

/**
 * Schema de validation pour la configuration du layout
 * Le DimensionField stocke maintenant directement un nombre (en mm)
 */
export const layoutConfigSchema = z.object({
  /** Largeur de la feuille en millimètres */
  sheetWidthMm: z.number().min(1).max(10000),
  /** Marge en millimètres */
  marginMm: z.number().min(0).max(1000),
  /** Espacement entre les items en millimètres */
  spacingMm: z.number().min(0).max(1000),
  /** Activer les lignes de coupe */
  enableCutLines: z.boolean(),
  /** Dépassement des lignes de coupe en millimètres */
  cutLineOverhangMm: z.number().min(0).max(100),
});

/**
 * Type inféré du schema de configuration du layout
 */
export type LayoutConfig = z.infer<typeof layoutConfigSchema>;

/**
 * Props pour le composant LayoutConfigForm
 */
export type LayoutConfigFormProps = {
  /** Valeurs par défaut pour la configuration */
  defaultValues?: Partial<LayoutConfig>;
  /** Callback appelé quand la configuration change */
  onChange: (config: LayoutConfig) => void;
};

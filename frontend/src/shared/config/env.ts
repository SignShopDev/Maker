import { z } from 'zod';

/**
 * Schema de validation pour les variables d'environnement
 * Garantit que toutes les variables requises sont présentes et valides
 */
const envSchema = z.object({
  /**
   * URL de base de l'API backend
   * @default "http://localhost:5000"
   */
  VITE_MAKER_API_URL: z
    .string()
    .url('VITE_MAKER_API_URL must be a valid URL')
    .default('http://localhost:5000'),
  
  /**
   * Version de l'application (optionnel)
   */
  VITE_APP_VERSION: z.string().optional(),
  
  /**
   * URL du repository GitHub (optionnel)
   */
  VITE_GITHUB_URL: z.string().url().optional(),
  
  /**
   * Mode de développement (optionnel)
   */
  VITE_ENABLE_DEBUG_MODE: z
    .string()
    .transform((val) => val === 'true')
    .optional(),
});

/**
 * Variables d'environnement validées
 * Lance une erreur si les variables requises sont manquantes ou invalides
 */
export const env = envSchema.parse({
  VITE_MAKER_API_URL: import.meta.env.VITE_MAKER_API_URL,
  VITE_APP_VERSION: import.meta.env.VITE_APP_VERSION,
  VITE_ENABLE_DEBUG_MODE: import.meta.env.VITE_ENABLE_DEBUG_MODE,
  VITE_GITHUB_URL: import.meta.env.VITE_GITHUB_URL,
});

/**
 * Configuration de l'application
 */
export const config = {
  api: {
    baseURL: env.VITE_MAKER_API_URL,
    timeout: 30000, // 30 secondes
  },
  app: {
    name: 'Maker',
    version: env.VITE_APP_VERSION || '1.0.0',
    debug: env.VITE_ENABLE_DEBUG_MODE || false,
    githubUrl: env.VITE_GITHUB_URL || 'https://github.com',
  },
  file: {
    maxSize: 50 * 1024 * 1024, // 50 MB
    acceptedTypes: 'application/pdf,image/*',
  },
} as const;

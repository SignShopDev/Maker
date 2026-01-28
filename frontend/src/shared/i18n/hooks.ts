import { useTranslation as useI18nTranslation } from 'react-i18next';

/**
 * Hook personnalisé pour les traductions avec typage amélioré
 * Utilise react-i18next sous le capot
 */
export function useTranslation() {
  const { t, i18n } = useI18nTranslation();

  /**
   * Change la langue de l'application
   */
  const changeLanguage = (lng: 'en' | 'fr' | 'es') => {
    i18n.changeLanguage(lng);
    // Sauvegarder la préférence dans localStorage
    localStorage.setItem('i18n-lng', lng);
  };

  /**
   * Langue actuelle
   */
  const currentLanguage = i18n.language as 'en' | 'fr' | 'es';

  return {
    t,
    changeLanguage,
    currentLanguage,
    i18n,
  };
}

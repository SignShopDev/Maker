import i18n from 'i18next';
import { initReactI18next } from 'react-i18next';
import en from './locales/en.json';
import fr from './locales/fr.json';
import es from './locales/es.json';

/**
 * Configuration i18n pour l'application
 * Langues supportées : EN (par défaut), FR, ES
 */
// Récupérer la langue sauvegardée ou utiliser la langue du navigateur
const getInitialLanguage = (): 'en' | 'fr' | 'es' => {
  // Vérifier localStorage
  const saved = localStorage.getItem('i18n-lng') as 'en' | 'fr' | 'es' | null;
  if (saved && ['en', 'fr', 'es'].includes(saved)) {
    return saved;
  }

  // Utiliser la langue du navigateur
  const browserLang = navigator.language.split('-')[0];
  if (browserLang === 'fr') return 'fr';
  if (browserLang === 'es') return 'es';
  return 'en'; // Par défaut
};

i18n
  .use(initReactI18next)
  .init({
    resources: {
      en: {
        translation: en,
      },
      fr: {
        translation: fr,
      },
      es: {
        translation: es,
      },
    },
    lng: getInitialLanguage(), // Langue initiale
    fallbackLng: 'en', // Langue de secours
    interpolation: {
      escapeValue: false, // React échappe déjà les valeurs
    },
    react: {
      useSuspense: false, // Désactiver Suspense pour éviter les problèmes
    },
  });

export default i18n;

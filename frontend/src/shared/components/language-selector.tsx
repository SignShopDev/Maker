"use client";

import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "./forms/select";
import { useTranslation } from "../i18n/hooks";
import { GlobeIcon } from "lucide-react";

/**
 * Composant pour sélectionner la langue de l'application
 */
export function LanguageSelector() {
  const { currentLanguage, changeLanguage } = useTranslation();

  const languages = [
    { code: 'en' as const, label: 'English', flag: '🇬🇧' },
    { code: 'fr' as const, label: 'Français', flag: '🇫🇷' },
    { code: 'es' as const, label: 'Español', flag: '🇪🇸' },
  ];

  return (
    <Select
      value={currentLanguage}
      onValueChange={(value) => changeLanguage(value as 'en' | 'fr' | 'es')}
    >
      <SelectTrigger className="w-[140px]">
        <GlobeIcon className="h-4 w-4 mr-2" />
        <SelectValue>
          {languages.find((lang) => lang.code === currentLanguage)?.flag}{' '}
          {languages.find((lang) => lang.code === currentLanguage)?.label}
        </SelectValue>
      </SelectTrigger>
      <SelectContent>
        {languages.map((lang) => (
          <SelectItem key={lang.code} value={lang.code}>
            <span className="mr-2">{lang.flag}</span>
            {lang.label}
          </SelectItem>
        ))}
      </SelectContent>
    </Select>
  );
}

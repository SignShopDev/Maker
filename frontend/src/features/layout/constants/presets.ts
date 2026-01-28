import type { LayoutConfig } from "../types";

/**
 * Presets de dimensions courantes pour les feuilles
 */
export interface SheetPreset {
  name: string;
  widthInches: number;
  description?: string;
}

export const SHEET_PRESETS: SheetPreset[] = [
  { name: "52\"", widthInches: 52, description: "Large format" },
  { name: "46\"", widthInches: 46, description: "Standard wide" },
  { name: "36\"", widthInches: 36, description: "Standard" },
  { name: "24\"", widthInches: 24, description: "Small format" },
  { name: "A4", widthInches: 8.27, description: "International" },
  { name: "Letter", widthInches: 8.5, description: "US Standard" },
];

/**
 * Presets de marges courantes
 */
export interface MarginPreset {
  name: string;
  marginInches: number;
  description?: string;
}

export const MARGIN_PRESETS: MarginPreset[] = [
  { name: "None", marginInches: 0 },
  { name: "1/8\"", marginInches: 0.125 },
  { name: "1/4\"", marginInches: 0.25 },
  { name: "1/2\"", marginInches: 0.5 },
  { name: "3/4\"", marginInches: 0.75 },
  { name: "1\"", marginInches: 1 },
];

/**
 * Convertir des pouces en millimètres
 */
export function inchesToMm(inches: number): number {
  return inches * 25.4;
}

/**
 * Convertir des millimètres en pouces
 */
export function mmToInches(mm: number): number {
  return mm / 25.4;
}

/**
 * Créer un LayoutConfig à partir d'un preset de feuille
 */
export function createConfigFromPreset(
  sheetPreset: SheetPreset,
  marginPreset?: MarginPreset
): LayoutConfig {
  return {
    sheetWidthMm: inchesToMm(sheetPreset.widthInches),
    marginMm: marginPreset ? inchesToMm(marginPreset.marginInches) : 5,
    spacingMm: 2,
    enableCutLines: false,
    cutLineOverhangMm: 2,
  };
}

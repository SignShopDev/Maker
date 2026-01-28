export const Unit = {
  INCH: "INCH",
  FEET: "FEET",
  METER: "METER",
  CM: "CM",
  MM: "MM",
} as const;

export type Unit = typeof Unit[keyof typeof Unit];

export class Dimensions {
  value: number;
  unit: Unit;
  constructor(value: number, unit: Unit) {
    this.value = value;
    this.unit = unit;
  }

  // Convertir vers une autre unit�
  To(targetUnit: Unit, decimals: number = 4): number {
    // Convertir d'abord en mm (unit� de base)
    const valueInMm = this.toMm();
    // Puis convertir vers l'unit� cible
    return this.fromMm(valueInMm, targetUnit, decimals);
  }

  private toMm(): number {
    switch (this.unit) {
      case Unit.MM:
        return this.value;
      case Unit.CM:
        return this.value * 10;
      case Unit.METER:
        return this.value * 1000;
      case Unit.INCH:
        return this.value * 25.4;
      case Unit.FEET:
        return this.value * 304.8;
      default:
        return this.value;
    }
  }

  private fromMm(valueInMm: number, targetUnit: Unit, decimals: number): number {
    let result: number;
    switch (targetUnit) {
      case Unit.MM:
        result = valueInMm;
        break;
      case Unit.CM:
        result = valueInMm / 10;
        break;
      case Unit.METER:
        result = valueInMm / 1000;
        break;
      case Unit.INCH:
        result = valueInMm / 25.4;
        break;
      case Unit.FEET:
        result = valueInMm / 304.8;
        break;
      default:
        result = valueInMm;
    }
    return Number(result.toFixed(decimals));
  }

  toString(): string {
    return this.value.toString();
  }
}

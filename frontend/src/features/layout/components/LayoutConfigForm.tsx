"use client";

import * as React from "react";
import { Card, CardContent, CardHeader, CardTitle, CardDescription } from "@/shared/components/card";
import { DimensionField, CheckboxField } from "@/shared/components/forms/validation-editor";
import { Unit } from "@/shared/components/forms/measures";
import { Form } from "@/shared/components/forms/form";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import type { LayoutConfig, LayoutConfigFormProps } from "../types";
import { layoutConfigSchema } from "../types";
import { useTranslation } from "@/shared/i18n/hooks";

export type { LayoutConfig, LayoutConfigFormProps };

export function LayoutConfigForm({ defaultValues, onChange }: LayoutConfigFormProps) {
  const { t } = useTranslation();
  const form = useForm<LayoutConfig>({
    resolver: zodResolver(layoutConfigSchema),
    defaultValues: {
      sheetWidthMm: defaultValues?.sheetWidthMm ?? 600,
      marginMm: defaultValues?.marginMm ?? 5,
      spacingMm: defaultValues?.spacingMm ?? 2,
      enableCutLines: defaultValues?.enableCutLines ?? false,
      cutLineOverhangMm: defaultValues?.cutLineOverhangMm ?? 2,
    },
    mode: "onChange",
  });

  // Appeler onChange à chaque modification valide
  const watched = form.watch();
  const previousValuesRef = React.useRef<LayoutConfig | null>(null);
  
  React.useEffect(() => {
    if (form.formState.isValid) {
      const currentValues = watched as LayoutConfig;
      
      // Comparer avec les valeurs précédentes pour éviter les appels inutiles
      const hasChanged = !previousValuesRef.current || 
        previousValuesRef.current.sheetWidthMm !== currentValues.sheetWidthMm ||
        previousValuesRef.current.marginMm !== currentValues.marginMm ||
        previousValuesRef.current.spacingMm !== currentValues.spacingMm ||
        previousValuesRef.current.enableCutLines !== currentValues.enableCutLines ||
        previousValuesRef.current.cutLineOverhangMm !== currentValues.cutLineOverhangMm;
      
      if (hasChanged) {
        previousValuesRef.current = currentValues;
        onChange(currentValues);
      }
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [watched, form.formState.isValid]);

  return (
    <Card>
      <CardHeader>
        <CardTitle className="text-sm">{t('layout.title')}</CardTitle>
        <CardDescription>{t('layout.description')}</CardDescription>
      </CardHeader>
      <CardContent className="space-y-4">
        <Form {...form}>
          <DimensionField
            control={form.control}
            name="sheetWidthMm"
            label={t('layout.sheetWidth')}
            defaultUnit={Unit.INCH}
            outputUnit={Unit.MM}
          />
          <DimensionField
            control={form.control}
            name="marginMm"
            label={t('layout.margin')}
            defaultUnit={Unit.INCH}
            outputUnit={Unit.MM}
          />
          <DimensionField
            control={form.control}
            name="spacingMm"
            label={t('layout.spacing')}
            defaultUnit={Unit.INCH}
            outputUnit={Unit.MM}
          />
          <CheckboxField
            control={form.control}
            name="enableCutLines"
            label={t('layout.enableCutLines')}
          />
          {form.watch("enableCutLines") && (
            <DimensionField
              control={form.control}
              name="cutLineOverhangMm"
              label={t('layout.cutLineOverhang')}
              defaultUnit={Unit.INCH}
              outputUnit={Unit.MM}
            />
          )}
        </Form>
      </CardContent>
    </Card>
  );
}

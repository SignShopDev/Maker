"use client";

import { format } from "date-fns";
import { fr } from "date-fns/locale";
import { Calendar as CalendarIcon } from "lucide-react";
import type { Control } from "react-hook-form";

import { cn } from "@/shared/lib/utils";
import { Button } from "@/shared/components/button";
import { Calendar } from "@/shared/components/calendar";
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/shared/components/popover";
import { FormControl, FormField, FormItem, FormLabel, FormMessage } from "@/shared/components/forms/form";
import { useTranslation } from "@/shared/i18n/hooks";

interface DatePickerProps {
  control: Control<any>;
  name: string;
  label?: string;
  disabled?: boolean;
  placeholder?: string;
}

export function DatePicker({
  control,
  name,
  label,
  disabled,
  placeholder,
}: DatePickerProps) {
  const { t } = useTranslation();
  const defaultPlaceholder = placeholder ?? t('common.selectDate');
  
  return (
    <FormField
      control={control}
      name={name}
      render={({ field }) => (
        <FormItem className="flex flex-col">
          {label && <FormLabel>{label}</FormLabel>}
          <Popover>
            <PopoverTrigger asChild>
              <FormControl>
                <Button
                  variant={"outline"}
                  className={cn(
                    "w-full pl-3 text-left font-normal",
                    !field.value && "text-muted-foreground"
                  )}
                  disabled={disabled}
                >
                  {field.value ? (
                    format(new Date(field.value), "PPP", { locale: fr })
                  ) : (
                    <span>{defaultPlaceholder}</span>
                  )}
                  <CalendarIcon className="ml-auto h-4 w-4 opacity-50" />
                </Button>
              </FormControl>
            </PopoverTrigger>
            <PopoverContent className="w-auto p-0" align="start">
              <Calendar
                mode="single"
                selected={field.value ? new Date(field.value) : undefined}
                onSelect={(date: Date | undefined) => field.onChange(date?.toISOString() ?? null)}
                locale={fr}
                disabled={disabled}
                initialFocus
              />
            </PopoverContent>
          </Popover>
          <FormMessage />
        </FormItem>
      )}
    />
  );
} 

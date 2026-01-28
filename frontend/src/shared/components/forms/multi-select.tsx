"use client";

import * as React from "react";
import { Check, ChevronsUpDown } from "lucide-react";
import { cn } from "@/shared/lib/utils";
import { Button } from "@/shared/components/button";
import {
  Command,
  CommandEmpty,
  CommandGroup,
  CommandInput,
  CommandItem,
} from "@/shared/components/command";
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/shared/components/popover";
import { Badge } from "@/shared/components/badge";
import type { Control } from "react-hook-form";
import { FormControl, FormField, FormItem, FormLabel } from "@/shared/components/forms/form";
import { useTranslation } from "@/shared/i18n/hooks";

export interface Option {
  value: string;
  label: string;
}

interface MultiSelectProps {
  options: Option[];
  control: Control<any>;
  name: string;
  label?: string;
  placeholder?: string;
  disabled?: boolean;
  emptyMessage?: string;
  searchPlaceholder?: string;
}

export function MultiSelect({
  options,
  control,
  name,
  label,
  placeholder,
  disabled = false,
  emptyMessage,
  searchPlaceholder,
}: MultiSelectProps) {
  const { t } = useTranslation();
  const [open, setOpen] = React.useState(false);
  
  const defaultPlaceholder = placeholder ?? t('common.select');
  const defaultEmptyMessage = emptyMessage ?? t('common.noResults', { defaultValue: 'No results.' });
  const defaultSearchPlaceholder = searchPlaceholder ?? t('common.search', { defaultValue: 'Search...' });

  return (
    <FormField
      control={control}
      name={name}
      render={({ field }) => (
        <FormItem>
          {label && <FormLabel>{label}</FormLabel>}
          <FormControl>
            <Popover open={open} onOpenChange={setOpen}>
              <PopoverTrigger asChild>
                <Button
                  variant="outline"
                  role="combobox"
                  aria-expanded={open}
                  className={cn(
                    "w-full justify-between",
                    !field.value?.length && "text-muted-foreground"
                  )}
                  disabled={disabled}
                >
                  <div className="flex gap-1 flex-wrap">
                    {field.value?.length > 0 ? (
                      field.value.map((value: string) => (
                        <Badge
                          variant="secondary"
                          key={value}
                          className="mr-1 mb-1"
                        >
                          {options.find((opt) => opt.value === value)?.label ||
                            value}
                        </Badge>
                      ))
                    ) : (
                      <span>{defaultPlaceholder}</span>
                    )}
                  </div>
                  <ChevronsUpDown className="ml-2 h-4 w-4 shrink-0 opacity-50" />
                </Button>
              </PopoverTrigger>
              <PopoverContent className="w-full p-0">
                <Command>
                  <CommandInput placeholder={defaultSearchPlaceholder} />
                  <CommandEmpty>{defaultEmptyMessage}</CommandEmpty>
                  <CommandGroup className="max-h-64 overflow-auto">
                    {options.map((option) => (
                      <CommandItem
                        key={option.value}
                        onSelect={() => {
                          const newValue = field.value || [];
                          const updated = newValue.includes(option.value)
                            ? newValue.filter((x: string) => x !== option.value)
                            : [...newValue, option.value];
                          field.onChange(updated);
                        }}
                      >
                        <Check
                          className={cn(
                            "mr-2 h-4 w-4",
                            (field.value || []).includes(option.value)
                              ? "opacity-100"
                              : "opacity-0"
                          )}
                        />
                        {option.label}
                      </CommandItem>
                    ))}
                  </CommandGroup>
                </Command>
              </PopoverContent>
            </Popover>
          </FormControl>
        </FormItem>
      )}
    />
  );
} 

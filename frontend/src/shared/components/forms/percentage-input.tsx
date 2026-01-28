"use client";

import { forwardRef } from "react";
import { Input } from "@/shared/components/forms/input";
import { Label } from "@/shared/components/forms/label";
import { cn } from "@/shared/lib/utils";

interface PercentageInputProps {
  value: number;
  onChange: (value: number) => void;
  label?: string;
  min?: number;
  max?: number;
  step?: number;
  className?: string;
  disabled?: boolean;
  placeholder?: string;
}

export const PercentageInput = forwardRef<HTMLInputElement, PercentageInputProps>(
  ({
    value,
    onChange,
    label = "Pourcentage",
    min = 0,
    max = 100,
    step = 5,
    className,
    disabled = false,
    placeholder = "0",
    ...props
  }, ref) => {
    return (
      <div className={cn("space-y-2", className)}>
        <Label htmlFor="percentage-input" className="text-sm font-medium">
          {label} (%)
        </Label>
        <div className="relative">
          <Input
            ref={ref}
            id="percentage-input"
            type="number"
            min={min}
            max={max}
            step={step}
            value={value || ""}
            onChange={(e) => onChange(parseFloat(e.target.value) || 0)}
            placeholder={placeholder}
            disabled={disabled}
            className="pr-8"
            {...props}
          />
          <div className="absolute right-3 top-1/2 transform -translate-y-1/2 text-sm text-gray-500 pointer-events-none">
            %
          </div>
        </div>
      </div>
    );
  }
);

PercentageInput.displayName = "PercentageInput";

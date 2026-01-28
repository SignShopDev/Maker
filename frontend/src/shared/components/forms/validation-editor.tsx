
import * as React from "react";
import type {
  Control,
  FieldValues,
  Path,
} from "react-hook-form";
import { FormField, FormItem, FormLabel, FormControl, FormMessage } from "@/shared/components/forms/form";
import { Input } from "@/shared/components/forms/input";
import { Checkbox } from "@/shared/components/forms/checkbox";
import { Textarea } from "@/shared/components/forms/textarea";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/shared/components/forms/select";
import { Dimensions, Unit } from "@/shared/components/forms/measures";

type TextFieldProps<T extends FieldValues> = {
  control: Control<T>;
  name: Path<T>;
  label: string;
} & Omit<React.ComponentProps<"input">, "name">;

export function TextField<T extends FieldValues>({
  control,
  name,
  label,
  ...props
}: TextFieldProps<T>) {
  
  return (
    <FormField
      control={control}
      name={name}
      render={({ field }) => (
        <FormItem>
          <FormLabel>{label}</FormLabel>
          <FormControl>
            <Input {...field} {...props} />
          </FormControl>
          <FormMessage />
        </FormItem>
      )}
    />
  );
}

type NumberFieldProps<T extends FieldValues> = {
  control: Control<T>;
  name: Path<T>;
  label: string;
} & Omit<React.ComponentProps<"input">, "name" | "type" | "value" | "onChange">;

export function NumberField<T extends FieldValues>({
  control,
  name,
  label,
  ...props
}: NumberFieldProps<T>) {
  return (
    <FormField
      control={control}
      name={name}
      render={({ field }) => (
        <FormItem>
          <FormLabel>{label}</FormLabel>
          <FormControl>
            <Input
              type="number"
              value={field.value ?? ""}
              onChange={(e) => field.onChange(Number(e.target.value))}
              {...props}
            />
          </FormControl>
          <FormMessage />
        </FormItem>
      )}
    />
  );
}

type CheckboxFieldProps<T extends FieldValues> = {
  control: Control<T>;
  name: Path<T>;
  label: string;
} & Omit<React.ComponentProps<typeof Checkbox>, "checked" | "onCheckedChange">;

export function CheckboxField<T extends FieldValues>({
  control,
  name,
  label,
  ...props
}: CheckboxFieldProps<T>) {
  return (
    <FormField
      control={control}
      name={name}
      render={({ field }) => (
        <FormItem className="flex flex-row items-start space-x-3 space-y-0">
          <FormControl>
            <Checkbox
              checked={field.value ?? false}
              onCheckedChange={field.onChange}
              {...props}
            />
          </FormControl>
          <FormLabel className="font-normal cursor-pointer">
            {label}
          </FormLabel>
          <FormMessage />
        </FormItem>
      )}
    />
  );
}

type TextareaFieldProps<T extends FieldValues> = {
  control: Control<T>;
  name: Path<T>;
  label: string;
} & Omit<React.ComponentProps<"textarea">, "name">;

export function TextareaField<T extends FieldValues>({
  control,
  name,
  label,
  ...props
}: TextareaFieldProps<T>) {
  return (
    <FormField
      control={control}
      name={name}
      render={({ field }) => (
        <FormItem>
          <FormLabel>{label}</FormLabel>
          <FormControl>
            <Textarea {...field} {...props} />
          </FormControl>
          <FormMessage />
        </FormItem>
      )}
    />
  );
}

type DateFieldProps<T extends FieldValues> = {
  control: Control<T>;
  name: Path<T>;
  label: string;
} & Omit<React.ComponentProps<"input">, "name" | "type" | "value" | "onChange">;

export function DateField<T extends FieldValues>({
  control,
  name,
  label,
  ...props
}: DateFieldProps<T>) {
  return (
    <FormField
      control={control}
      name={name}
      render={({ field }) => (
        <FormItem>
          <FormLabel>{label}</FormLabel>
          <FormControl>
            <Input
              type="date"
              value={
                field.value
                  ? (field.value as any) instanceof Date
                    ? field.value.toISOString().slice(0, 10)
                    : typeof field.value === "string"
                      ? field.value.slice(0, 10)
                      : ""
                  : ""
              }
              onChange={(e) => {
                const value = e.target.value;
                field.onChange(value ? new Date(value) : undefined);
              }}
              {...props}
            />
          </FormControl>
          <FormMessage />
        </FormItem>
      )}
    />
  );
}

type DateTimeFieldProps<T extends FieldValues> = {
  control: Control<T>;
  name: Path<T>;
  label: string;
} & Omit<React.ComponentProps<"input">, "name" | "type" | "value" | "onChange">;

export function DateTimeField<T extends FieldValues>({
  control,
  name,
  label,
  ...props
}: DateTimeFieldProps<T>) {
  return (
    <FormField
      control={control}
      name={name}
      render={({ field }) => {
        const formatDateTimeLocal = (date: Date | string | undefined): string => {
          if (!date) return "";
          const d = date instanceof Date ? date : new Date(date);
          if (isNaN(d.getTime())) return "";
          // Format: YYYY-MM-DDTHH:mm
          const year = d.getFullYear();
          const month = String(d.getMonth() + 1).padStart(2, "0");
          const day = String(d.getDate()).padStart(2, "0");
          const hours = String(d.getHours()).padStart(2, "0");
          const minutes = String(d.getMinutes()).padStart(2, "0");
          return `${year}-${month}-${day}T${hours}:${minutes}`;
        };

        return (
          <FormItem>
            <FormLabel>{label}</FormLabel>
            <FormControl>
              <Input
                type="datetime-local"
                value={formatDateTimeLocal(field.value)}
                onChange={(e) => {
                  const value = e.target.value;
                  field.onChange(value ? new Date(value) : undefined);
                }}
                {...props}
              />
            </FormControl>
            <FormMessage />
          </FormItem>
        );
      }}
    />
  );
}

type DimensionFieldProps<T extends FieldValues> = {
  control: Control<T>;
  name: Path<T>;
  label: string;
  outputUnit?: Unit; // Unité de sortie (pour la valeur stockée)
  defaultUnit?: Unit; // Unité par défaut sélectionnée dans l'UI
} & Omit<React.ComponentProps<"input">, "name" | "type" | "value" | "onChange">;

export function DimensionField<T extends FieldValues>({
  control,
  name,
  label,
  outputUnit = Unit.MM,
  defaultUnit = Unit.MM,
  ...props
}: DimensionFieldProps<T>) {
  return (
    <FormField
      control={control}
      name={name}
      render={({ field }) => {
        const [rawInput, setRawInput] = React.useState("");
        const [unit, setUnit] = React.useState<Unit>(defaultUnit);
        const inputRef = React.useRef<HTMLInputElement>(null);

        // Initialiser depuis la valeur du formulaire (seulement au montage)
        const isInitializedRef = React.useRef(false);
        React.useEffect(() => {
          // Ne réinitialiser que lors de la première initialisation
          if (!isInitializedRef.current) {
            if (field.value) {
              let dimension: Dimensions;
              if (field.value && typeof field.value === "object" && "value" in field.value && "unit" in field.value) {
                // Si c'est un objet {value, unit}, créer la dimension avec cette unité
                dimension = new Dimensions(field.value.value as number, field.value.unit as Unit);
              } else if (typeof field.value === "number") {
                // Si c'est juste un nombre, on assume que c'est dans l'unité de sortie (outputUnit)
                dimension = new Dimensions(field.value, outputUnit);
              } else {
                setRawInput("");
                setUnit(defaultUnit);
                isInitializedRef.current = true;
                return;
              }
              
              // Toujours afficher dans l'unité par défaut (defaultUnit) lors de l'initialisation
              setUnit(defaultUnit);
              const valueInDefaultUnit = dimension.To(defaultUnit, 4);
              setRawInput(valueInDefaultUnit.toString());
            } else {
              setRawInput("");
              setUnit(defaultUnit);
            }
            isInitializedRef.current = true;
          }
          // eslint-disable-next-line react-hooks/exhaustive-deps
        }, []);

        const handleTextChange = (e: React.ChangeEvent<HTMLInputElement>) => {
          setRawInput(e.target.value);
        };

        const handleBlur = () => {
          let editedRaw = rawInput.trim();
          if (editedRaw === "") {
            editedRaw = "0";
          }
          editedRaw = editedRaw.replace(",", ".");
          const parsed = parseFloat(editedRaw);
          const safeNumber = isNaN(parsed) ? 0 : parsed;

          // Créer la dimension dans l'unité actuelle
          const dimension = new Dimensions(safeNumber, unit);
          
          // Convertir vers l'unité de sortie et stocker directement comme nombre
          const convertedValue = dimension.To(outputUnit, 4);
          field.onChange(convertedValue);
        };

        const handleUnitChange = (newUnit: string) => {
          const newUnitEnum = newUnit as Unit;
          
          // Si l'input est vide ou invalide, juste changer l'unité sans conversion
          const currentValue = parseFloat(rawInput);
          if (isNaN(currentValue) || rawInput.trim() === "") {
            setUnit(newUnitEnum);
            return;
          }
          
          // Convertir la valeur actuelle (dans l'ancienne unité) vers la nouvelle unité
          const dimension = new Dimensions(currentValue, unit);
          const convertedValue = dimension.To(newUnitEnum, 4);
          
          // Mettre à jour l'affichage
          setUnit(newUnitEnum);
          setRawInput(convertedValue.toString());
          
          // Mettre à jour la valeur du formulaire (toujours stocker dans l'unité de sortie comme nombre)
          const outputValue = dimension.To(outputUnit, 4);
          field.onChange(outputValue);
        };

        const getUnitLabel = (u: Unit): string => {
          switch (u) {
            case Unit.INCH:
              return "in";
            case Unit.FEET:
              return "ft";
            case Unit.METER:
              return "m";
            case Unit.CM:
              return "cm";
            case Unit.MM:
              return "mm";
            default:
              return u;
          }
        };

        return (
          <FormItem>
            <FormLabel>{label}</FormLabel>
            <FormControl>
              <div className="flex items-center gap-0 relative">
                <Input
                  type="text"
                  ref={inputRef}
                  value={rawInput}
                  autoComplete="off"
                  autoCorrect="off"
                  autoCapitalize="none"
                  onChange={handleTextChange}
                  onBlur={handleBlur}
                  onClick={(e) => {
                    e.preventDefault();
                    e.stopPropagation();
                    inputRef.current?.focus();
                    inputRef.current?.setSelectionRange(0, rawInput.length);
                  }}
                  className="flex-1 pr-20 rounded-r-none"
                  {...props}
                />
                <div className="absolute right-0" tabIndex={-1}>
                  <Select 
                    value={unit} 
                    onValueChange={handleUnitChange}
                  >
                    <SelectTrigger className="w-20 h-full border-l-0 rounded-l-none rounded-r-md">
                      <SelectValue placeholder="Unité" />
                    </SelectTrigger>
                    <SelectContent>
                      {(Object.values(Unit) as Unit[]).map((opt: Unit) => (
                        <SelectItem key={opt} value={opt}>
                          {getUnitLabel(opt)}
                        </SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                </div>
              </div>
            </FormControl>
            <FormMessage />
          </FormItem>
        );
      }}
    />
  );
}
  



